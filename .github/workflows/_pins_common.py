# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Shared helpers for the workflow action-pin and checkout-guards tests.

Extracted so ``test_action_pins.py`` and ``test_actions_org_pins.py`` share one copy of the ``uses:`` scanning
helpers instead of duplicating them. The classes here are plain mixins (not ``unittest.TestCase`` subclasses) so the
test runner never collects them directly; each test module subclasses a mixin together with ``unittest.TestCase``.
"""
import re
from collections import Counter
from pathlib import Path

import yaml

WORKFLOW_DIR = Path(__file__).resolve().parent

# A ``uses:`` line, with an optional leading list dash and an optional trailing comment.
USES_LINE = re.compile(r"^\s*(?:-\s+)?uses:\s*(?P<ref>\S+)(?:\s+#\s*(?P<comment>.*?))?\s*$")
SHA_REVISION = re.compile(r"^[0-9a-f]{40}$")
# The comment starts with the release tag (``# v4.39.6``); anything after it is explanation.
TAG_COMMENT = re.compile(r"^v?\d+(?:\.\d+)*(?:[,\s]|$)")


def action_references(skip_prefixes=("./", "actions/", "docker://")):
    """Yield ``(workflow, line number, action, revision, comment)`` for every remote ``uses:`` line.

    Local composite actions (``./``), Docker references, and any additional ``skip_prefixes`` are skipped.

    :return: Generator of the parsed reference tuples.
    """
    for path in sorted(WORKFLOW_DIR.glob("*.yml")):
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            match = USES_LINE.match(line)
            if not match:
                continue
            ref = match.group("ref")
            if ref.startswith(skip_prefixes):
                continue
            action, _, revision = ref.rpartition("@")
            yield path.name, number, action, revision, match.group("comment")


def repository(action):
    """Return the ``owner/repo`` the action belongs to.

    :param action: Action path such as ``github/codeql-action/init``.
    :return: The ``owner/repo`` prefix.
    """
    return "/".join(action.split("/")[:2])


def actions_org_references():
    """Yield only the GitHub-owned ``actions/*`` references parsed from the workflows.

    :return: Generator of ``(workflow, line number, action, revision, comment)`` tuples.
    """
    for reference in action_references(skip_prefixes=("./", "docker://")):
        if reference[2].startswith("actions/"):
            yield reference


def load_workflow(path):
    """Parse one workflow file from this directory.

    :param path: Path of the workflow file.
    :return: The parsed YAML mapping.
    """
    return yaml.safe_load(path.read_text(encoding="utf-8")) or {}


def checkout_steps(path):
    """Yield the ``(job name, step)`` pairs of every ``actions/checkout`` step in a workflow.

    :param path: Path of the workflow file.
    :return: Generator of ``(job name, step mapping)`` pairs.
    """
    for job_name, job in (load_workflow(path).get("jobs") or {}).items():
        for step in (job or {}).get("steps") or []:
            if str(step.get("uses", "")).startswith("actions/checkout"):
                yield job_name, step


class _WorkflowParseMixin:
    """Shared ``test_all_workflows_still_parse`` for every workflow-guard test module."""

    def test_all_workflows_still_parse(self):
        """The pins are only worth anything if the edited files are still valid workflow YAML, so every file in this
        directory has to load as a mapping that declares jobs."""
        files = sorted(WORKFLOW_DIR.glob("*.yml"))
        self.assertTrue(files, "no workflow files found")
        for path in files:
            with self.subTest(workflow=path.name):
                data = load_workflow(path)
                self.assertIsInstance(data, dict)
                self.assertIn("jobs", data)


class _PinGuardMixin(_WorkflowParseMixin):
    """Shared assertions for the action-pin guards. Subclasses supply the reference source and expected majors."""

    EXPECTED_MAJOR = {}
    MINIMUM_REFERENCES = {}
    REF_LABEL = ""

    def _references(self):
        raise NotImplementedError

    def _action_key(self, action):
        return action

    def test_actions_run_from_a_commit_sha(self):
        """Every remote action must name a full commit SHA and keep the release tag in a trailing comment."""
        references = list(self._references())
        self.assertTrue(references, f"no {self.REF_LABEL} actions found; the scan is not seeing the workflows")
        for workflow, line, action, revision, comment in references:
            with self.subTest(workflow=workflow, line=line, action=action):
                self.assertRegex(revision, SHA_REVISION,
                                 f"{workflow}:{line} {action} does not run from a commit SHA")
                self.assertIsNotNone(comment, f"{workflow}:{line} {action} has no release tag comment")
                self.assertRegex(comment, TAG_COMMENT,
                                 f"{workflow}:{line} {action} has no '# <tag>' comment")

    def test_the_actions_named_in_the_issue_are_all_pinned(self):
        """Each action the issue lists must appear at least as often as the issue does."""
        counts = Counter(self._action_key(action) for _, _, action, revision, _ in self._references()
                         if SHA_REVISION.match(revision))
        for action, minimum in self.MINIMUM_REFERENCES.items():
            with self.subTest(action=action):
                self.assertGreaterEqual(counts[action], minimum,
                                        f"{action} is pinned {counts[action]} time(s), expected at least {minimum}")

    def test_pins_stay_on_the_selected_major(self):
        """Each pinned reference's tag comment must report the selected major."""
        for workflow, line, action, revision, comment in self._references():
            expected = self.EXPECTED_MAJOR.get(self._action_key(action))
            if expected is None:
                continue
            tag_major = re.match(r"^v?(\d+)", comment or "")
            with self.subTest(workflow=workflow, line=line, action=action):
                self.assertIsNotNone(tag_major, f"{workflow}:{line} {action} has no tag comment to read the major from")
                self.assertEqual(expected, int(tag_major.group(1)),
                                 f"{workflow}:{line} {action} moved off major {expected}")
