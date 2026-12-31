# AnointedAutomation.Versioning

Jesus is King ✝️

Strict Semantic Versioning 2.0.0 parser and comparer, and explicit version ranges with inclusive or exclusive bounds and an explicit prerelease switch for .NET. No dependencies.

## Public contract

- `SemanticVersion` implements `IComparable<SemanticVersion>` and `IEquatable<SemanticVersion>`.
- `SemanticVersion.Parse(string text)` parses a strict SemVer 2.0.0 value.
- `SemanticVersion.TryParse(string text, out SemanticVersion? version)` returns `false` for invalid input and never throws.
- `CompareTo` and the comparison operators (`<`, `>`, `<=`, `>=`) compare by SemVer 2.0.0 precedence: major, minor, patch numerically; a release version has higher precedence than a prerelease of the same core; prerelease identifiers compare left to right (numeric identifiers numerically, alphanumeric identifiers by ASCII ordinal, numeric lower than alphanumeric, fewer identifiers lower when all preceding identifiers are equal). Build metadata is ignored for precedence.
- `Equals`, `GetHashCode`, and `==`/`!=` compare full version identity, including build metadata.
- `VersionRange` takes explicit bounds: nullable lower/upper (null means unbounded on that side), an inclusive flag for each bound, and a required `includePrerelease` flag. `Contains` returns whether a version is inside the range. When `includePrerelease` is `false`, any version with a prerelease is outside the range.

Grammar is SemVer 2.0.0 exactly: no leading `v`, no whitespace, numeric core identifiers and numeric prerelease identifiers without leading zeros, identifiers `[0-9A-Za-z-]`, no empty identifiers. Core numbers are `ulong`; a number above `ulong.MaxValue` is a parse error.

## Failure behavior

- `SemanticVersion` constructor: throws `ArgumentNullException` when `prerelease` or `build` is null; throws `ArgumentException` when an identifier is null, empty, contains an invalid character, or a numeric prerelease identifier has a leading zero.
- `Parse`: throws `ArgumentNullException` when `text` is null; throws `FormatException` when the text is not a valid SemVer 2.0.0 value. The `FormatException` message includes the zero-based character position, the reason, and the bad value.
- `TryParse`: returns `false` for null or invalid input and never throws.
- Comparison operators (`<`, `>`, `<=`, `>=`): never throw. A null version has lower precedence than any version, matching `IComparable<T>.CompareTo` (null sorts first), so `null < version` and `version > null` are true.
- `VersionRange` constructor: throws `ArgumentException` when the range is inverted (lower greater than upper by precedence), or when the bounds are equal by precedence but either side is exclusive.
- `VersionRange.Contains`: throws `ArgumentNullException` when `version` is null.

## Usage

```csharp
using AnointedAutomation.Versioning;

SemanticVersion version = SemanticVersion.Parse("1.2.3-alpha.1+build.5");

bool beforeRelease = version < SemanticVersion.Parse("1.2.3");
bool inRange = new VersionRange(
    SemanticVersion.Parse("1.0.0"),
    true,
    SemanticVersion.Parse("2.0.0"),
    false,
    false).Contains(SemanticVersion.Parse("1.5.0"));
```
