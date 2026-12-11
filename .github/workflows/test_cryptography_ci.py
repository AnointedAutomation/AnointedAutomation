# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""The cryptography test gate runs on every pull request (issues #738 and #743, epic #736).

The cryptography test project is where the epic's proof lives: the RFC, NIST and Wycheproof vectors, our own
regression corpus, the vector coverage gate that refuses a corpus file no test consumes, and the debug-only
zeroing tests. A test project that no workflow runs proves nothing, so these tests pin the two `dotnet test`
steps that execute it and the corpus that reaches them.

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_cryptography_ci.py'

The ``workflow-permissions`` job in build-and-test.yml runs this file on every pull request.
"""
import unittest
import xml.etree.ElementTree as ElementTree
from pathlib import Path

import yaml

WORKFLOW_DIR = Path(__file__).resolve().parent
REPO_ROOT = WORKFLOW_DIR.parents[1]
DOTNET_DIR = REPO_ROOT / "dotnet"

BUILD_WORKFLOW = "build-and-test.yml"
GUARD_FILE = "test_cryptography_ci.py"
TEST_PROJECT = "AnointedAutomation.Cryptography.Tests/AnointedAutomation.Cryptography.Tests.csproj"
TEST_PROJECT_PATH = DOTNET_DIR / TEST_PROJECT
TEST_CSPROJ_PATH = TEST_PROJECT_PATH
ZEROING_TEST_FILE = DOTNET_DIR / "AnointedAutomation.Cryptography.Tests" / "ZeroingTests.cs"
VECTOR_MANIFEST_FILE = DOTNET_DIR / "AnointedAutomation.Cryptography.Tests" / "VectorManifest.cs"
VECTOR_DIR = DOTNET_DIR / "AnointedAutomation.Cryptography.Tests" / "Vectors"


def load_workflow(name):
    """Parse one workflow file from this directory.

    :param name: File name of the workflow.
    :return: The parsed YAML mapping.
    """
    return yaml.safe_load((WORKFLOW_DIR / name).read_text(encoding="utf-8")) or {}


def job(name):
    """Return one job of the build workflow.

    :param name: Job name.
    :return: The parsed job mapping, or an empty mapping when the job is gone.
    """
    return (load_workflow(BUILD_WORKFLOW).get("jobs") or {}).get(name) or {}


def run_commands(job_name):
    """Yield the ``run`` command of every step of one job.

    :param job_name: Job name.
    :return: Generator of command strings.
    """
    for step in job(job_name).get("steps") or []:
        command = step.get("run")
        if command:
            yield str(command)


def cryptography_test_commands(job_name):
    """Yield the commands of one job that run the cryptography test project.

    :param job_name: Job name.
    :return: List of command strings.
    """
    return [command for command in run_commands(job_name) if f"dotnet test {TEST_PROJECT}" in command]


def triggers(workflow):
    """Return the pull request branches a workflow declares.

    PyYAML reads the bare ``on`` key as the boolean ``True``, so both spellings are looked up.

    :param workflow: Parsed workflow mapping.
    :return: The ``pull_request`` trigger mapping, or an empty mapping.
    """
    trigger = workflow.get(True, workflow.get("on")) or {}
    return trigger.get("pull_request") or {}


class CryptographyCiTests(unittest.TestCase):
    """Proves the epic's cryptography tests are executed by CI instead of only being committed."""

    def test_the_cryptography_tests_run_in_release_on_a_pull_request(self):
        """The RFC, NIST and Wycheproof vector tests and the vector coverage gate only fail a change if the `test`
        job runs them, and that job only runs on a pull request, so the project must appear there in Release."""
        self.assertTrue(triggers(load_workflow(BUILD_WORKFLOW)),
                        f"{BUILD_WORKFLOW} no longer triggers on pull requests, so its test job gates nothing")
        commands = cryptography_test_commands("test")
        self.assertTrue(commands, f"the test job of {BUILD_WORKFLOW} never runs {TEST_PROJECT}")
        release = [command for command in commands if "--configuration Release" in command]
        self.assertTrue(release,
                        f"the cryptography tests only run outside Release: {commands}; the gate must use the "
                        "configuration the release ships")

    def test_the_vector_corpus_is_copied_next_to_the_test_run(self):
        """The coverage gate enumerates `Vectors/**/*.json` from the test output directory, so a corpus that is not
        copied there would leave the gate scanning an empty folder and passing vacuously."""
        self.assertTrue(TEST_CSPROJ_PATH.is_file(), f"{TEST_CSPROJ_PATH} is missing")
        root = ElementTree.parse(TEST_CSPROJ_PATH).getroot()
        includes = [item.get("Include", "") for item in root.iter("Content")]
        vector_includes = [value for value in includes if value.startswith("Vectors")]
        self.assertTrue(vector_includes,
                        f"{TEST_CSPROJ_PATH.name} copies no Vectors content, so the gate sees no corpus")
        self.assertTrue(any(value.endswith("*.json") for value in vector_includes),
                        f"the copied Vectors content is not the JSON corpus: {vector_includes}")
        copied = [item.get("CopyToOutputDirectory") for item in root.iter("Content")
                  if item.get("Include", "").startswith("Vectors")]
        self.assertTrue(all(value for value in copied),
                        f"a Vectors item has no CopyToOutputDirectory: {copied}")
        self.assertTrue(VECTOR_DIR.is_dir(), f"{VECTOR_DIR} is missing")
        vector_files = list(VECTOR_DIR.rglob("*.json"))
        self.assertTrue(vector_files, f"no vector files under {VECTOR_DIR}")
        self.assertTrue(VECTOR_MANIFEST_FILE.is_file(),
                        f"{VECTOR_MANIFEST_FILE.name} is missing, so no file is listed as covered or pending")

    def test_the_zeroing_tests_run_in_a_debug_build(self):
        """The key zeroing evidence is compiled under `#if DEBUG`, so a Release-only CI run silently skips it: the
        workflow must run the ZeroingTests filter in Debug, and the source must still be debug-guarded so this
        test tells the truth about why a second run exists."""
        self.assertTrue(ZEROING_TEST_FILE.is_file(), f"{ZEROING_TEST_FILE} is missing")
        source = ZEROING_TEST_FILE.read_text(encoding="utf-8")
        self.assertIn("#if DEBUG", source,
                      f"{ZEROING_TEST_FILE.name} is no longer debug-only, so either the extra CI run or the "
                      "release gate evidence in docs/CHAT_SECURITY.md needs revisiting")
        debug = [command for command in cryptography_test_commands("test") if "--configuration Debug" in command]
        self.assertTrue(debug, f"the test job never runs {TEST_PROJECT} in Debug")
        self.assertTrue(any("ZeroingTests" in command for command in debug),
                        f"the Debug run does not select the zeroing tests: {debug}")

    def test_every_guarded_project_exists_where_the_workflow_points(self):
        """Each `dotnet test` path in the guard is relative to the workflow's working directory, so a renamed or moved
        project would leave the step failing on a missing file instead of running the tests it names."""
        working_directory = job("test").get("defaults", {}).get("run", {}).get("working-directory")
        self.assertEqual("dotnet", working_directory,
                         f"the test job works from {working_directory!r}, so the guard's project paths are wrong")
        commands = cryptography_test_commands("test")
        self.assertTrue(commands, f"the test job never runs {TEST_PROJECT}")
        self.assertTrue(TEST_PROJECT_PATH.is_file(), f"{TEST_PROJECT_PATH} is missing")

    def test_the_guard_itself_runs_in_ci(self):
        """A guard no job invokes can be deleted together with the steps it protects, so the workflow-permissions job
        of the same pull request workflow must run this file."""
        commands = " ".join(run_commands("workflow-permissions"))
        self.assertIn(GUARD_FILE, commands,
                      f"the workflow-permissions job does not run {GUARD_FILE}")


if __name__ == "__main__":
    unittest.main()
