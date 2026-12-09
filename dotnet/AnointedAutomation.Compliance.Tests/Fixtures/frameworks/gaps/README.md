# Gap service fixture

A service with deliberate readiness gaps, used by the compliance auditor tests.

`package.json` deliberately pins `lodash` 4.17.20, below every fixed version in
`dotnet/AnointedAutomation.Compliance/Resources/dependency-advisories.json`, so the dependency-vulnerability
control has a known finding to report. Nothing installs it: the file is a static audit input. Do not bump it.
