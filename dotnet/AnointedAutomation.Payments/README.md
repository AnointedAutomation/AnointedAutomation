# AnointedAutomation.Payments

Jesus is King ✝️

Encrypted per-provider credential storage. Each provider credential set belongs to one owner and one mode
(`PaymentMode.Test` or `PaymentMode.Live`). Public settings stay readable; secret settings are sealed at rest.
Pure library code: no I/O, no clock reads, no environment reads and no database code.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Payments.svg)](https://www.nuget.org/packages/AnointedAutomation.Payments) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Payments.svg)](https://www.nuget.org/packages/AnointedAutomation.Payments)

## Installation

```bash
dotnet add package AnointedAutomation.Payments
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Cryptography, AnointedAutomation.Enums, AnointedAutomation.Logging

## Provider credentials

`ProviderCredentialSet` stores one provider's credentials for one owner and one mode. Public settings (publishable key,
merchant account id, API base URL) stay readable. Secret settings are sealed with `AesGcm256` (AES-256-GCM) and are
bound to the row identity through associated data `"{Id}|{Provider}|{OwnerId}|{Mode}|{KeyVersion}"`, so a sealed blob
copied to another row fails to open.

The master key bytes are supplied by the caller (loaded from its own secret store or env var); the library reads no
environment. Keys are versioned for rotation.

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Credentials;

byte[] keyV1 = LoadMasterKeyBytesFromYourSecretStore();
ProviderCredentialSealer sealer = new ProviderCredentialSealer(
    new Dictionary<int, byte[]> { { 1, keyV1 } },
    currentKeyVersion: 1);

ProviderCredentialSet set = sealer.Seal(
    id: "cred-merchant-42-stripe-live",
    provider: PaymentProvider.Stripe,
    ownerId: "merchant-42",
    mode: PaymentMode.Live,
    secrets: new Dictionary<string, string> { ["apiKey"] = stripeSecretKey },
    publicSettings: new Dictionary<string, string> { ["merchantId"] = "acct_42" },
    nowUtc: DateTime.UtcNow);
```

Resolution is exact on `(Provider, OwnerId, Mode)`. Missing or inactive credentials throw
`ProviderCredentialsMissingException`; there is no fallback to another mode, owner or row.

```csharp
ProviderCredentialResolver resolver = new ProviderCredentialResolver(store, sealer);
ResolvedProviderCredentials resolved = await resolver.ResolveAsync(
    PaymentProvider.Stripe,
    ownerId: "merchant-42",
    mode: PaymentMode.Live,
    cancellationToken).ConfigureAwait(false);

string apiKey = resolved.Secrets.Get("apiKey");
```

`ProviderSecrets.ToString()` returns `ProviderSecrets(redacted)` and the type exposes no enumeration of values, so
secrets cannot reach a log by accident.

### Rotation

Keep old key versions available for opening existing rows, then reseal to the current version:

```csharp
ProviderCredentialSealer rotationSealer = new ProviderCredentialSealer(
    new Dictionary<int, byte[]>
    {
        { 1, keyV1 },
        { 2, keyV2 }
    },
    currentKeyVersion: 2);

ProviderCredentialSet rotated = rotationSealer.Reseal(set, DateTime.UtcNow);
// rotated.KeyVersion == 2, rotated.RotatedAtUtc set; secrets unchanged.
```

## API overview

Namespace: `AnointedAutomation.Payments.Credentials`.

| Type | Kind | Purpose |
|---|---|---|
| `ProviderCredentialSet` | sealed class | Immutable sealed credential record for one provider/owner/mode. |
| `ProviderCredentialKey` | sealed class | Validated provider, owner and mode identity for a credential set. |
| `SealedCredentialPayload` | sealed class | Validated key version, 12-byte nonce and sealed secret payload. |
| `ProviderSecrets` | sealed class | Redacted secret accessor (`Get`/`Has`); no enumeration, no value in `ToString()`. |
| `ProviderCredentialSealer` | sealed class | Seal, open and reseal secrets with versioned 32-byte master keys. |
| `ProviderCredentialResolver` | sealed class | Exact active resolution; no fallback. |
| `IProviderCredentialStore` | interface | Persistence contract; requires unique active index on `(Provider, OwnerId, Mode)`. |
| `ResolvedProviderCredentials` | sealed class | Resolved set plus opened secrets. |
| `CredentialOpenException` | sealed class | Open failed; message carries id/provider/owner/key version only. |
| `ProviderCredentialsMissingException` | sealed class | No active exact match. |

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
