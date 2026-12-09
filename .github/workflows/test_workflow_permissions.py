# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Least-privilege token scopes in the two publish workflows (issue #790).

Run: python3 -m pip install pyyaml
     python3 -m unittest discover -s .github/workflows -p 'test_workflow_permissions.py'

The ``workflow-permissions`` job in build-and-test.yml runs this file on every pull request.
"""
import unittest
from pathlib import Path

import yaml

WORKFLOW_DIR = Path(__file__).resolve().parent

# The workflow files, and the single job in each that needs the OIDC id-token.
PUBLISHING_JOB = {
    "nuget-publish.yml": "publish-release",
    "pypi-publish.yml": "publish",
}

# The jobs that only read the repository and must therefore inherit the read-only scope.
READ_ONLY_JOB = {
    "nuget-publish.yml": "test-framework-windows",
    "pypi-publish.yml": "detect",
}


def load_workflow(name):
    """Parse one workflow file from this directory.

    :param name: File name of the workflow.
    :return: The parsed YAML mapping.
    """
    return yaml.safe_load((WORKFLOW_DIR / name).read_text(encoding="utf-8"))


class PublishWorkflowPermissionsTests(unittest.TestCase):
    """Proves both publish workflows declare least privilege instead of relying on the repository default."""

    def test_top_level_permissions_are_contents_read_only(self):
        """A top-level scope of exactly ``contents: read`` is what stops every job that declares nothing from
        inheriting a read-write repository default, so the whole token surface of these workflows is checked."""
        for name in PUBLISHING_JOB:
            with self.subTest(workflow=name):
                self.assertEqual({"contents": "read"}, load_workflow(name).get("permissions"))

    def test_every_job_resolves_an_explicit_permission_scope(self):
        """Every job must inherit the workflow block or declare its own, which is the acceptance check that no job
        is left depending on the repository-wide GITHUB_TOKEN setting."""
        for name in PUBLISHING_JOB:
            data = load_workflow(name)
            self.assertIn("jobs", data)
            for job_name, job in data["jobs"].items():
                with self.subTest(workflow=name, job=job_name):
                    self.assertTrue("permissions" in data or "permissions" in job,
                                    f"{name}:{job_name} has no permissions block")

    def test_read_only_jobs_inherit_the_workflow_scope(self):
        """The test-only and detection jobs declare no scope of their own, so the effective scope for
        ``test-framework-windows`` and ``detect`` is the top-level ``contents: read`` and nothing more."""
        for name, job_name in READ_ONLY_JOB.items():
            data = load_workflow(name)
            with self.subTest(workflow=name, job=job_name):
                self.assertNotIn("permissions", data["jobs"][job_name])
                self.assertEqual({"contents": "read"}, data["permissions"])

    def test_read_only_jobs_never_mutate_the_repository(self):
        """The inherited scope is only safe if those jobs really need nothing write-capable, so their steps are
        checked for the token and for pushing; a step that needed either would fail with 403 instead."""
        for name, job_name in READ_ONLY_JOB.items():
            job_text = yaml.safe_dump(load_workflow(name)["jobs"][job_name])
            with self.subTest(workflow=name, job=job_name):
                self.assertNotIn("GITHUB_TOKEN", job_text)
                self.assertNotIn("git push", job_text)

    def test_publishing_jobs_keep_oidc_write_and_read_contents(self):
        """``publish-release`` and ``publish`` keep exactly ``id-token: write`` and ``contents: read``; dropping the
        id-token would break NuGet and PyPI Trusted Publishing, and adding anything else would widen the token."""
        for name, job_name in PUBLISHING_JOB.items():
            job = load_workflow(name)["jobs"][job_name]
            with self.subTest(workflow=name, job=job_name):
                self.assertEqual({"id-token": "write", "contents": "read"}, job["permissions"])


if __name__ == "__main__":
    unittest.main()
