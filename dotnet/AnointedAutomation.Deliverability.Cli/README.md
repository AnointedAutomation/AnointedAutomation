# AnointedAutomation.Deliverability.Cli
Jesus is King ✝️


`anointed-deliverability`, a dotnet tool for email deliverability preflight: SPF, DKIM and DMARC, `List-Unsubscribe`
and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a 10DLC campaign registration check.

MIT licensed. Installs with:

```bash
dotnet tool install --global AnointedAutomation.Deliverability.Cli
anointed-deliverability --help
```

## Command

```bash
anointed-deliverability <domain> --selector <name> [options]
```

```bash
anointed-deliverability example.com --selector selector1
anointed-deliverability example.com --selector selector1 --selector selector2 --json
anointed-deliverability example.com --selector selector1 \
  --headers headers.json --campaign campaign.json \
  --spam-rate 0.05 --tls --reverse-dns --fail-under 90
```

| Option | Meaning |
|---|---|
| `--selector <name>` | A DKIM selector to read. Repeat for each selector. Required. |
| `--headers <file>` | A JSON object of message headers (`List-Unsubscribe`, `List-Unsubscribe-Post`, `DKIM-Signature`). |
| `--campaign <file>` | A JSON campaign profile (`description`, `sampleMessages`, `optInDescription`, `privacyPolicyUrl`). |
| `--spam-rate <pct>` | The measured spam rate percentage; with it the profile checks run. |
| `--tls` | The sending host offers TLS. |
| `--reverse-dns` | Forward and reverse DNS agree for the sending address. |
| `--json` | Write the report as JSON, the same shape the npm package writes. |
| `--fail-under <n>` | Exit 1 when the readiness score is below `n` (0 to 100). |
| `--help`, `-h` | Show the usage. |

Exit codes: `0` the audit passed (no error findings, and the score meets `--fail-under`), `1` at least one error
finding or the score is below `--fail-under`, `2` the arguments were invalid.

`headers.json`:

```json
{
  "List-Unsubscribe": "<https://example.com/unsubscribe?id=1>",
  "List-Unsubscribe-Post": "List-Unsubscribe=One-Click",
  "DKIM-Signature": "v=1; a=rsa-sha256; d=example.com; s=selector1; h=from:to:list-unsubscribe:list-unsubscribe-post;"
}
```

`campaign.json`:

```json
{
  "brand": "Grace Chapel",
  "useCase": "Marketing",
  "description": "Weekly prayer reminders and event notices for our congregation.",
  "sampleMessages": [
    "Grace Chapel: service at 10am. Reply HELP for help, STOP to opt out.",
    "Grace Chapel: event tonight at 6pm. Reply HELP for help, STOP to opt out."
  ],
  "optInDescription": "Members text JOIN to 55555 and agree to receive weekly reminders.",
  "privacyPolicyUrl": "https://example.com/privacy",
  "frequency": "Up to 4 messages per month.",
  "dataSharingStatement": "We do not share mobile information with third parties."
}
```

`brand`, `useCase`, `description`, `sampleMessages` and `optInDescription` are required; the last three fields are
optional and a missing one is a finding. The thresholds and word lists come from the rules table the library embeds.

The tool reads DNS through `SystemDnsResolver`, which asks the operating system's nameservers. It sends no mail and
calls no third-party API.
