[← Back to Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)

# PROJECT STRUCTURE BUILD

## CI/CD Pipeline Overview
The AnointedAutomation solution uses GitHub Actions for automated build, test, and deployment with sophisticated version management and quality gates.

## GitHub Actions Workflows

### 1. build-and-test.yml (Continuous Integration)
**Triggers:**
- Pull requests to master and develop branches
- Push to master and develop branches

**Jobs:**
- **Build**: Compiles all projects in solution
- **Test**: Runs all test suites with code coverage
- **Coverage**: Collects XPlat Code Coverage data

**Environment:** Ubuntu-latest, .NET 10

### 2. nuget-publish.yml (Primary Publishing Pipeline)
**Triggers:**
- Push to master branch (production releases)
- Manual workflow dispatch

**Smart Features:**
- **Version Detection**: Only publishes packages with incremented versions
- **Selective Publishing**: Compares with NuGet.org to avoid duplicates
- **Dependency Resolution**: Uses `check-version-changes.sh` script

**Publishing Targets:**
1. **Primary**: NuGet.org (public packages)
2. **Secondary**: GitHub Packages (backup/internal)

**Required Secrets:**
- `NUGET_API_KEY` - NuGet.org publishing
- `GITHUB_TOKEN` - GitHub Packages publishing

### 3. publish-nuget.yml (Alternative Publishing)
**Triggers:**
- Manual workflow dispatch
- Release creation

**Features:**
- Simplified publishing workflow
- Direct package building and pushing
- Less sophisticated version checking

### 4. codeql-analysis.yml (Security Scanning)
**Triggers:**
- Weekly schedule (Saturdays at 5:47 UTC)
- Push to master branch
- Pull requests targeting master

**Analysis:**
- Static code analysis for security vulnerabilities
- Automated security scanning with CodeQL
- Integration with GitHub Security tab

### 5. coding-agent.yml (Coding agent on labeled issues)
**Trigger:** roku674 or EmpressCatbug adds a label to an issue one of them wrote: a plain `agent` (the Anointed Automation API picks the model at run time, see below) or `agent:<model>` (a manual override with a model on the allowlist, e.g. `agent:deepseek-v4-pro`).

