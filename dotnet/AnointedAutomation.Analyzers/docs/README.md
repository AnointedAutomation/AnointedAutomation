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
| AA0011 | [AA0011.md](AA0011.md) | Order sections, accessibility groups and events | Info, code fix |
| AA0012 | [AA0012.md](AA0012.md) | Alphabetize fields within each group | Info, code fix |
| AA0013 | [AA0013.md](AA0013.md) | Alphabetize properties within each accessibility group | Info, code fix |
| AA0014 | [AA0014.md](AA0014.md) | Alphabetize methods within each accessibility group | Info, code fix |
| AA0015 | [AA0015.md](AA0015.md) | Place instance value fields before reference fields | Info, code fix |
| AA0016 | [AA0016.md](AA0016.md) | Order constructors by increasing parameter count | Info, code fix |
| AA0017 | [AA0017.md](AA0017.md) | Keep overloads together within each accessibility group | Info, code fix |
| AA0018 | [AA0018.md](AA0018.md) | Alphabetize nested types | Info, code fix |
| AA0019 | [AA0019.md](AA0019.md) | Too many parameters without a smaller overload | Error, no fix |
| AA0101 | [AA0101.md](AA0101.md) | The individual arguments provided by a TestCaseAttribute must match the type of the corresponding parameter of the method | Error, no fix |
| AA0102 | [AA0102.md](AA0102.md) | The TestCaseSource should use nameof operator to specify target | Warning, no fix |
| AA0103 | [AA0103.md](AA0103.md) | The TestCaseAttribute provided too few arguments | Error, no fix |
| AA0104 | [AA0104.md](AA0104.md) | The TestCaseAttribute provided too many arguments | Error, no fix |
| AA0105 | [AA0105.md](AA0105.md) | The type of the value specified via ExpectedResult must match the return type of the method | Error, no fix |
| AA0106 | [AA0106.md](AA0106.md) | ExpectedResult must not be specified when the method returns void | Error, no fix |
| AA0107 | [AA0107.md](AA0107.md) | The method has non-void return type, but no result is expected in ExpectedResult | Error, no fix |
| AA0108 | [AA0108.md](AA0108.md) | Specifying ParallelScope.Self on assembly level has no effect | Warning, no fix |
| AA0109 | [AA0109.md](AA0109.md) | One may not specify ParallelScope.Children on a non-parameterized test method | Error, no fix |
| AA0110 | [AA0110.md](AA0110.md) | One may not specify ParallelScope.Fixtures on a test method | Error, no fix |
| AA0111 | [AA0111.md](AA0111.md) | The TestCaseSource argument does not specify an existing member | Error, no fix |
| AA0112 | [AA0112.md](AA0112.md) | The async test method must have a non-void return type | Error, no fix |
| AA0113 | [AA0113.md](AA0113.md) | The async test method must have a non-generic Task return type when no result is expected | Error, no fix |
| AA0114 | [AA0114.md](AA0114.md) | The async test method must have a Task&lt;T&gt; return type when a result is expected | Error, no fix |
| AA0115 | [AA0115.md](AA0115.md) | The source type does not implement I(Async)Enumerable | Error, no fix |
| AA0116 | [AA0116.md](AA0116.md) | The source type does not have a default constructor | Error, no fix |
| AA0117 | [AA0117.md](AA0117.md) | The specified source is not static | Error, no fix |
| AA0118 | [AA0118.md](AA0118.md) | The number of parameters provided by the TestCaseSource does not match the number of parameters in the target method | Error, no fix |
| AA0119 | [AA0119.md](AA0119.md) | The source specified by the TestCaseSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable | Error, no fix |
| AA0120 | [AA0120.md](AA0120.md) | The TestCaseSource provides parameters to a source - field or property - that expects no parameters | Error, no fix |
| AA0121 | [AA0121.md](AA0121.md) | The ValueSource should use nameof operator to specify target (replaces NUnit1021) | Warning, code fix |
| AA0122 | [AA0122.md](AA0122.md) | The specified source is not static (replaces NUnit1022) | Error, no fix |
| AA0123 | [AA0123.md](AA0123.md) | The target method expects parameters which cannot be supplied by the ValueSource (replaces NUnit1023) | Error, no fix |
| AA0124 | [AA0124.md](AA0124.md) | The source specified by the ValueSource does not return an I(Async)Enumerable (replaces NUnit1024) | Error, no fix |
| AA0125 | [AA0125.md](AA0125.md) | The ValueSource argument does not specify an existing member (replaces NUnit1025) | Error, no fix |
| AA0126 | [AA0126.md](AA0126.md) | The test or setup/teardown method is not public (replaces NUnit1026) | Error, code fix |
| AA0127 | [AA0127.md](AA0127.md) | The test method has parameters, but no arguments are supplied by attributes (replaces NUnit1027) | Error, no fix |
| AA0129 | [AA0129.md](AA0129.md) | The number of parameters provided by the TestCaseSource does not match the number of parameters in the Test method (replaces NUnit1029) | Error, no fix |
| AA0130 | [AA0130.md](AA0130.md) | The type of parameter provided by the TestCaseSource does not match the type of the parameter in the Test method (replaces NUnit1030) | Error, no fix |
| AA0131 | [AA0131.md](AA0131.md) | The individual arguments provided by a ValuesAttribute must match the type of the corresponding parameter of the method (replaces NUnit1031) | Error, no fix |
| AA0132 | [AA0132.md](AA0132.md) | An IDisposable field/property should be Disposed in a TearDown method (replaces NUnit1032) | Error, no fix |
| AA0133 | [AA0133.md](AA0133.md) | The Write methods on TestContext will be marked as Obsolete and eventually removed (replaces NUnit1033) | Warning, code fix |
| AA0134 | [AA0134.md](AA0134.md) | Base TestFixtures should be abstract (replaces NUnit1034) | Warning, code fix |
| AA0135 | [AA0135.md](AA0135.md) | The step parameter to Range cannot be zero (replaces NUnit1035) | Error, no fix |
| AA0136 | [AA0136.md](AA0136.md) | The value for 'from' must be less than 'to' when 'step' is positive (replaces NUnit1036) | Error, no fix |
| AA0137 | [AA0137.md](AA0137.md) | The value for 'from' must be greater than 'to' when 'step' is negative (replaces NUnit1037) | Error, no fix |
| AA0138 | [AA0138.md](AA0138.md) | The type of the attribute values does not match the parameter type (replaces NUnit1038) | Error, no fix |
| AA0139 | [AA0139.md](AA0139.md) | OneTimeSetUp and OneTimeTearDown methods must be static with InstancePerTestCase (replaces NUnit1039) | Error, no fix |

AA9000 is not a rule: it is the error the analyzer infrastructure reports when an analyzer option cannot be read.

The adoption record for this repository (counts and the plan to zero) is [ADOPTION.md](ADOPTION.md).

## Writing a rule page

Each page states what the rule reports, why, how to fix it, how to configure it, and when it stays quiet (generated
code and test projects). Keep the page name identical to the id.
