# Changelog: AnointedAutomation.Compliance

## 1.0.3

The credential-literal, plaintext-http (transit) and data-inventory collectors now skip test project sources (`IsTestSource`), so consumers stop failing SOC 2 / ISO 27001 controls on test fixtures.

- `SharedCredentialCollector` ignores credential-shaped literals under test directories and `*.Tests` projects.
- `SharedEncryptionInTransitCollector` ignores plaintext http URLs and TLS evidence in test projects; a checkout whose only network call is in a test is not applicable.
- `SharedDataInventoryCollector` no longer flags personal data mentioned only in a test project's own file.

Adds `SharedEvidenceCollectorTests`, including `EncryptionInTransitCollector_IgnoresTlsEvidenceInTestsProject`.