**Model choice:** a plain `agent` label asks `GET /api/agent-office/models/recommend?task=coding&size=small|large` (the size comes from the issue's `pts:N` label, 5 points and up is large) and takes the first model of the answer: the cheapest expected cost per accepted PR from live prices, blocked routes, admin pins and our own record of how each model's PRs fared (API issue #3583). No model id lives in this repo. Every run reports its outcome back (`POST /api/agent-office/models/outcome`): a run that opens no PR is reported by `publish`, a PR by `coding-agent-outcome.yml` when it closes (merged = approved with green checks).

**Models** are called through the Anointed Automation API (Agent Office hosted inference, OpenAI-compatible route `/api/agent-office/inference/v1`), never with a provider key. The API enforces the allowlist and spend cap of the bot's Agent Office key and meters every call (API issue #3584).

**Jobs:**
- `token`: exchanges the long-lived `ANOINTED_AGENT_KEY` secret at `/api/auth/agent-token` for a 1-hour agent token, handed to the next jobs encrypted with `AGENT_HANDOFF_PASSPHRASE` (GitHub drops masked job outputs).
- `agent`: no `actions/checkout`; the model runs only inside a Docker container (unprivileged user, all capabilities dropped, no Docker socket, none of the runner environment) that clones this public repo itself, holding that clone, the label-time issue title and body (HTML comments stripped, comments never read) and the short-lived token. `git format-patch` also runs in the container. The host refuses output that is not plain files (symlinks) or contains the token before uploading it as an artifact.
- `publish`: never runs the model. Mints a GitHub App token (`ANOINTED_BOT_APP_ID` variable, `ANOINTED_BOT_PRIVATE_KEY` secret; contents, pull requests and issues only), applies the patches on a fresh checkout, refuses changes under `.github` or output containing the token, then pushes `bot/issue-<n>-<run id>` and opens a PR into develop with `Closes #<n>` and the `Estimate:` line (from the issue's `pts:N` label, mapped to hours, else the agent's own line). Every failure is commented on the issue with the run link.

## Manual Publishing Scripts

### publish-packages.sh
**Purpose:** Manual package publishing with comprehensive safety checks

**Features:**
- Version validation against NuGet.org
- Build verification before publishing
- Error handling and rollback capabilities
- Interactive confirmation prompts
- Comprehensive logging

**Usage:**
```bash
cd dotnet
./publish-packages.sh
```

Lives at `dotnet/publish-packages.sh` and changes to its own folder first, so package paths resolve
relative to `dotnet/`.

**Safety Checks:**
- Verifies .NET SDK installation
- Validates project build success
- Confirms version increments
- Checks NuGet API key configuration

## Build Configuration

### Solution Structure
- **Main Solution**: `dotnet/AnointedAutomation.sln` (all .NET projects, `Directory.Build.props` and
  `NuGet.config` live in `dotnet/`)
- **Projects**: 6 libraries + 4 test projects
- **Target Framework**: .NET 10
- **Configuration**: Debug/Release builds

### Package Configuration (dotnet/NuGet.config)
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
</configuration>
```

### .NET Installation
- **Script**: `dotnet-install.sh` (Official Microsoft installer)
- **Purpose**: Ensures .NET 10 SDK availability in CI/CD environments

## Version Management Strategy

### Semantic Versioning
- **Format**: MAJOR.MINOR.PATCH (e.g., 0.0.5)
- **Control**: `<Version>` tags in individual .csproj files
- **Current Versions**:
  - AnointedAutomation.Logging: 0.0.5
  - AnointedAutomation.Memory: 0.0.4
  - AnointedAutomation.APIMiddlewares: 0.0.13
  - AnointedAutomation.Repository.Mongo: 0.0.5
  - AnointedAutomation.Objects: 0.0.12
  - AnointedAutomation.Objects.API: 0.0.5

### Automated Version Detection
- **Script**: `check-version-changes.sh`
- **Function**: Asks NuGet.org whether the exact id and version already exists (200 skip, 404 publish, a failed check publishes anyway and `--skip-duplicate` backstops it)
- **Logic**: Only publishes packages with incremented version numbers
- **Benefits**: Prevents duplicate publishing and failed builds

## Swift Package (swift/)

- **Manifest**: `Package.swift` at the repo root (Swift Package Manager only reads the root); sources under
  `swift/AnointedSSO/`.
- **Workflow**: `.github/workflows/swift-anointed-sso.yml` (macOS: `swift test`, then an iOS `xcodebuild build`),
  triggered by `Package.swift` or `swift/AnointedSSO/**`.
- **Local**: `swift test` from the repo root (macOS; the pure request tests also run on Linux).
- **Publishing**: a semver git tag IS the release. `.github/workflows/swift-sso-release.yml` tags `master` with
  `swift/AnointedSSO/VERSION` when that file changes (once per version). Swift Package Index (`.spi.yml`)
  picks up new tags itself. Every tag on this repo is a Swift package version, so only that workflow tags.

## JavaScript Packages (js/)

- **Workflow**: `.github/workflows/js-anointed-sso.yml`, triggered only by changes under `js/anointed-sso/`.
  Jobs: `node` (npm test on Node 18, 20, 22, 24), `deno` (`deno test --allow-net --no-check test/deno/smoke.ts`),
  `types` (`tsc --noEmit --strict` on `index.d.ts`).
- **Local**: `cd js/anointed-sso && npm test`. The package has no dependencies, so there is no install step.
- **React / Next kits**: `.github/workflows/js-anointed-sso-react.yml` and `js-anointed-sso-next.yml` (Node 18-24 `npm test`,
  `tsc` type check); also triggered by changes under `js/anointed-sso/`. Local: `cd js/anointed-sso-react && npm test`
  (installs react on first run), `cd js/anointed-sso-next && npm test` (links `../anointed-sso`).
- **Vue / Nuxt / Angular / SvelteKit / React Native kits**: `js-anointed-sso-{vue,nuxt,angular,sveltekit,react-native}.yml`
  (same shape; Angular runs Node 20-24 and has no d.ts job because ng-packagr emits its types).
- **Python**: `python-anointed-sso.yml` (pytest), `pypi-publish.yml` (Trusted Publishing on master).
- **PHP**: `php-anointed-sso.yml` (PHPUnit core + Laravel, plus `composer validate --strict` on the root `composer.json`).
- **.NET Framework**: `build-and-test.yml` job `test-owin-windows` runs SSO.Owin tests on net48 only (the library uses .NET Framework-only OWIN, MVC 5 and System.Web packages).
  `nuget-publish.yml` job `test-framework-windows` runs the same net48 tests and gates `publish-release`; both publish test
  steps go through `.github/scripts/run-dotnet-tests.sh` (`portable` on Linux, `framework` on Windows, discovered by target framework).
- **Publishing**: `.github/workflows/npm-publish.yml` on push to `master` (paths `js/**`): for each non-private
  `js/*/package.json` whose version is not on npm, `npm test` then `npm publish --access public` over npm
  Trusted Publishing (OIDC, `id-token: write`, npm 11.5.1+). First publish of a new package is manual, then
  the workflow is registered as its trusted publisher (steps in `js/README.md`).
- **Version bump**: `version-increment.yml` has a `js-version-check` step (runs from the repo root) that bumps
  `package.json` the same way as the .csproj versions; one commit covers both.
- The .NET workflows set `defaults.run.working-directory: dotnet`; artifact paths are `dotnet/**/TestResults/*`
  and `dotnet/nupkgs/*.nupkg`.

## Build Commands

### Local Development
```bash
cd dotnet

# Build solution
~/.dotnet/dotnet build

# Run tests
~/.dotnet/dotnet test

# Build specific project
~/.dotnet/dotnet build AnointedAutomation.{LibraryName}/

# Test specific project
~/.dotnet/dotnet test AnointedAutomation.{LibraryName}.Tests/
```

### Package Creation
```bash
cd dotnet

# Create packages
~/.dotnet/dotnet pack --configuration Release

# Create specific package
~/.dotnet/dotnet pack AnointedAutomation.{LibraryName}/ --configuration Release
```

### Publishing (Manual)
```bash
# Publish to NuGet.org
~/.dotnet/dotnet nuget push "AnointedAutomation.{LibraryName}/bin/Release/*.nupkg" --api-key $NUGET_API_KEY --source https://api.nuget.org/v3/index.json

# Publish to GitHub Packages
~/.dotnet/dotnet nuget push "AnointedAutomation.{LibraryName}/bin/Release/*.nupkg" --api-key $GITHUB_TOKEN --source https://nuget.pkg.github.com/AnointedAutomation/index.json
```

## Quality Gates

### Pre-Publishing Requirements
1. **Build Success**: All projects must compile without errors
2. **Test Passing**: All unit tests must pass
3. **Version Increment**: Package version must be higher than published version
4. **Security Scan**: CodeQL analysis must not reveal critical vulnerabilities

### Automated Checks
- **Dependency Resolution**: Ensures all internal package dependencies are satisfied
- **Package Validation**: Verifies package metadata and structure
- **API Key Validation**: Confirms publishing credentials before deployment

## Environment Requirements

### Development Environment
- **.NET 10 SDK** (required)
- **Git** (for version control)
- **Text Editor/IDE** (Visual Studio, VS Code, etc.)

### CI/CD Environment
- **OS**: Ubuntu-latest (GitHub Actions)
- **Runtime**: .NET 10
- **Package Manager**: NuGet CLI
- **Secrets**: NUGET_API_KEY, GITHUB_TOKEN

## Deployment Strategy

### Stable Releases
- **Branch**: master
- **Trigger**: Direct push or merged PR
- **Destination**: NuGet.org + GitHub Packages
- **Versioning**: Semantic versioning (stable)

### Development Releases
- **Branch**: develop (not currently configured for auto-publish)
- **Manual**: Via workflow dispatch
- **Versioning**: Pre-release suffixes (if implemented)

## Troubleshooting and Documentation

### dotnet/PUBLISHING.md
Comprehensive guide covering:
- Step-by-step publishing instructions
- Common error scenarios and solutions
- Version management best practices
- API key configuration
- Package validation procedures

### Monitoring and Logs
- **GitHub Actions**: Full build/test/deploy logs
- **NuGet.org**: Package download statistics
- **GitHub Packages**: Internal package metrics
- **Security**: CodeQL scan results and alerts
---

**[← Back to Project Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)**
