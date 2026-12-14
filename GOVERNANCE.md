# Governance

Jesus is King ✝️

This document explains who runs the AnointedAutomation open source libraries and how decisions are made.

## Ownership

The project is maintained and funded by **Anointed Automation Corporation**, a Georgia (US) corporation, and released
under the [MIT License](LICENSE) (see LICENSE for the copyright holder). The corporation pays for its development and
infrastructure.

## Roles

| Role | Who | What they do |
|---|---|---|
| Lead maintainer | Alexander Fields ([@roku674](https://github.com/roku674)) | Sets direction, assigns and reviews work, oversees releases, handles security reports |
| Contributors | Anyone, including contract developers (currently [@EmpressCatbug](https://github.com/EmpressCatbug)) | Open issues and pull requests |
| Automated agents | AI coding agents run by the maintainer | Draft pull requests from assigned issues; they never release |

[.github/CODEOWNERS](.github/CODEOWNERS) names the lead maintainer as the owner of every path.

## How changes are made

This is the process the project follows:

1. Work starts from a GitHub issue that describes the problem or feature.
2. Changes go to the `develop` branch through a pull request; changes are not pushed to `develop` or `master` directly
   (automated version bumps by the release workflow are the exception).
3. Every pull request is reviewed before merge: a pull request into `develop` merges only after the automated
   Claude code review approves its latest commit, and a release pull
   request into `master` merges automatically once the Claude review approves its latest commit and CI passes (the
   lead maintainer can also merge it). It must also
   pass CI: builds and tests for each language, CodeQL and the analyzer rules in
   [CONTRIBUTING.md](CONTRIBUTING.md).
4. Releases move `develop` to `master` through a dated release pull request. A merge to `master` publishes the
   changed packages to NuGet, npm, PyPI and Maven Central; PHP (Packagist) and Swift releases are published from
   git tags.

## Decision making

The lead maintainer makes final decisions after discussion on the issue or pull request. Anyone may propose a change
by opening an issue. Breaking changes are called out in the package's CHANGELOG and follow semantic versioning.

## Becoming a maintainer

A contributor who has made sustained, high-quality contributions may be invited by the lead maintainer to become a
maintainer with review and merge rights. Maintainers will be listed in this file.

## Security

Vulnerabilities are handled privately as described in [SECURITY.md](SECURITY.md).

## Changes to this document

Changes to this governance document go through a pull request approved by the lead maintainer.
