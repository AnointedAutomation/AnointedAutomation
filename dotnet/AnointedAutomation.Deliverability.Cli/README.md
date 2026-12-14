# AnointedAutomation.Deliverability.Cli
Jesus is King ✝️


`anointed-deliverability`, a dotnet tool for email deliverability preflight: SPF, DKIM and DMARC, `List-Unsubscribe`
and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, reverse DNS, and a 10DLC campaign registration
check.

MIT licensed. Installs with:

```bash
dotnet tool install --global AnointedAutomation.Deliverability.Cli
anointed-deliverability --help
```

This package is the .NET tool. The npm bin (`npx anointed-deliverability`, from `js/anointed-deliverability`) runs the
same three commands, flags, output and exit codes against the same goldens, so either one fits a CI job.

Every finding prints a one-sentence fix, and every code has a longer plain-language entry with an example record in the
[Deliverability fix guide](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/docs/deliverability/fix-guide.md).
A runnable example is in
[examples/deliverability](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/deliverability).

## Usage

```text
anointed-deliverability check <domain> [options]
anointed-deliverability headers <file|-> [--transactional]
anointed-deliverability sms <registration.json>
```

`check` needs exactly one of `--marketing` and `--transactional`, so the tool never picks a sender profile for you, and
at least one `--selector` or `--discover-selectors`. A compliant domain prints its score and the findings it still has to report. A requirement the run gave no input for is
`readiness.not-assessed`, not a pass, so it shows up as info:

```console
$ anointed-deliverability check example.org --selector s1 --sender-ip 192.0.2.10 --marketing --bulk --spam-rate 0.05
Sender profile: bulk=true, marketing
Score: 100/100

INFO readiness.not-assessed: The Gmail requirement message-format was not assessed, so it is not counted as a pass.
 Fix: Supply the input the requirement needs, so it is checked instead of skipped.
 See: https://support.google.com/a/answer/81126

INFO readiness.not-assessed: The Gmail requirement tls was not assessed, so it is not counted as a pass.
 Fix: Supply the input the requirement needs, so it is checked instead of skipped.
 See: https://support.google.com/a/answer/81126
```

A missing DKIM record is an error finding, with one sentence that says how to fix it:

```console
$ anointed-deliverability check example.org --selector s1 --marketing
Sender profile: bulk=false, marketing
Score: 20/100

ERROR dkim.none-found: No DKIM key was found for example.org under the selectors that were checked, so receivers cannot verify a signature.
 Fix: Publish the DKIM public key for the selector you sign with, or sign mail with DKIM.
 See: https://www.rfc-editor.org/rfc/rfc6376#section-3.6.1

ERROR dkim.selector-missing: The selector s1 has no key record at s1._domainkey.example.org, so a signature made with it cannot be verified.
 Fix: Publish the DKIM public key at the selector name, or pass the selector your mail is signed with.
 See: https://www.rfc-editor.org/rfc/rfc6376#section-3.6.1
```

`--json` prints the machine readable report, two-space indented with `\n` line endings:

```console
$ anointed-deliverability check example.org --selector s1 --marketing --json
{
  "command": "check",
  "target": "example.org",
  "score": 20,
  "passed": false,
  "errorCount": 4,
  "warningCount": 0,
  "infoCount": 6,
  "findings": [
    {
      "code": "dkim.none-found",
      "severity": "error",
      "message": "No DKIM key was found for example.org under the selectors that were checked, so receivers cannot verify a signature.",
      "evidence": "s1",
      "docUrl": "https://www.rfc-editor.org/rfc/rfc6376#section-3.6.1"
    }
  ]
}
```

Each finding carries `code`, `severity` (`error`, `warning` or `info`), `message`, `evidence` and `docUrl`.

| Command | What it checks |
|---|---|
| `check <domain>` | SPF (RFC 7208), DKIM (RFC 6376, RFC 8301), DMARC (RFC 7489), the reverse DNS of the sending addresses and the Gmail and Yahoo bulk-sender readiness requirements. |
| `headers <file\|->` | `List-Unsubscribe` (RFC 2369), the exact `List-Unsubscribe-Post` token and the `DKIM-Signature` `h=` coverage (RFC 8058). `-` reads standard input. |
| `sms <registration.json>` | A 10DLC campaign registration: description, use case, samples, opt-in, opt-out and policy links. |

| Option | Meaning |
|---|---|
| `--selector <s>` | DKIM selector to read at `<s>._domainkey.<domain>` (repeatable). |
| `--discover-selectors` | Also try a fixed list of common selectors. |
| `--sender-ip <ip>` | Check the forward and reverse DNS of a sending IP (repeatable). |
| `--marketing`, `--transactional` | The sender profile. Exactly one for `check`; `headers` defaults to the marketing rules. |
| `--bulk` | The sender sends bulk mail. Absent means not bulk; there is no hidden default, and the first output line states it. |
| `--spam-rate <n>` | Complaint rate in percent, 0 to 100. A bulk sender that gives none is told the requirement was not assessed. |
| `--nameserver <ip>` | DNS server to query (repeatable). Default the system servers. |
| `--timeout <ms>` | Timeout for each DNS query in milliseconds. Default the recommended 5000. |
| `--json` | Print the machine readable report. |
| `--fail-under <n>` | Exit 1 when the score is below `n` (0 to 100). |
| `-h`, `--help` | Show the help. |
| `--version` | Show the tool version, read from the assembly, never invented. |

## Exit codes

| Code | Meaning |
|---|---|
| `0` | The check passed: no error finding, and the score met `--fail-under`. |
| `1` | Any error finding, or a score below `--fail-under`. |
| `2` | A usage error: an unknown flag, a missing value, a bad number or a missing file. The message and the usage go to standard error. |

The score is fixed: 100 points, less 20 per error and 5 per warning, never below zero. An info finding changes nothing.

## DNS

`check` asks the configured name servers through `UdpTcpDnsResolver`, the library's minimal RFC 1035 client: UDP first,
TCP when the answer was truncated, a bounded retry over the servers, and no baked-in public resolver. The tests drive the
same code over a fake resolver, so the suite needs no network. `headers` and `sms` read no DNS at all.

## Logging

Every handled error is logged at Warning through `AnointedAutomation.Logging` before it is printed, and the printed line
is the same sentence, so a failure always has a persisted cause as well as one the user sees.
