# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""First-party ``actions/*`` pinned to commit SHAs (issue #793), plus the compliance audit job's timeout (#789).

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_actions_org_pins.py'

The ``workflow-permissions`` job in build-and-test.yml runs this file on every pull request.
"""
import re
import unittest
from collections import Counter
from pathlib import Path

import yaml

WORKFLOW_DIR = Path(__file__).resolve().parent

# A ``uses:`` line, with an optional leading list dash and an optional trailing comment.
USES_LINE = re.compile(r"^\s*(?:-\s+)?uses:\s*(?P<ref>\S+)(?:\s+#\s*(?P<comment>.*?))?\s*$")
SHA_REVISION = re.compile(r"^[0-9a-f]{40}$")
# The comment starts with the release tag (``# v7.0.1``); anything after it is explanation.
TAG_COMMENT = re.compile(r"^v?\d+(?:\.\d+)*(?:[,\s]|$)")

# The major each action must stay on. compliance-audit.yml was still on ``@v4`` when this issue started and is moved
# to the current major while pinning, so a pin that quietly drifted back to v4 (or forward to v8) has to fail here.
EXPECTED_MAJOR = {
    "actions/checkout": 7,
    "actions/setup-node": 7,
    "actions/setup-dotnet": 6,
    "actions/cache": 6,
    "actions/setup-python": 7,
    "actions/setup-java": 6,
    "actions/upload-artifact": 7,
}

# The references the issue lists, as floors rather than exact counts: a deleted or renamed job must fail loudly, a new
# job that uses one of these actions must not. The issue lists 74 lines; the workflow-permissions job (#790) adds two.
MINIMUM_REFERENCES = {
    "actions/checkout": 34,
    "actions/setup-node": 15,
    "actions/setup-dotnet": 7,
    "actions/cache": 3,
    "actions/setup-python": 3,
    "actions/setup-java": 2,
    "actions/upload-artifact": 3,
}


def action_references():
    """Yield ``(workflow, line number, action, revision, comment)`` for every remote ``uses:`` line.

    Local composite actions (``./``) and Docker references are skipped.

    :return: Generator of the parsed reference tuples.
    """
    for path in sorted(WORKFLOW_DIR.glob("*.yml")):
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            match = USES_LINE.match(line)
            if not match:
                continue
            ref = match.group("ref")
            if ref.startswith(("./", "docker://")):
                continue
            action, _, revision = ref.rpartition("@")
            yield path.name, number, action, revision, match.group("comment")


def actions_org_references():
    """Yield only the GitHub-owned ``actions/*`` references parsed from the workflows.

    :return: Generator of ``(workflow, line number, action, revision, comment)`` tuples.
    """
    for reference in action_references():
        if reference[2].startswith("actions/"):
            yield reference


class ComplianceAuditJobTimeoutTests(unittest.TestCase):
    """Proves a hung compliance audit step cannot hold four matrix runners for GitHub's six hour default."""

    WORKFLOW = "compliance-audit.yml"

    def load(self):
        """Load the compliance audit workflow as parsed YAML.

        :return: The workflow mapping.
        """
        return yaml.safe_load((WORKFLOW_DIR / self.WORKFLOW).read_text(encoding="utf-8"))

    def test_the_audit_job_has_a_twenty_minute_timeout(self):
        """Issue #789: the matrix runs four frameworks, so one hung step pins four runners for the six hour default;
        the ``audit`` job must therefore declare ``timeout-minutes: 20`` on its GitHub-hosted runner."""
        job = self.load()["jobs"]["audit"]
        self.assertEqual("ubuntu-latest", job["runs-on"])
        self.assertEqual(20, job.get("timeout-minutes"), "the audit job has no 20 minute timeout")

    def test_every_job_in_the_audit_workflow_declares_a_timeout(self):
        """A job added later would silently get the six hour default again, so every job in this workflow, not just
        the one the issue names, has to set its own ``timeout-minutes``."""
        jobs = self.load()["jobs"]
        self.assertTrue(jobs, "the compliance audit workflow declares no jobs")
        for name, job in jobs.items():
            with self.subTest(job=name):
                self.assertIn("timeout-minutes", job, f"job '{name}' has no timeout-minutes")


class FirstPartyActionPinTests(unittest.TestCase):
    """Proves the GitHub-owned actions in these workflows can only run code the pinned commit contains."""

    def test_first_party_actions_run_from_a_commit_sha(self):
        """A moving tag such as ``@v7`` lets whoever controls it change the code that runs in the release workflows,
        so every ``actions/*`` reference must name a full 40-character commit SHA and keep the release tag that was
        verified against it in a trailing comment."""
        references = list(actions_org_references())
        self.assertTrue(references, "no first-party actions found; the scan is not seeing the workflows")
        for workflow, line, action, revision, comment in references:
            with self.subTest(workflow=workflow, line=line, action=action):
                self.assertRegex(revision, SHA_REVISION,
                                 f"{workflow}:{line} {action} does not run from a commit SHA")
                self.assertIsNotNone(comment, f"{workflow}:{line} {action} has no release tag comment")
                self.assertRegex(comment, TAG_COMMENT,
                                 f"{workflow}:{line} {action} has no '# <tag>' comment")

    def test_each_action_uses_one_sha_everywhere(self):
        """The issue pins each action once and reuses that SHA, which is what lets Dependabot group the updates, so
        one action appearing under two different SHAs means a pin was missed or hand-edited inconsistently."""
        revisions = {}
        for workflow, line, action, revision, _ in actions_org_references():
            revisions.setdefault(action, set()).add(revision)
        for action, found in sorted(revisions.items()):
            with self.subTest(action=action):
                self.assertEqual(1, len(found), f"{action} is pinned to {sorted(found)}")

    def test_the_actions_named_in_the_issue_are_all_pinned(self):
        """The scan is only worth anything if it actually reaches the actions the issue lists, so each of the seven
        must appear at least as often as the issue does; a deleted or renamed job would otherwise escape the guard."""
        counts = Counter(action for _, _, action, revision, _ in actions_org_references()
                         if SHA_REVISION.match(revision))
        for action, minimum in MINIMUM_REFERENCES.items():
            with self.subTest(action=action):
                self.assertGreaterEqual(counts[action], minimum,
                                        f"{action} is pinned {counts[action]} time(s), expected at least {minimum}")

    def test_actions_stay_on_the_selected_major(self):
        """The issue pins the latest release of the major already in use, moving only the v4 compliance-audit lines,
        so each pinned reference's tag comment must report that major: a Dependabot update that crosses one fails."""
        for workflow, line, action, revision, comment in actions_org_references():
            expected = EXPECTED_MAJOR.get(action)
            if expected is None:
                continue
            tag_major = re.match(r"^v?(\d+)", comment or "")
            with self.subTest(workflow=workflow, line=line, action=action):
                self.assertIsNotNone(tag_major,
                                     f"{workflow}:{line} {action} has no tag comment to read the major from")
                self.assertEqual(expected, int(tag_major.group(1)),
                                 f"{workflow}:{line} {action} moved off major {expected}")

    def test_every_listed_action_is_covered_by_the_major_guard(self):
        """A pin on an action missing from ``EXPECTED_MAJOR`` would pass the major check untouched, so the set of
        actions actually referenced has to be exactly the seven this issue pins."""
        referenced = {action for _, _, action, _, _ in actions_org_references()}
        self.assertEqual(set(EXPECTED_MAJOR), referenced,
                         "the workflows reference an actions/* action this guard does not know about")

    def test_all_workflows_still_parse(self):
        """The pins are only worth anything if the edited files are still valid workflow YAML, so every file in this
        directory has to load as a mapping that declares jobs."""
        files = sorted(WORKFLOW_DIR.glob("*.yml"))
        self.assertTrue(files, "no workflow files found")
        for path in files:
            with self.subTest(workflow=path.name):
                data = yaml.safe_load(path.read_text(encoding="utf-8"))
                self.assertIsInstance(data, dict)
                self.assertIn("jobs", data)


if __name__ == "__main__":
    unittest.main()
