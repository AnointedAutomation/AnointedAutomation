# Accessibility audit fixtures

Jesus is King ✝️

One folder of HTML and golden JSON that both stacks read: the xunit tests of `AnointedAutomation.A11yAudit` and the Node
tests of `@anointedautomation/anointed-a11y-audit`. The folder sits at the repository root, so neither package publishes
it.

## Layout

| Path | What it holds |
|---|---|
| `rules/<rule-id>/pass.html` | A page the rule must not fail |
| `rules/<rule-id>/fail.html` | A page the rule must fail |
| `rules/<rule-id>/fail.expected.json` | The page result of `fail.html` |
| `pages/<name>.html` | A whole hand-written page of a small church site |
| `pages/<name>.expected.json` | The page result of that page |
| `coverage.json` | Every WCAG 2.2 A and AA criterion with its status and the rules that test it |

No rule ships in 1.0.0. The rule issues (#852, #853) add entries to the registry, and the first rule adds its folder
here. `EveryRegisteredRule_HasPassAndFailFixtures` then requires the folder, so a rule cannot land without its pages.

## The page result

Both stacks write one page result as:

```json
{
  "url": "https://example.org/church-home",
  "findings": []
}
```

A finding is one object, with its keys in this order: `ruleId`, `status` (`Failed` or `NeedsReview`), `impact` (`Minor`,
`Moderate`, `Serious` or `Critical`), `pageUrl`, `path`, `snippet`, `message`, `line`, `column` and `source` (`Native`,
`Axe` or `Both`). The JSON is UTF-8, indented with two spaces, and ends with one newline. This is the shape the
`--format json` output of #856 prints for a page.

The 10 pages are fictional: `church-home`, `event`, `donation-form`, `contact-form`, `blog-post`, `gallery`,
`sermon-archive`, `staff-directory`, `volunteer-signup` and `location-hours`. Every page name is its URL path under
`https://example.org/`. The pages carry the problems of a real small church site, so a rule that lands changes their
golden files; regenerate the goldens with the engine and review each finding against WCAG before you commit it.

## Coverage

`coverage.json` is an array, sorted by criterion: `{"criterion": "1.1.1", "level": "A", "status": "checked",
"rules": ["img-alt"]}`. `status` is `checked` when a rule tests the whole criterion, `partly` when a rule tests part of
it and `manual` when no static check can decide it and a person must look. A `checked` or `partly` row names at least
one rule id; a `manual` row names none. Every named rule id must exist in the registry, and every criterion of a
registered rule must appear in the table; `Coverage_RegistryAndTableAgree` enforces both.

Both package READMEs carry the same table between `<!-- coverage:start -->` and `<!-- coverage:end -->`. The table is
the rendering of `coverage.json`, and `Coverage_ReadmeTableMatchesJson` fails when the two differ. Change
`coverage.json` and its table in the same commit.

## Running the fixtures

- .NET: the test project copies this folder to `fixtures/` next to the test assembly.
- Node: the test file reads it through `new URL("../../../fixtures/a11y-audit/", import.meta.url)`.

Both stacks read the same files, so a golden that one stack accepts and the other rejects shows a parity bug.
