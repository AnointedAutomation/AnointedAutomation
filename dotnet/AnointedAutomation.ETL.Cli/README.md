# AnointedAutomation.ETL.Cli

Jesus is King ✝️

Local data migration runner (`anointed-etl`): discover, validate, preview, dry-run, apply, status, cancel, resume,
reconcile, verify, export, and a secure loopback host for graphical clients. Source data and jobs stay on the local
machine; the plan carries no secrets and no record values are written to logs.

## Setup

Install the dotnet tool:

```bash
dotnet tool install --global AnointedAutomation.ETL.Cli
```

Or build it from the repository:

```bash
cd dotnet
dotnet build AnointedAutomation.ETL.Cli/AnointedAutomation.ETL.Cli.csproj --configuration Release
dotnet run --project AnointedAutomation.ETL.Cli -- --help
```

Jobs are stored in `~/.anointed-etl/jobs` by default. Pass `--store <dir>` to use another directory. Job files are
created with owner-only permissions on Linux and macOS (mode 0600) and encrypted on Windows (EFS).

## Plan file example

A plan is a JSON document shared by the CLI and the graphical client:

```json
{
  "sourcePath": "/data/exports/users.jsonl",
  "sourceFormat": "jsonl",
  "targetPath": "/data/approved/users.jsonl",
  "targetFormat": "jsonl",
  "mode": "insert",
  "targetKey": "id",
  "batchSize": 100,
  "previewCount": 5,
  "rejectedRowsPath": "/data/approved/users.rejected.jsonl"
}
```

- `sourceFormat` is `jsonl` (one object per line) or `json` (an array of objects).
- `mode` is `insert` (existing keys are skipped) or `upsert` (existing keys are replaced).
- Existing target lines without the target key, or with duplicate keys, are preserved.
- `rejectedRowsPath` is optional and opt-in. Rows without a usable target key are written there as JSONL and counted
  as failed; delete the file to erase them.

## Commands

```bash
anointed-etl discover --plan plan.json
anointed-etl validate --plan plan.json
anointed-etl preview --plan plan.json
anointed-etl dry-run --plan plan.json
anointed-etl apply --plan plan.json --approve <digest> [--run-id <id>] [--store <dir>]
anointed-etl status --run-id <id> [--store <dir>]
anointed-etl cancel --run-id <id> [--store <dir>]
anointed-etl resume --run-id <id> --plan plan.json --approve <digest> [--store <dir>]
anointed-etl reconcile --run-id <id> --plan plan.json [--store <dir>]
anointed-etl verify --plan plan.json
anointed-etl export --run-id <id> [--output <path>] [--store <dir>]
anointed-etl serve --urls http://127.0.0.1:5099 \
  --allowed-origins http://localhost:5173 \
  --allowed-hosts localhost,127.0.0.1 \
  --allowed-paths /data/approved \
  --session-expiry-minutes 30 \
  --session-secret-file /run/user/1000/anointed-etl.secret
```

- `apply` and `resume` require the exact plan digest from `validate` (`--approve <digest>`).
- `apply` refuses an existing non-pending run id; `resume` is the only checkpoint path.
- `verify` compares source and target records by target key and value and prints `verified` or `verification failed`.
- `export` writes the job JSON to `<output>` and a human-readable summary to `<output>.summary.txt`, and prints the
  summary.
- `cancel` asks the running process (in this process or another one) to stop at the next batch checkpoint and prints
  the job's real status.
- `reconcile` clears unknown-outcome counts only after `verify` succeeds against the plan.
- `serve` requires both allowed hosts and allowed paths (loopback only), allowed origins, a session secret and an
  expiry. The session secret is read from the first line of stdin, or from an owner-only file with
  `--session-secret-file`. It is never accepted on the command line and never printed. `serve` stops on Ctrl+C and
  SIGTERM and marks running jobs terminal.

## Host API (loopback only)

Start the host as shown above. Every request needs:

- A loopback remote address and a `Host` header in `--allowed-hosts` (for example `127.0.0.1:5099`).
- An `Origin` header in `--allowed-origins` when the client sends one.
- The `X-Migration-Session: <secret>` header before the session expiry.

Responses are JSON. Errors are `400` (bad request or invalid path), `401` (invalid or expired session), `403`
(invalid origin or host, or non-loopback caller) and `404` (unknown run id).

### `POST /migration/plan/validate`

Request body: the plan object. Response `200`:

```json
{ "digest": "<plan digest>" }
```

### `POST /migration/jobs`

Request body: the plan object. Validates the plan and paths, then stores a `Pending` job. Response `200`:

```json
{ "runId": "<run id>", "digest": "<plan digest>" }
```

### `POST /migration/jobs/{runId}/apply`

Requires an existing `Pending` job for `{runId}` whose stored plan digest equals the submitted plan digest; an unknown
run id is `404`, and another plan or an altered digest is `400`. The migration runs as a background job and the call
returns `202` with the job record:

```json
{
  "approvedDigest": "<digest from /migration/plan/validate or /migration/jobs>",
  "approvedTarget": "/data/approved/users.jsonl",
  "approvedMode": "insert",
  "plan": { "sourcePath": "...", "targetPath": "...", "targetKey": "id", "mode": "insert", "batchSize": 100 }
}
```

The host runs at most `MaxConcurrentJobs` jobs at once (default 2); extra jobs wait in a bounded queue.

### `GET /migration/jobs/{runId}/status`

Response `200` with the job record, including `status` (`Pending`, `Running`, `Completed`, `Failed`, `Cancelled`),
`counts` (`sourceRows`, `written`, `skipped`, `failed`, `unknown`) and `lastProcessedIndex`.

### `POST /migration/jobs/{runId}/cancel`

Requests cancellation and returns `200` with the job's real status:

```json
{ "status": "Cancelled", "runId": "<run id>" }
```

## UI integration (manual)

1. Start the host on a loopback address with `anointed-etl serve`, an owner-only secret file and a short expiry.
2. In the UI, hold the secret in memory only. Send it as `X-Migration-Session` on every request; never write it to
   logs or local storage. Set the browser origin in `--allowed-origins` (for example `http://localhost:5173`).
3. Let the user pick source and target files under `--allowed-paths`. Build the plan object, call
   `POST /migration/plan/validate`, and show the returned digest to the user.
4. Call `POST /migration/jobs` to create the pending job and show the returned `runId` and `digest`.
5. Only after the user explicitly approves the digest, target and mode, call `POST /migration/jobs/{runId}/apply` with
   `approvedDigest`, `approvedTarget`, `approvedMode` and the approved plan. An altered plan is rejected.
6. Poll `GET /migration/jobs/{runId}/status` until the status is `Completed`, `Failed` or `Cancelled`, and show counts
   and error text (never record values). Use `POST /migration/jobs/{runId}/cancel` to stop a run; the response carries
   the real status.
7. On restart, any job left `Running` is recovered as `Failed` and can be resumed with `anointed-etl resume --approve`
   after the user approves the digest again.
