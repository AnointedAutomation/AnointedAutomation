# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Third-party actions pinned to commit SHAs (issue #792).

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_action_pins.py'

The ``workflow-permissions`` job in build-and-test.yml runs this file on every pull request.
"""
import unittest

from _pins_common import SHA_REVISION, _PinGuardMixin, action_references, repository


class ThirdPartyActionPinTests(_PinGuardMixin, unittest.TestCase):
    """Proves the third-party actions in these workflows can only run code the pinned commit contains."""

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

    REF_LABEL = "third-party"

    # Pinned before this issue (security audit #240) and must stay pinned.
    ALREADY_PINNED = {
        ("pypi-publish.yml", "pypa/gh-action-pypi-publish"),
        ("nuget-publish.yml", "NuGet/login"),
    }

    def _references(self):
        return action_references()

    def _action_key(self, action):
        return repository(action)

    def test_already_pinned_actions_keep_their_pins(self):
        """``pypa/gh-action-pypi-publish`` and ``NuGet/login`` were SHA-pinned before this issue; reworking the other
        actions must not unpin them, which would reopen the OIDC publish path to a moving tag."""
        pinned = {(workflow, action) for workflow, _, action, revision, _ in action_references()
                  if SHA_REVISION.match(revision)}
        for expected in self.ALREADY_PINNED:
            with self.subTest(workflow=expected[0], action=expected[1]):
                self.assertIn(expected, pinned, f"{expected[1]} is no longer pinned in {expected[0]}")


if __name__ == "__main__":
    unittest.main()
