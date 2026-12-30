# update_dotnet_versions.py 的單元測試：python3 -m unittest discover -s tools/dotnet-versions
# fixtures/releases-index.json 照微軟 releases-index.json 的格式手寫，每種選取情況各放一筆，順序刻意打亂：
# 8.0 LTS maintenance、10.0 LTS active 要留下；14.0 LTS preview、12.0 LTS go-live、11.0 與 9.0 STS、6.0 與 3.1 LTS eol 都不算

import copy
import json
import tempfile
import unittest
from pathlib import Path

import update_dotnet_versions as subject

FIXTURE = Path(__file__).resolve().parent / "fixtures" / "releases-index.json"
PROPS = (
    b"<Project>\r\n"
    b"  <PropertyGroup>\r\n"
    b"    <SupportedNetTargetFrameworks>net10.0;net8.0</SupportedNetTargetFrameworks>\r\n"
    b"    <LatestNetTargetFramework>net10.0</LatestNetTargetFramework>\r\n"
    b"  </PropertyGroup>\r\n"
    b"</Project>\r\n")
GLOBAL_JSON = b'{\n  "sdk": {\n    "version": "10.0.100",\n    "rollForward": "latestFeature"\n  }\n}'


def load_fixture():
    with open(FIXTURE, encoding="utf-8") as file:
        return json.load(file)


def set_phase(index, channel, support_phase):
    entry = next(entry for entry in index["releases-index"] if entry["channel-version"] == channel)
    entry["support-phase"] = support_phase
    return index


class SupportedLtsChannelsTests(unittest.TestCase):

    def test_keeps_active_and_maintenance_lts_newest_first(self):
        self.assertEqual(subject.supported_lts_channels(load_fixture()), [(10, 0), (8, 0)])

    def test_drops_lts_at_end_of_support(self):
        index = set_phase(load_fixture(), "8.0", "eol")

        self.assertEqual(subject.supported_lts_channels(index), [(10, 0)])

    def test_adds_lts_once_it_is_active(self):
        index = set_phase(load_fixture(), "12.0", "active")

        self.assertEqual(subject.supported_lts_channels(index), [(12, 0), (10, 0), (8, 0)])

    def test_ignores_sts_even_when_active(self):
        index = set_phase(load_fixture(), "11.0", "active")

        self.assertNotIn((11, 0), subject.supported_lts_channels(index))

    def test_refuses_empty_list_when_only_sts_preview_and_go_live_remain(self):
        index = set_phase(set_phase(load_fixture(), "10.0", "eol"), "8.0", "eol")

        with self.assertRaisesRegex(ValueError, "empty list"):
            subject.supported_lts_channels(index)

    def test_fails_on_unexpected_shape(self):
        def entry_with(**fields):
            index = load_fixture()
            entry = index["releases-index"][0]
            for key, value in fields.items():
                if value is None:
                    del entry[key.replace("_", "-")]
                else:
                    entry[key.replace("_", "-")] = value
            return index

        fixture = load_fixture()
        cases = {
            "document is a list": fixture["releases-index"],
            "releases-index missing": {"releases": fixture["releases-index"]},
            "releases-index empty": {"releases-index": []},
            "releases-index not a list": {"releases-index": "10.0"},
            "entry not an object": {"releases-index": ["10.0"]},
            "support-phase missing": entry_with(support_phase=None),
            "release-type missing": entry_with(release_type=None),
            "channel-version missing": entry_with(channel_version=None),
            "unknown support-phase": entry_with(support_phase="retired"),
            "unknown release-type": entry_with(release_type="current"),
            "channel-version without minor": entry_with(channel_version="8"),
            "channel-version as number": entry_with(channel_version=8.0),
            "supported LTS older than .NET 5": entry_with(channel_version="3.1"),
        }
        for name, index in cases.items():
            with self.subTest(name), self.assertRaises(ValueError):
                subject.supported_lts_channels(copy.deepcopy(index))


class UpdateFilesTests(unittest.TestCase):

    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        (self.root / "Directory.Build.props").write_bytes(PROPS)
        (self.root / "global.json").write_bytes(GLOBAL_JSON)

    def test_leaves_files_alone_when_nothing_changed(self):
        self.assertEqual(subject.update_files(self.root, subject.supported_lts_channels(load_fixture())), [])
        self.assertEqual((self.root / "Directory.Build.props").read_bytes(), PROPS)
        self.assertEqual((self.root / "global.json").read_bytes(), GLOBAL_JSON)

    def test_new_lts_rewrites_properties_and_sdk_then_second_run_changes_nothing(self):
        channels = subject.supported_lts_channels(set_phase(load_fixture(), "12.0", "active"))

        changed = subject.update_files(self.root, channels)

        self.assertEqual(sorted(path.name for path in changed), ["Directory.Build.props", "global.json"])
        self.assertEqual(
            (self.root / "Directory.Build.props").read_bytes(),
            PROPS
            .replace(b">net10.0;net8.0<", b">net12.0;net10.0;net8.0<")
            .replace(b">net10.0</Latest", b">net12.0</Latest"))
        self.assertEqual(
            (self.root / "global.json").read_bytes(),
            GLOBAL_JSON.replace(b"10.0.100", b"12.0.100"))
        self.assertEqual(subject.update_files(self.root, channels), [])

    def test_end_of_support_drops_framework_without_touching_global_json(self):
        channels = subject.supported_lts_channels(set_phase(load_fixture(), "8.0", "eol"))

        changed = subject.update_files(self.root, channels)

        self.assertEqual([path.name for path in changed], ["Directory.Build.props"])
        self.assertEqual(
            (self.root / "Directory.Build.props").read_bytes(),
            PROPS.replace(b">net10.0;net8.0<", b">net10.0<"))
        self.assertEqual(subject.update_files(self.root, channels), [])

    def test_fails_when_a_property_is_missing(self):
        (self.root / "Directory.Build.props").write_bytes(PROPS.replace(b"LatestNetTargetFramework", b"Other"))

        with self.assertRaisesRegex(ValueError, "exactly one match"):
            subject.update_files(self.root, [(12, 0), (10, 0)])

    def test_writes_nothing_when_global_json_has_no_version(self):
        (self.root / "global.json").write_bytes(GLOBAL_JSON.replace(b'"version"', b'"allowPrerelease"'))

        with self.assertRaisesRegex(ValueError, "exactly one match"):
            subject.update_files(self.root, [(12, 0), (10, 0)])
        self.assertEqual((self.root / "Directory.Build.props").read_bytes(), PROPS)


if __name__ == "__main__":
    unittest.main()
