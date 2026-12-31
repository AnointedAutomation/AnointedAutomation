# AnointedAutomation.Freestanding.Cli

Jesus is King ✝️

Command-line tool for `AnointedAutomation.Freestanding`. It compiles the validated C# subset and links a freestanding image.

## Usage

```bash
anointed-freestanding build @response.rsp
```

The response file contains `source=`, `reference=`, `object=path|AllowedSymbol`, `image-base=`, `entry=`, `output-dir=`, `output-name=`, and `define=` lines.

## Exit codes

- `0`: build succeeded
- `1`: validation or link error
- `2`: usage or internal error
