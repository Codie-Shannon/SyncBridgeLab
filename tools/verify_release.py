from __future__ import annotations
import argparse, hashlib, json, re, struct, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

def fail(message: str) -> None:
    print(message, file=sys.stderr)
    raise SystemExit(1)

def png_info(path: Path) -> tuple[int,int]:
    data = path.read_bytes()
    if len(data) < 24 or data[:8] != b"\x89PNG\r\n\x1a\n":
        fail(f"Not a valid PNG: {path.relative_to(ROOT)}")
    return struct.unpack(">II", data[16:24])

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--allow-pending-review", action="store_true")
    args = parser.parse_args()

    state_path = ROOT / "docs/project-state.json"
    if not state_path.is_file():
        fail("docs/project-state.json is missing.")

    state = json.loads(state_path.read_text(encoding="utf-8-sig"))

    required = [
        "README.md","SECURITY.md","RIGHTS_AND_LICENSING.md","CHANGELOG.md",
        "GITHUB_METADATA.md","BUILD_STATUS.md",
        "src/SyncBridgeLab.Core/SyncBridgeLab.Core.csproj",
        "src/SyncBridgeLab.Core/DomainEngine.cs",
        "src/SyncBridgeLab.Web/SyncBridgeLab.Web.csproj",
        "src/SyncBridgeLab.Web/Program.cs",
        "tests/SyncBridgeLab.Tests/SyncBridgeLab.Tests.csproj",
        "tests/SyncBridgeLab.Tests/Program.cs",
        "docs/MASTER.md","docs/ARCHITECTURE.md","docs/LIMITATIONS.md",
    ]

    if not args.allow_pending_review:
        required += [
            "docs/manual-validation/v1.0.0-native-review.json",
            "docs/release-notes/v1.0.0.md",
        ]

    for rel in required:
        if not (ROOT / rel).is_file():
            fail(f"Missing required file: {rel}")

    for rel in [
        "src/SyncBridgeLab.Core/SyncBridgeLab.Core.csproj",
        "src/SyncBridgeLab.Web/SyncBridgeLab.Web.csproj",
    ]:
        if "<TargetFramework>net8.0</TargetFramework>" not in (ROOT/rel).read_text(encoding="utf-8"):
            fail(f"{rel} must target net8.0.")

    program = (ROOT/"src/SyncBridgeLab.Web/Program.cs").read_text(encoding="utf-8")

    for route in [
        '"/health"','"/api/status"','"/api/demo"','"/api/sync/push"',
        '"/api/outbox"','"/api/outbox/ack/{commandId}"',
        '"/api/conflicts"','"/api/conflicts/{conflictId}/resolve"',
        '"/api/audit"',
    ]:
        if route not in program:
            fail(f"Missing expected SyncBridge API route: {route}")

    groups = sorted((ROOT/"docs/screenshot-groups").glob("screenshot-group-*"))
    if len(groups) != 2:
        fail(f"Expected 2 screenshot groups, found {len(groups)}")

    hashes = {}
    for group in groups:
        pngs = sorted(group.glob("*.png"))
        if len(pngs) != 4:
            fail(f"{group.name}: expected 4 screenshots, found {len(pngs)}")
        for image in pngs:
            width,height = png_info(image)
            rel = image.relative_to(ROOT).as_posix()
            expected = (390,844) if image.name.startswith("04-mobile") else (1440,900)
            if (width,height) != expected:
                fail(f"Screenshot has wrong dimensions: {rel} -> {width}x{height}")
            digest = hashlib.sha256(image.read_bytes()).hexdigest()
            if digest in hashes:
                fail(f"Duplicate screenshot bytes: {rel} and {hashes[digest]}")
            hashes[digest] = rel

    implementation = [
        ROOT/"src/SyncBridgeLab.Core/DomainEngine.cs",
        ROOT/"src/SyncBridgeLab.Web/Program.cs",
        ROOT/"tests/SyncBridgeLab.Tests/Program.cs",
    ]

    forbidden = [
        re.compile(r"(?i)connectionstring\s*[:=]"),
        re.compile(r"(?i)clientsecret\s*[:=]"),
        re.compile(r"https://[^\"']*(azure|firebase|supabase|aws)", re.I),
    ]

    for path in implementation:
        text = path.read_text(encoding="utf-8", errors="ignore")
        if any(rx.search(text) for rx in forbidden):
            fail(f"Cloud/provider dependency found in implementation: {path.relative_to(ROOT)}")

    approved = False
    if not args.allow_pending_review:
        review = json.loads(
            (ROOT/"docs/manual-validation/v1.0.0-native-review.json")
            .read_text(encoding="utf-8-sig")
        )
        approved = review.get("approved") is True
        if not approved:
            fail("Native review is not approved.")

    print("SyncBridge Lab repository verification passed.")
    print("Version:            1.0.0")
    print("Stack:              .NET 8 / ASP.NET Core")
    print("Screenshot groups:  2")
    print("Screenshots:        8")
    print(f"Evidence approved:  {approved}")
    print("Cloud dependency:   none")
    print("Public boundary:    passed")

if __name__ == "__main__":
    main()
