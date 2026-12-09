# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""``persist-credentials: false`` on every checkout that never pushes (issue #791).

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_checkout_persist_credentials.py'

The ``workflow-permissions`` job in build-and-test.yml runs this file on every pull request.
"""
import unittest
from pathlib import Path

import yaml

WORKFLOW_DIR = Path(__file__).resolve().parent

# These workflows push with the checkout credential on purpose (a develop commit, a develop force-push and a release
# tag), so the checkout token has to stay in .git/config there.
PUSHING_WORKFLOWS = {"version-increment.yml", "rebase-develop.yml", "swift-sso-release.yml"}

# Issue #791 lists 34 checkout steps. The workflow-permissions job added by issue #790 contributes one more, so the
# guard is a floor rather than an exact count: a job that disappears should fail loudly, a job that is added should not.
MINIMUM_HARDENED_CHECKOUTS = 34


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


class CheckoutPersistCredentialsTests(unittest.TestCase):
    """Proves the checkout token is left in .git/config only where a later step really pushes."""

    def test_every_non_pushing_checkout_disables_persisted_credentials(self):
        """``actions/checkout`` writes the token into .git/config unless told otherwise, and every later step (npm,
        pip, composer, gradle lifecycle scripts, third-party actions) can read it, so each checkout in a workflow that
        never pushes must set ``persist-credentials: false``."""
        hardened = 0
        for path in sorted(WORKFLOW_DIR.glob("*.yml")):
            if path.name in PUSHING_WORKFLOWS:
                continue
            for job_name, step in checkout_steps(path):
                with self.subTest(workflow=path.name, job=job_name):
                    self.assertIs(False, (step.get("with") or {}).get("persist-credentials"),
                                  f"{path.name}:{job_name} leaves the checkout token in .git/config")
                    hardened += 1
        self.assertGreaterEqual(hardened, MINIMUM_HARDENED_CHECKOUTS,
                                f"only {hardened} checkouts found; the scan is not seeing the workflows")

    def test_pushing_workflows_keep_their_persisted_credentials(self):
        """The three workflows that push on purpose need the credential that ``actions/checkout`` persists, so they
        must not opt out; an over-eager hardening pass here would break the version bump, the develop rebase and the
        release tag."""
        for name in PUSHING_WORKFLOWS:
            steps = list(checkout_steps(WORKFLOW_DIR / name))
            with self.subTest(workflow=name):
                self.assertTrue(steps, f"{name} has no checkout step to check")
                for job_name, step in steps:
                    self.assertNotIn("persist-credentials", step.get("with") or {},
                                     f"{name}:{job_name} must keep the persisted credential")

    def test_existing_checkout_inputs_are_preserved(self):
        """Adding the new input must not drop the inputs that were already there: the release jobs still need full
        history for version tags, and the version bump still needs its own ref and merge token."""
        release = dict(checkout_steps(WORKFLOW_DIR / "nuget-publish.yml"))["publish-release"]
        self.assertEqual(0, release["with"]["fetch-depth"])
        self.assertIs(False, release["with"]["persist-credentials"])

        bump = dict(checkout_steps(WORKFLOW_DIR / "version-increment.yml"))["version-check-and-increment"]
        self.assertEqual("develop", bump["with"]["ref"])
        self.assertEqual("${{ secrets.MERGE_TOKEN }}", bump["with"]["token"])

    def test_hardened_jobs_never_push_or_use_the_default_token(self):
        """Running a hardened job is only safe if nothing in it needs a credential: a ``git push``, a ``gh`` call on
        the default token or a ``github.token`` reference would fail with a 403 once the token is gone, so no such
        step may exist in a job whose checkout was hardened."""
        for path in sorted(WORKFLOW_DIR.glob("*.yml")):
            if path.name in PUSHING_WORKFLOWS:
                continue
            for job_name, job in (load_workflow(path).get("jobs") or {}).items():
                if not any(str(step.get("uses", "")).startswith("actions/checkout")
                           for step in (job or {}).get("steps") or []):
                    continue
                job_text = yaml.safe_dump(job)
                with self.subTest(workflow=path.name, job=job_name):
                    for forbidden in ("git push", "GH_TOKEN", "GITHUB_TOKEN", "github.token"):
                        self.assertNotIn(forbidden, job_text,
                                         f"{path.name}:{job_name} uses {forbidden} after a hardened checkout")

    def test_all_workflows_still_parse(self):
        """The guard is only worth anything if the edited files are still valid workflow YAML, so every file in this
        directory has to load as a mapping that declares jobs."""
        files = sorted(WORKFLOW_DIR.glob("*.yml"))
        self.assertTrue(files, "no workflow files found")
        for path in files:
            with self.subTest(workflow=path.name):
                data = load_workflow(path)
                self.assertIsInstance(data, dict)
                self.assertIn("jobs", data)


if __name__ == "__main__":
    unittest.main()
