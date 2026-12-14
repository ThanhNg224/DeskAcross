"""Verify newly built Windows artifacts. Never launch DeskAcross or use ADB."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import platform
import re
import struct
import subprocess
import tempfile
import time
import xml.etree.ElementTree as ET
from zipfile import ZipFile


APP = "DeskAcross.Windows.exe"
JAR = "deskacross-server.jar"
ZIP = "DeskAcross-windows-x64.zip"
INSTALLER = "DeskAcross-Setup-x64.exe"
REQUIRED = (APP, JAR, "README.md", "VERSION", "SOURCE_COMMIT", "SERVER_SHA256.json")


def sha256_file(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def verify_x64_pe(data):
    if data[:2] != b"MZ" or len(data) < 64:
        raise ValueError("Windows executable has no DOS header")
    (offset,) = struct.unpack_from("<I", data, 60)
    if offset < 64 or offset + 6 > len(data) or data[offset:offset + 4] != b"PE\0\0":
        raise ValueError("Windows executable has no valid PE signature")
    (machine,) = struct.unpack_from("<H", data, offset + 4)
    if machine != 0x8664:
        raise ValueError(f"Windows executable is not x64: 0x{machine:04x}")


def verify_portable(path, expected_source):
    with ZipFile(path) as archive:
        names = archive.namelist()
        if len({name.casefold() for name in names}) != len(names):
            raise ValueError("Portable ZIP has duplicate Windows paths")
        missing = sorted(set(REQUIRED) - set(names))
        if missing:
            raise ValueError(f"Portable ZIP is missing: {', '.join(missing)}")
        if archive.testzip() is not None:
            raise ValueError("Portable ZIP failed CRC verification")
        source = archive.read("SOURCE_COMMIT").decode("utf-8-sig").strip()
        if source != expected_source:
            raise ValueError("Portable source does not match checked-out commit")
        version = archive.read("VERSION").decode("utf-8-sig").strip()
        if not version:
            raise ValueError("Portable version is empty")
        exe = archive.read(APP)
        verify_x64_pe(exe)
        jar = archive.read(JAR)
        jar_digest = hashlib.sha256(jar).hexdigest()
        metadata = json.loads(archive.read("SERVER_SHA256.json").decode("utf-8-sig"))
        if metadata.get("Hash", "").casefold() != jar_digest:
            raise ValueError("Server JAR digest does not match the portable manifest")
        return {
            "version": version,
            "app_sha256": hashlib.sha256(exe).hexdigest(),
            "server_sha256": jar_digest,
        }


def test_counts(test_dir):
    counts = []
    for report in sorted(test_dir.glob("*.trx")):
        root = ET.parse(report).getroot()
        counter = root.find(".//{*}Counters")
        if counter is None:
            raise ValueError(f"Missing counters in {report.name}")
        result = {
            key: int(counter.attrib.get(key, "0"))
            for key in ("total", "executed", "passed", "failed", "notExecuted")
        }
        if not result["passed"] or result["failed"]:
            raise ValueError(f"Missing passing tests or failed tests in {report.name}")
        counts.append({"report": report.name, **result})
    if not counts:
        raise ValueError("Windows test reports were not found")
    return counts


def smoke_installer(installer, version_files, test_dir, source):
    if os.name != "nt":
        raise ValueError("Installer smoke requires a disposable Windows runner")
    with tempfile.TemporaryDirectory(prefix="deskacross-ci-") as tmp:
        target = Path(tmp) / "DeskAcross thử nghiệm có dấu"
        setup_log = test_dir / "installer-smoke.log"
        removal_log = test_dir / "uninstaller-smoke.log"
        setup_succeeded = False
        try:
            # Inno Setup skips the [Run] launcher in silent mode. Do not start the app.
            subprocess.run(
                [
                    str(installer), "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/SP-",
                    "/MERGETASKS=!desktopicon,!startupicon", f"/DIR={target}", f"/LOG={setup_log}",
                ],
                check=True, timeout=180,
            )
            setup_succeeded = True
            for name, expected in ((APP, version_files["app_sha256"]), (JAR, version_files["server_sha256"])):
                if sha256_file(target / name) != expected:
                    raise ValueError(f"Installed {name} differs from the portable build")
            if (target / "SOURCE_COMMIT").read_text(encoding="utf-8-sig").strip() != source:
                raise ValueError("Installed source metadata differs from the checked-out commit")
        finally:
            uninstallers = sorted(target.glob("unins*.exe"))
            if len(uninstallers) == 1:
                uninstaller = uninstallers[0]
                subprocess.run(
                    [str(uninstaller), "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", f"/LOG={removal_log}"],
                    check=True, timeout=180,
                )
                remaining = (target / APP, target / JAR, uninstaller)
                deadline = time.monotonic() + 30
                while time.monotonic() < deadline and any(path.exists() for path in remaining):
                    time.sleep(0.25)
                if any(path.exists() for path in remaining):
                    raise ValueError("Uninstall left executable, server JAR, or uninstaller behind")
            elif setup_succeeded:
                raise ValueError(f"Expected one generated uninstaller, found {len(uninstallers)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build", type=Path, default=Path("build"))
    parser.add_argument("--test-results", type=Path, default=Path("TestResults"))
    parser.add_argument("--source", required=True)
    parser.add_argument("--smoke-install", action="store_true")
    args = parser.parse_args()
    if re.fullmatch(r"[0-9a-f]{40}", args.source) is None:
        parser.error("--source must be a full Git SHA")
    archive, installer = (args.build / name for name in (ZIP, INSTALLER))
    portable = verify_portable(archive, args.source)
    tests = test_counts(args.test_results)
    if not installer.is_file() or installer.stat().st_size == 0:
        raise ValueError("Windows installer is missing or empty")
    if args.smoke_install:
        smoke_installer(installer.resolve(), portable, args.test_results.resolve(), args.source)
    report = {
        "schema_version": 1,
        "source_commit": args.source,
        "version": portable["version"],
        "target": "win-x64",
        "runner": {"platform": platform.system(), "version": platform.version(), "architecture": platform.machine()},
        "artifacts": [{"name": f.name, "bytes": f.stat().st_size, "sha256": sha256_file(f)} for f in (archive, installer)],
        "portable_payload": portable,
        "test_reports": tests,
        "fresh_silent_install_uninstall": "passed" if args.smoke_install else "not_run",
        "interactive_windows_android_acceptance": "not_run",
    }
    path = args.build / "windows-automated-evidence.json"
    path.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(f"Verified x64 artifacts; evidence: {path}")


if __name__ == "__main__":
    main()
