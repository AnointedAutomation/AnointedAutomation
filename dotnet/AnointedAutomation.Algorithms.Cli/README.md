# AnointedAutomation.Algorithms.Cli

Jesus is King ✝️

The `anointed-algo` dotnet tool: a command-line calculator that runs any [AnointedAutomation.Algorithms](https://www.nuget.org/packages/AnointedAutomation.Algorithms) algorithm and prints an exact, machine-readable result. People, scripts and automated tools compute with the library instead of by hand.

```bash
dotnet tool install -g AnointedAutomation.Algorithms.Cli
anointed-algo wrap-add 11 3 12
```

```json
{"algorithm":"wrap-add","inputs":[11,3,12],"result":2}
```

## Commands

| Command | What it prints |
|---|---|
| `anointed-algo list` | One line per algorithm: `name<TAB>pattern`, in catalog order. |
| `anointed-algo describe <name>` | JSON `{"name","pattern","inputs","output","example","parameters":[{"name","type"}]}`. |
| `anointed-algo <name> <args...>` | JSON `{"algorithm":name,"inputs":[values],"result":value}`, one line, camelCase. |
| `anointed-algo help`, `--help`, `-h` | The usage text, on stdout, exit 0. |

The clock example: three hours after 11 on a 12 hour clock.

```bash
$ anointed-algo describe wrap-add
{"name":"wrap-add","pattern":"Anything that wraps around: clocks, compass headings, weekdays, months, ring buffers, rotating schedules.","inputs":"value (long), step (long, may be negative), size (long > 0)","output":"long in [0, size)","example":"wrap-add 11 3 12 => 2","parameters":[{"name":"value","type":"long"},{"name":"step","type":"long"},{"name":"size","type":"long"}]}

$ anointed-algo wrap-add 11 3 12
{"algorithm":"wrap-add","inputs":[11,3,12],"result":2}

$ anointed-algo wrap-add 1 -3 12
{"algorithm":"wrap-add","inputs":[1,-3,12],"result":10}
```

Arguments are read with the invariant culture, so a dot is always the decimal point, whatever the machine's locale is.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | The command did its work, or asked for help. |
| 1 | The algorithm threw an error: `error: <message>` on stderr. |
| 2 | A usage error, an unknown algorithm, or an argument that does not fit its type. |

Every error goes to stderr as one line and nothing goes to stdout, so a script can tell a result from a complaint:

```text
unknown algorithm 'wrap-addd'; run 'anointed-algo list'
wrap-add expects 3 args: value (long), step (long, may be negative), size (long > 0)
argument 'step' must be long: got 'three'
```

MIT licensed. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.Algorithms.Cli
