# AnointedAutomation.DocFill.Cli

Jesus is King ✝️

`anointed-docfill` finds the missing and blank XML doc tags of a solution or project. It uses the same inspection as the
AA0008, AA0009 and AA0010 rules of `AnointedAutomation.Analyzers`, and needs neither that package nor this tool in the
scanned repository. `fill` writes the missing tags with text from Claude.

## Install

```bash
dotnet tool install --global AnointedAutomation.DocFill.Cli
```

## Use

Restore the target first (`dotnet restore`), then:

```bash
anointed-docfill scan path/to/Your.sln
```

Each line is `path:line  DocId  needs: summary,param:x,returns`, followed by `Total: N`. Generated files and files under
`obj/` and `bin/` are skipped. A project that does not load fails the whole scan, so a short list is never a partial one.

| Exit code of `scan` | Meaning |
|---|---|
| 0 | Nothing is missing. |
| 1 | Members need documentation. |
| 2 | Bad arguments or path, a project did not load, a timeout or a cancelled run. |

`scan` needs no environment variable, calls no service and writes no file.

## Fill

`fill` asks the model only for the tags the scan reports, and leaves every other part of a comment as it is. It spends
money, and needs the `ANTHROPIC_API_KEY` environment variable.

**FreeBuff and cloud runners never run `fill`.** They may run `scan`.

```bash
anointed-docfill fill path/to/Your.sln --config docfill.json --dry-run      # write a preview, change no source
anointed-docfill fill path/to/Your.sln --config docfill.json --interactive  # y writes a member, n skips it, q stops
anointed-docfill fill path/to/Your.sln --config docfill.json --apply        # write everything, then scan again
```

Exactly one mode is required. Answers are cached by DocId and content hash, so `--apply` after `--dry-run` calls the
model only for members whose code changed or that failed. An interactive question with no answer in 30 minutes stops the
run.

### Configuration

Every key is required; there are no defaults. [docfill.example.json](docfill.example.json) is a starting point. Relative
paths are resolved against the current directory. Do not commit the cache or the preview.

| Key | Meaning |
|---|---|
| `model` | Claude model id. |
| `maxTokens` | Most tokens of one answer. |
| `timeoutSeconds` | Time limit of one attempt. |
| `maxAttempts` | Attempts of one call. |
| `retryBaseDelayMilliseconds` | First delay between attempts. |
| `maxCallsPerRun` | Cost guard: when more calls are planned, nothing is called and the run exits 3. |
| `maxInputCharsPerCall` | Longest prompt; the members of a longer file are split over several calls. One member longer than this is skipped and logged. |
| `cachePath` | Where answers are kept. |
| `previewPath` | Where `--dry-run` writes the preview. |

| Exit code of `fill` | Meaning |
|---|---|
| 0 | Done. After `--apply`, the files worked on have no finding left. |
| 1 | `--apply` finished and findings remain. |
| 2 | Bad arguments or configuration, no API key, a project did not load, or a cancelled run. |
| 3 | More calls are planned than `maxCallsPerRun`. Nothing was called. |
| 4 | Some files failed (no usable answer, or they could not be written). The others are done. |
