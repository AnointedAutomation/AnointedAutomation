# AnointedAutomation.Compliance.Mcp

Jesus is King ✝️

Local MCP stdio adapter for `AnointedAutomation.Compliance`. It exposes the shared `AuditRunner` as narrow tools for a local model/client:

- `compliance_list_frameworks` - list supported profiles/frameworks
- `compliance_run` - run a local audit under an approved root and return a bounded summary + server-minted `runRef`
- `compliance_findings` - page findings by explicit `runRef`
- `compliance_export` - write an existing report artifact by explicit `runRef` to an approved output path

## Safety model

- Allowed workspace roots are configured at process launch (`--root`); tool calls cannot widen access.
- Paths are normalized and must resolve under an approved root; absolute/ambiguous paths, traversal, and reparse-point/symlink escapes are rejected before file access.
- Audits are static/local only (no network, no repo code execution, no repo-controlled executable config). Read-only scan.
- Runs are bounded (files/time/concurrency/result pages) and stored in-memory with expiry.
- `runRef` is server-minted and required for findings/export; stale/missing/wrong-run references are denied.
- No source/evidence upload; findings return relative paths/lines and remediation only. Export writes only existing report artifacts on explicit request.

## Run

```bash
dotnet run --project dotnet/AnointedAutomation.Compliance.Mcp -- --root /path/to/workspace
```

Protocol: newline-delimited JSON-RPC over stdio.

- Modern MCP (`2026-07-28`): `server/discover`, then `tools/list` / `tools/call` with `params._meta.protocolVersion` and `params._meta.clientCapabilities`.
- Legacy MCP (`2025-11-25`): `initialize`, `notifications/initialized`, then `tools/list` / `tools/call`.

## Example (modern tools/call)

```json
{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"compliance_run","arguments":{"profile":"soc2","path":"/path/to/workspace","includeArtifacts":true},"_meta":{"protocolVersion":"2026-07-28","clientCapabilities":{}}}}
```

Use the returned `runRef` with `compliance_findings` / `compliance_export`. Never pass filesystem roots from an untrusted caller.
