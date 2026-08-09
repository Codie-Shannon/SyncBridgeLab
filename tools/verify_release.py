#!/usr/bin/env python3
from __future__ import annotations
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
STATE_PATH = ROOT / "docs" / "project-state.json"
ARTIFACTS = ROOT / "artifacts" / "validation"

def fail(message: str) -> None:
    raise SystemExit(message)

def png_info(path: Path) -> tuple[int, int]:
    data = path.read_bytes()
    if len(data) < 24 or data[:8] != b"\x89PNG\r\n\x1a\n":
        fail(f"Not a valid PNG: {path.relative_to(ROOT)}")
    return struct.unpack(">II", data[16:24])

def run(command: list[str], cwd: Path | None = None) -> dict[str, object]:
    process = subprocess.run(command, cwd=cwd or ROOT, text=True, capture_output=True)
    return {
        "command": command,
        "exitCode": process.returncode,
        "stdout": process.stdout[-8000:],
        "stderr": process.stderr[-8000:],
    }

def main() -> None:
    if not STATE_PATH.is_file():
        fail("docs/project-state.json is missing.")
    state = json.loads(STATE_PATH.read_text(encoding="utf-8"))
    required = [
        "README.md", "SECURITY.md", "RIGHTS_AND_LICENSING.md", "CHANGELOG.md",
        "GITHUB_METADATA.md", "BUILD_STATUS.md",
        "docs/MASTER.md", "docs/CURRENT_BUCKET.md", "docs/ARCHITECTURE.md",
        "docs/REPRODUCTION.md", "docs/LIMITATIONS.md",
        "docs/DEFINITION_OF_DONE.md", "docs/EVIDENCE_PLAN.md",
        "docs/release-notes/v0.1.0.md",
        "evidence-site/overview.html", "evidence-site/workflow.html",
        "evidence-site/review.html", "evidence-site/assurance.html",
        "evidence-site/reporting.html", "evidence-site/boundaries.html",
        "evidence-site/styles.css",
    ]
    missing = [p for p in required if not (ROOT / p).is_file()]
    if missing:
        fail("Missing required files:\n" + "\n".join(missing))

    groups = sorted((ROOT / "docs" / "screenshot-groups").glob("screenshot-group-*"))
    if len(groups) != 2:
        fail(f"Expected exactly two screenshot groups, found {len(groups)}.")

    dimensions: dict[str, list[int]] = {}
    hashes: dict[str, str] = {}
    screenshot_count = 0
    for group in groups:
        readme = group / "README.md"
        if not readme.is_file():
            fail(f"Missing screenshot README: {group.name}")
        images = sorted(group.glob("*.png"))
        if len(images) != 4:
            fail(f"{group.name} must contain exactly four PNG files.")
        for image in images:
            width, height = png_info(image)
            rel = image.relative_to(ROOT).as_posix()
            dimensions[rel] = [width, height]
            if image.name.startswith("04-mobile"):
                if (width, height) != (390, 844):
                    fail(f"Mobile screenshot has wrong dimensions: {rel} -> {width}x{height}")
            else:
                if (width, height) != (1440, 900):
                    fail(f"Desktop screenshot has wrong dimensions: {rel} -> {width}x{height}")
            digest = hashlib.sha256(image.read_bytes()).hexdigest()
            if digest in hashes:
                fail(f"Duplicate screenshot bytes: {rel} and {hashes[digest]}")
            hashes[digest] = rel
            screenshot_count += 1

    if screenshot_count != state.get("officialScreenshots"):
        fail("project-state screenshot count does not match files.")
    if state.get("officialScreenshotGroups") != 2:
        fail("project-state must declare two official screenshot groups.")

    text_ext = {".md", ".txt", ".json", ".yml", ".yaml", ".html", ".css", ".js",
                ".mjs", ".py", ".cs", ".csproj", ".sln", ".java", ".xml", ".toml",
                ".asmdef", ".ps1"}
    path_patterns = [
        re.compile(r"[A-Za-z]:[\\/]+Users[\\/]+[^\\/]+[\\/]+", re.I),
        re.compile(r"/home/[^/]+/", re.I),
    ]
    secret_patterns = [
        re.compile(r"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----"),
        re.compile(r"(?:client[_-]?secret|api[_-]?key|password)\s*[:=]\s*['\"]?[A-Za-z0-9_\-]{16,}", re.I),
        re.compile(r"gh[opsu]_[A-Za-z0-9]{20,}"),
    ]
    findings: list[str] = []
    excluded = {
        "tools/verify_release.py",
        "docs/REPRODUCTION.md",
        "BUILD_STATUS.md",
    }
    generated_directory_names = {
        ".git",
        ".gradle",
        ".mypy_cache",
        ".pytest_cache",
        ".ruff_cache",
        ".venv",
        "Library",
        "Logs",
        "Temp",
        "__pycache__",
        "bin",
        "dist",
        "node_modules",
        "obj",
        "target",
    }
    for path in ROOT.rglob("*"):
        if not path.is_file() or path.suffix.lower() not in text_ext:
            continue
        relative_path = path.relative_to(ROOT)
        rel = relative_path.as_posix()
        if any(part in generated_directory_names for part in relative_path.parts[:-1]):
            continue
        if rel in excluded or rel.startswith("artifacts/"):
            continue
        try:
            text = path.read_text(encoding="utf-8")
        except UnicodeDecodeError:
            continue
        for pattern in path_patterns + secret_patterns:
            if pattern.search(text):
                findings.append(f"{rel}: {pattern.pattern}")
    if findings:
        fail("Machine path or secret-shaped finding:\n" + "\n".join(findings[:30]))

    stack_kind = state.get("stackKind")
    native: list[dict[str, object]] = []
    if stack_kind == "node" and shutil.which("node"):
        native.append(run(["node", "--test"], ROOT))
    elif stack_kind == "python":
        native.append(run([sys.executable, "-m", "unittest", "discover", "-s", "tests", "-v"], ROOT))
    elif stack_kind == "java" and shutil.which("javac") and shutil.which("java"):
        out = ARTIFACTS / "java-smoke"
        out.mkdir(parents=True, exist_ok=True)
        core = ROOT / "src/main/java/dev/codieshannon/bookingflow/BookingService.java"
        smoke = ROOT / "smoke/BookingFlowSmoke.java"
        native.append(run(["javac", "-d", str(out), str(core), str(smoke)], ROOT))
        if native[-1]["exitCode"] == 0:
            native.append(run(["java", "-cp", str(out), "BookingFlowSmoke"], ROOT))
    elif stack_kind == "dotnet" and shutil.which("dotnet"):
        native.append(run(["dotnet", "build", "--configuration", "Release"], ROOT))
        if native[-1]["exitCode"] == 0:
            test_project = next((ROOT / "tests").glob("*.Tests/*.csproj"))
            native.append(run(["dotnet", "run", "--configuration", "Release", "--project", str(test_project)], ROOT))
    elif stack_kind == "unity":
        package = json.loads((ROOT / "package.json").read_text(encoding="utf-8"))
        if package.get("unity") != "2022.3":
            fail("Unity package must target 2022.3.")
        if "tokyo" in json.dumps(package).lower():
            fail("Unity package manifest must not depend on Tokyo Nights.")

    for result in native:
        if result["exitCode"] != 0:
            fail("Native validation failed:\n" + json.dumps(result, indent=2))

    ARTIFACTS.mkdir(parents=True, exist_ok=True)
    report = {
        "project": state.get("project"),
        "version": state.get("version"),
        "status": "passed",
        "screenshotGroups": len(groups),
        "screenshots": screenshot_count,
        "dimensions": dimensions,
        "nativeValidation": native,
        "nativeToolchainAvailable": bool(native),
        "dataBoundary": state.get("dataBoundary"),
    }
    (ARTIFACTS / "verification.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    lines = [
        f"{state.get('project')} repository verification passed.",
        f"Screenshot groups: {len(groups)}",
        f"Screenshots:       {screenshot_count}",
        f"Stack kind:        {stack_kind}",
        f"Native checks:     {len(native)}",
        "Public boundary:   passed",
    ]
    (ARTIFACTS / "verification.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("\n".join(lines))

if __name__ == "__main__":
    main()
