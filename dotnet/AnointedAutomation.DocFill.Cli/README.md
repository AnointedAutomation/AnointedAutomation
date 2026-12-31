# AnointedAutomation.DocFill.Cli

Jesus is King ✝️

`anointed-docfill` finds the missing and blank XML doc tags of a solution or project. It uses the same inspection as the
AA0008, AA0009 and AA0010 rules of `AnointedAutomation.Analyzers`, and needs neither that package nor this tool in the
scanned repository.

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

| Exit code | Meaning |
|---|---|
| 0 | Nothing is missing. |
| 1 | Members need documentation. |
| 2 | Bad arguments or path, a project did not load, a timeout or a cancelled run. |

`scan` needs no environment variable, calls no service and writes no file.
