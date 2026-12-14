# AnointedAutomation.Analyzers documentation

Jesus is King ✝️

One page per diagnostic id. Each page states what the rule reports, why, how to fix it, how to configure it, and when
it stays quiet (generated code, test projects).

| ID | Page | Rule | Default |
|----|------|------|---------|
| AA0001 | [AA0001.md](AA0001.md) | Use an explicit type instead of `var` | Warning, code fix |
| AA0002 | [AA0002.md](AA0002.md) | Compare strings with `string.Equals` and a `StringComparison` | Warning, code fix |
| AA0003 | [AA0003.md](AA0003.md) | Use `==` or `!=` instead of an `is` constant comparison | Warning, code fix |
| AA0004 | [AA0004.md](AA0004.md) | Do not hide a missing value with a fallback default | Warning, no fix |
| AA0005 | [AA0005.md](AA0005.md) | Log the exception at Warning or higher, or rethrow it | Warning, no fix |
| AA0006 | [AA0006.md](AA0006.md) | No empty catch | Error, no fix |
| AA0007 | [AA0007.md](AA0007.md) | Use the Anointed hybrid member casing | Warning, code fix |

AA9000 is not a rule: it is the error the analyzer infrastructure reports when an analyzer option cannot be read.

The adoption record for this repository (counts and the plan to zero) is [ADOPTION.md](ADOPTION.md).

## Writing a rule page

Each page states what the rule reports, why, how to fix it, how to configure it, and when it stays quiet (generated
code and test projects). Keep the page name identical to the id.
