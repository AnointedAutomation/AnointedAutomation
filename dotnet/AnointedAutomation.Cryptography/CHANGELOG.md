# Changelog

## 1.0.0
Use FrankedContent.CopyContent() and CopyCommitment() instead of reading the former properties. JSON names and ordering are unchanged. DeviceLink.UriPrefix is now read-only and must be read at runtime.


Breaking change. AnointedAutomation.Cryptography 1.0.0 is a source-only project dependency. MessageFranking.VerifyReport now takes FrankingMetadata with SenderUserId, SenderDeviceId and ServerTimeMs. Pass messageId separately and recompile callers. The Voice relay and test callers have migrated. See the [migration example](README.md#report-verification-migration).
