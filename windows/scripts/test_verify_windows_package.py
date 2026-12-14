import hashlib
import json
from pathlib import Path
import struct
import tempfile
import unittest
from zipfile import ZipFile

from verify_windows_package import APP, JAR, test_counts, verify_portable


SOURCE = "1" * 40
JAR_DATA = b"test jar"


def fixture_pe(machine=0x8664):
    data = bytearray(70)
    data[:2] = b"MZ"
    struct.pack_into("<I", data, 60, 64)
    struct.pack_into("<4sH", data, 64, b"PE\0\0", machine)
    return bytes(data)


class PackageVerifierTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.path = self.root / "portable.zip"

    def archive(self, **overrides):
        files = {
            APP: fixture_pe(),
            JAR: JAR_DATA,
            "README.md": "readme",
            "VERSION": "0.1.0",
            "SOURCE_COMMIT": SOURCE,
            "SERVER_SHA256.json": json.dumps({"Hash": hashlib.sha256(JAR_DATA).hexdigest()}),
        }
        files.update(overrides)
        with ZipFile(self.path, "w") as archive:
            for name, data in files.items():
                if data is not None:
                    archive.writestr(name, data)
        return self.path

    def test_accepts_matching_x64_evidence(self):
        result = verify_portable(self.archive(), SOURCE)
        self.assertEqual(result["app_sha256"], hashlib.sha256(fixture_pe()).hexdigest())

    def test_rejects_wrong_architecture(self):
        with self.assertRaisesRegex(ValueError, "not x64"):
            verify_portable(self.archive(**{APP: fixture_pe(0xAA64)}), SOURCE)

    def test_rejects_wrong_commit_or_jar(self):
        with self.assertRaisesRegex(ValueError, "source"):
            verify_portable(self.archive(), "2" * 40)
        with self.assertRaisesRegex(ValueError, "JAR digest"):
            verify_portable(self.archive(**{JAR: b"other"}), SOURCE)

    def test_rejects_missing_and_duplicate_payload(self):
        with self.assertRaisesRegex(ValueError, "missing"):
            verify_portable(self.archive(**{JAR: None}), SOURCE)
        with self.assertRaisesRegex(ValueError, "duplicate"):
            verify_portable(self.archive(**{APP.upper(): fixture_pe()}), SOURCE)

    def test_trx_missing_or_failed_is_not_evidence(self):
        with self.assertRaisesRegex(ValueError, "reports were not found"):
            test_counts(self.root)
        report = self.root / "windows.trx"
        report.write_text('<TestRun xmlns="urn:test"><Counters total="2" passed="1" failed="1"/></TestRun>')
        with self.assertRaisesRegex(ValueError, "failed tests"):
            test_counts(self.root)
        report.write_text('<TestRun xmlns="urn:test"><Counters total="2" executed="2" passed="2"/></TestRun>')
        self.assertEqual(test_counts(self.root)[0]["passed"], 2)


if __name__ == "__main__":
    unittest.main()
