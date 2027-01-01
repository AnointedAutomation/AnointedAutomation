# AnointedAutomation.Foundations.Cli

`anointed-ground` is a .NET tool that grounds one assumption against the
[AnointedAutomation.Foundations](https://www.nuget.org/packages/AnointedAutomation.Foundations) theory
catalog and prints JSON, so scripts and pre-commit hooks can ask "is this assumption grounded?" and get a
verdict plus its derivation.

## Install

```sh
dotnet tool install --global AnointedAutomation.Foundations.Cli
```

## Use

A JSON assumption:

```json
{
  "id": "two-body-gravity",
  "statement": "The planets orbit the Sun in ellipses",
  "theoryIds": ["keplers-laws-newtonian-gravity"],
  "domain": "physics"
}
```

```sh
anointed-ground ground assumption.json
```

Or build the assumption on the command line:

```sh
anointed-ground ground \
  --id two-body-gravity \
  --statement "The planets orbit the Sun in ellipses" \
  --theory keplers-laws-newtonian-gravity \
  --domain physics
```

The output is:

```json
{
  "assumption": {
    "id": "two-body-gravity",
    "statement": "The planets orbit the Sun in ellipses",
    "theoryIds": ["keplers-laws-newtonian-gravity"],
    "domain": "physics"
  },
  "verdict": "Grounded",
  "derivation": [
    "Theory 'keplers-laws-newtonian-gravity' grounds the assumption 'two-body-gravity'."
  ]
}
```

The verdict is `Grounded`, `Contradicted` (the domain is outside every linked theory) or `Ungrounded`
(a linked theory id is not in the catalog, or no theory is linked). Exit code 0 means the query ran;
exit code 2 means usage or input error. Read the JSON `verdict`, not the exit code, to decide.

Use `-` or `--assumption -` to read the assumption from stdin.
