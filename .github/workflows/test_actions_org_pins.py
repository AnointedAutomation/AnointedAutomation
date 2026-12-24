# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""First-party ``actions/*`` pinned to commit SHAs (issue #793).

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_actions_org_pins.py'

The ``workflow-permissions`` job in build-and-test.yml runs this file on every pull request.
"""
import unittest
from collections import Counter

from _pins_common import SHA_REVISION, _PinGuardMixin, actions_org_references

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


class FirstPartyActionPinTests(_PinGuardMixin, unittest.TestCase):
    """Proves the GitHub-owned actions in these workflows can only run code the pinned commit contains."""

    REF_LABEL = "first-party"

    def _references(self):
        return actions_org_references()

    def _action_key(self, action):
        return action

    def test_each_action_uses_one_sha_everywhere(self):
        """The issue pins each action once and reuses that SHA, which is what lets Dependabot group the updates, so
        one action appearing under two different SHAs means a pin was missed or hand-edited inconsistently."""
        revisions = {}
        for workflow, line, action, revision, _ in self._references():
            revisions.setdefault(action, set()).add(revision)
        for action, found in sorted(revisions.items()):
            with self.subTest(action=action):
                self.assertEqual(1, len(found), f"{action} is pinned to {sorted(found)}")

    def test_every_listed_action_is_covered_by_the_major_guard(self):
        """A pin on an action missing from ``EXPECTED_MAJOR`` would pass the major check untouched, so the set of
        actions actually referenced has to be exactly the seven this issue pins."""
        referenced = {action for _, _, action, _, _ in self._references()}
        self.assertEqual(set(EXPECTED_MAJOR), referenced,
                         "the workflows reference an actions/* action this guard does not know about")


if __name__ == "__main__":
    unittest.main()
