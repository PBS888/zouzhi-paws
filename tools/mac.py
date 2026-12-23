"""Build on a clean native Mac. No signing identity or account is used."""
import hashlib
import os
from pathlib import Path
import platform
import plistlib
import shutil
import subprocess
import sys
import tempfile
import urllib.request


def run(*args, **kwargs):
    subprocess.run(args, check=True, **kwargs)


def verify(app):
    run("codesign", "--verify", "--deep", "--strict", "--verbose=2", app)
    run("codesign", "-dv", "--verbose=2", app)


def package(published, stage, arch, label, version):
    app = stage / "ZouzhiTravel.app"
    contents = app / "Contents"
    resources = contents / "Resources"
    resources.mkdir(parents=True)
    mac = contents / "MacOS"
    mac.mkdir()
    for source in published.iterdir():
        if source.suffix in (".json", ".dll"):
            raise ValueError(f"Managed file not bundled into app host: {source.name}")
        if source.is_file() and (source.suffix == ".dylib" or source.name == "ZouzhiTravel"):
            shutil.copy2(source, mac / source.name)
    shutil.copyfile("app.icns", resources / "app.icns")
    url = "https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.5/ThirdPartyNotices.zip"
    with urllib.request.urlopen(url, timeout=45) as response:
        notices = response.read(1024 * 1024)
    if hashlib.sha256(notices).hexdigest() != "56bd4bfa72f49b70f9132ba7c4b91d5a26d223fe10d15354d8706009c4c45562":
        raise ValueError("Unexpected dependency notices")
    (resources / "ThirdPartyNotices.zip").write_bytes(notices)
    info = dict(CFBundleName="ZouzhiTravel", CFBundleDisplayName="走之神兽桌宠键盘",
                CFBundleExecutable="ZouzhiTravel", CFBundleIdentifier="world.zouzhi.travel.paws",
                CFBundlePackageType="APPL", CFBundleIconFile="app.icns", LSUIElement=True,
                CFBundleVersion="7", CFBundleShortVersionString=version, NSHighResolutionCapable=True,
                NSInputMonitoringUsageDescription="仅在本机同步敲击动画，不读取输入文字。")
    (contents / "Info.plist").write_bytes(plistlib.dumps(info))
    run("plutil", "-lint", contents / "Info.plist")
    # Seal nested native code first, then the finished bundle including its plist and resources.
    for binary in [mac / "ZouzhiTravel", *sorted(mac.glob("*.dylib"))]:
        run("lipo", binary, "-verify_arch", arch)
        binary.chmod(0o755)
        if binary.suffix == ".dylib":
            run("codesign", "--force", "--sign", "-", "--timestamp=none", binary)
            run("codesign", "--verify", "--strict", binary)
    run("codesign", "--force", "--sign", "-", "--timestamp=none", app)
    verify(app)
    archive = stage / f"ZouzhiTravel-{version}-macOS-{label}.zip"
    run("ditto", "-c", "-k", "--norsrc", "--keepParent", app, archive)
    restored = stage / "Unpacked"
    run("ditto", "-x", "-k", archive, restored)
    released = restored / app.name
    verify(released)
    run("swift", "tools/check-window.swift", released, timeout=120)
    verify(released)
    # A changed resource must invalidate the exact sealed app that just passed.
    (released / "Contents/Resources/app.icns").write_bytes(b"test change")
    if subprocess.run(["codesign", "--verify", "--deep", "--strict", released]).returncode == 0:
        raise RuntimeError("Modified icon unexpectedly passed verification")
    print("PASS: resource tampering detected")
    output = Path("out/mac")
    output.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(archive, output / archive.name)
    print(hashlib.sha256(archive.read_bytes()).hexdigest(), archive.name)


def main():
    os.chdir(Path(__file__).resolve().parents[1])
    arch = sys.argv[1]
    if sys.platform != "darwin" or platform.machine() != arch:
        raise RuntimeError("Run this test on the matching Mac architecture")
    rid, label = {"arm64": ("osx-arm64", "AppleSilicon"), "x86_64": ("osx-x64", "Intel")}[arch]
    proof = "--proof" in sys.argv
    with tempfile.TemporaryDirectory() as temp:
        stage = Path(temp)
        published = stage / "published"
        run("dotnet", "publish", "PawsTravel.csproj", "-c", "Release", "-r", rid,
            "--self-contained", "true", "-p:RestoreLockedMode=true",
            f"-p:VerifyPublic={str(proof).lower()}", f"-p:PublishSingleFile={str(not proof).lower()}",
            "-p:IncludeNativeLibrariesForSelfExtract=false", "-o", published)
        if proof:
            try:
                run(published / "ZouzhiTravel", timeout=120)
            finally:
                result = published / "result.txt"
                if result.exists():
                    print(result.read_text())
            if not result.read_text().startswith("PASS:"):
                raise RuntimeError("Desktop verification incomplete")
        else:
            version = subprocess.check_output(["dotnet", "msbuild", "PawsTravel.csproj", "-nologo",
                                               f"-p:RuntimeIdentifier={rid}", "-getProperty:Version"], text=True).strip()
            package(published, stage, arch, label, version)


if __name__ == "__main__":
    main()
