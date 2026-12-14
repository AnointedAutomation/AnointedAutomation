# Security Policy

Jesus is King ✝️

## Supported versions

Each package in this repository is versioned on its own. We fix security issues in the **latest published
release of each package** (NuGet, npm, PyPI and Maven Central, plus tagged PHP and Swift releases). Older releases do not get patches:
upgrade to the latest version to receive a fix.

## Reporting a vulnerability

Please do not open a public issue for a security problem.

Report it privately through GitHub:
[Report a vulnerability](https://github.com/AnointedAutomation/AnointedAutomation/security/advisories/new)
(Security tab, "Report a vulnerability"). If you cannot use GitHub, email fields.alexander@anointedautomation.net
with "SECURITY" in the subject.

Include the package and version, what an attacker can do, and steps or code to reproduce it.

## What to expect

- We aim to acknowledge your report within 3 business days.
- We aim to send a first assessment (accepted or declined, with our reasons) within 10 business days.
- For an accepted report we fix it, publish patched releases, and publish a GitHub security advisory (with a CVE
  when it applies). We credit you in the advisory unless you ask us not to.
- We ask you to keep the details private until the fix is released, and we aim to release it within 90 days.

## How we keep the code secure

- CodeQL code scanning and Dependabot run on this repository.
- Changes land through reviewed pull requests (see [GOVERNANCE.md](GOVERNANCE.md)).
- The build enforces our analyzer rules, including logging every caught exception (AA0005) and no empty catch
  blocks (AA0006).
