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
| AA0008 | [AA0008.md](AA0008.md) | XML doc comment is missing | Warning, code fix |
| AA0009 | [AA0009.md](AA0009.md) | XML doc comment element is blank | Warning, no fix |
| AA0010 | [AA0010.md](AA0010.md) | XML doc comment is incomplete | Warning, code fix |
| AA0011 | [AA0011.md](AA0011.md) | Order sections, accessibility groups and events | Info, code fix |
| AA0012 | [AA0012.md](AA0012.md) | Alphabetize fields within each group | Info, code fix |
| AA0013 | [AA0013.md](AA0013.md) | Alphabetize properties within each accessibility group | Info, code fix |
| AA0014 | [AA0014.md](AA0014.md) | Alphabetize methods within each accessibility group | Info, code fix |
| AA0015 | [AA0015.md](AA0015.md) | Place instance value fields before reference fields | Info, code fix |
| AA0016 | [AA0016.md](AA0016.md) | Order constructors by increasing parameter count | Info, code fix |
| AA0017 | [AA0017.md](AA0017.md) | Keep overloads together within each accessibility group | Info, code fix |
| AA0018 | [AA0018.md](AA0018.md) | Alphabetize nested types | Info, code fix |
| AA0019 | [AA0019.md](AA0019.md) | Too many parameters without a smaller overload | Error, no fix |

AA9000 is not a rule: it is the error the analyzer infrastructure reports when an analyzer option cannot be read.

The adoption record for this repository (counts and the plan to zero) is [ADOPTION.md](ADOPTION.md).

## Writing a rule page

Each page states what the rule reports, why, how to fix it, how to configure it, and when it stays quiet (generated
code and test projects). Keep the page name identical to the id.
