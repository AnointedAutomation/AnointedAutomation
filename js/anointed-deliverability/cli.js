#!/usr/bin/env node
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// The npx command: this release carries the command shape only, so it prints the usage and exits. The checks are
// available from the library; the JSON report and --fail-under land with #844.

const USAGE = `anointed-deliverability checks a sending domain before anything is sent.

Usage: anointed-deliverability <domain> [--options]

Checks SPF, DKIM, DMARC, List-Unsubscribe and RFC 8058 one-click headers,
Gmail and Yahoo bulk-sender readiness, and a 10DLC campaign registration.

Options:
  -h, --help   Show this help.

Exit codes:
  0  the audit passed (no error findings)
  1  at least one error finding
  2  the arguments were invalid

The checks are tracked by epic #835 in the AnointedAutomation repository.
`;

const args = process.argv.slice(2);

if (args.length === 1 && (args[0] === "--help" || args[0] === "-h")) {
  process.stdout.write(USAGE);
  process.exitCode = 0;
} else {
  process.stderr.write("The command-line report lands with #844; the checks are available from the library.\n\n");
  process.stderr.write(USAGE);
  process.exitCode = 2;
}
