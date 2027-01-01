# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Third-party actions pinned to commit SHAs (issue #792).

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_action_pins.py'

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
# The comment starts with the release tag (``# v4.39.6``); anything after it is explanation.
TAG_COMMENT = re.compile(r"^v?\d+(?:\.\d+)*(?:[,\s]|$)")

# The major each action was selected on, so a Dependabot bump cannot quietly move the workflows across a major.
EXPECTED_MAJOR = {
    "shivammathur/setup-php": 2,
    "denoland/setup-deno": 2,
    "gradle/actions": 6,
    "github/codeql-action": 4,
}

# The references the issue lists: setup-php three times, CodeQL three times, setup-gradle twice, setup-deno once.
# A floor, not an exact count, so adding a job that uses one of these actions does not fail the guard.
MINIMUM_REFERENCES = {
    "shivammathur/setup-php": 3,
    "denoland/setup-deno": 1,
    "gradle/actions": 2,
    "github/codeql-action": 3,
}

# Pinned before this issue (security audit #240) and must stay pinned.
ALREADY_PINNED = {
    ("pypi-publish.yml", "pypa/gh-action-pypi-publish"),
    ("nuget-publish.yml", "NuGet/login"),
}


def action_references():
    """Yield ``(workflow, line number, action, revision, comment)`` for every remote ``uses:`` line.

    Local composite actions (``./``), first-party ``actions/*`` (guarded by ``test_actions_org_pins.py``) and Docker
    references are skipped.

    :return: Generator of the parsed reference tuples.
    """
    for path in sorted(WORKFLOW_DIR.glob("*.yml")):
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            match = USES_LINE.match(line)
            if not match:
                continue
            ref = match.group("ref")
            if ref.startswith(("./", "actions/", "docker://")):
                continue
            action, _, revision = ref.rpartition("@")
            yield path.name, number, action, revision, match.group("comment")


def repository(action):
    """Return the ``owner/repo`` the action belongs to.

    :param action: Action path such as ``github/codeql-action/init``.
    :return: The ``owner/repo`` prefix.
    """
    return "/".join(action.split("/")[:2])


class ThirdPartyActionPinTests(unittest.TestCase):
    """Proves the third-party actions in these workflows can only run code the pinned commit contains."""

    def test_third_party_actions_run_from_a_commit_sha(self):
        """A floating tag such as ``@v2`` lets whoever controls that tag change the code that runs next to
        ``MERGE_TOKEN``, the Maven signing keys and OIDC publish rights, so every remote action must name a full
        40-character commit SHA and keep the human-readable release tag in a trailing comment."""
        references = list(action_references())
        self.assertTrue(references, "no third-party actions found; the scan is not seeing the workflows")
        for workflow, line, action, revision, comment in references:
            with self.subTest(workflow=workflow, line=line, action=action):
                self.assertRegex(revision, SHA_REVISION,
                                 f"{workflow}:{line} {action} does not run from a commit SHA")
                self.assertIsNotNone(comment, f"{workflow}:{line} {action} has no release tag comment")
                self.assertRegex(comment, TAG_COMMENT,
                                 f"{workflow}:{line} {action} has no '# <tag>' comment")

    def test_the_actions_named_in_the_issue_are_all_pinned(self):
        """The scan is only worth anything if it actually reaches the actions the issue lists, so each of the four
        must appear at least as often as the issue does; a deleted or renamed job would otherwise escape the guard."""
        counts = Counter(repository(action) for _, _, action, revision, _ in action_references()
                         if SHA_REVISION.match(revision))
        for action, minimum in MINIMUM_REFERENCES.items():
            with self.subTest(action=action):
                self.assertGreaterEqual(counts[action], minimum,
                                        f"{action} is pinned {counts[action]} time(s), expected at least {minimum}")

    def test_pins_stay_on_the_selected_major(self):
        """The issue pins the latest release of the major already in use and rules out a major jump, so each pinned
        reference's tag comment must report that major: a Dependabot update that crosses one has to fail here."""
        for workflow, line, action, revision, comment in action_references():
            expected = EXPECTED_MAJOR.get(repository(action))
            if expected is None:
                continue
            tag_major = re.match(r"^v?(\d+)", comment or "")
            with self.subTest(workflow=workflow, line=line, action=action):
                self.assertIsNotNone(tag_major, f"{workflow}:{line} {action} has no tag comment to read the major from")
                self.assertEqual(expected, int(tag_major.group(1)),
                                 f"{workflow}:{line} {action} moved off major {expected}")

    def test_already_pinned_actions_keep_their_pins(self):
        """``pypa/gh-action-pypi-publish`` and ``NuGet/login`` were SHA-pinned before this issue; reworking the other
        actions must not unpin them, which would reopen the OIDC publish path to a moving tag."""
        pinned = {(workflow, action) for workflow, _, action, revision, _ in action_references()
                  if SHA_REVISION.match(revision)}
        for expected in ALREADY_PINNED:
            with self.subTest(workflow=expected[0], action=expected[1]):
                self.assertIn(expected, pinned, f"{expected[1]} is no longer pinned in {expected[0]}")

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
