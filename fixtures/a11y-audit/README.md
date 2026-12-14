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

Every registered rule has a folder, and a test requires it, so a rule cannot land without the pages that prove it. A
site rule is evaluated on its page plus one small home page that offers a help link, which the two test suites hold as
`SiteMatePage` and `SITE_MATE_PAGE`; the page result then holds the findings of that site rule on the fixture page.

## The page result

Both stacks write one page result as:

```json
{
  "url": "https://example.org/church-home",
  "finalUrl": null,
  "statusCode": null,
  "contentType": null,
  "bytesRead": 1560,
  "truncated": false,
  "failure": null,
  "findings": []
}
```

A finding is one object, with its keys in this order: `ruleId`, `status` (`failed` or `needsReview`), `impact`
(`minor`, `moderate`, `serious` or `critical`), `pageUrl`, `path`, `snippet`, `message`, `line`, `column` and `source`
(`native`, `axe` or `both`). The JSON is UTF-8, indented with two spaces, and ends with one newline. This is the page
shape the `--format json` output of the tools prints, in the shape of `A11yJsonReport`.

The 10 pages are fictional: `church-home`, `event`, `donation-form`, `contact-form`, `blog-post`, `gallery`,
`sermon-archive`, `staff-directory`, `volunteer-signup` and `location-hours`. Every page name is its URL path under
`https://example.org/`. The pages carry the problems of a real small church site, so they give the rules something to
find and the goldens record what each rule reports.

## Regenerating a golden

When a rule or a page changes, run the engine again and review every finding against WCAG before you commit the new
golden: a difference is either the change you meant or a bug. The .NET test class holds a temporary `WriteGoldens` test
for this; generate, review, remove it, and then run both suites. The Node tests read the same files, so a change that
one stack accepts and the other rejects shows a parity bug.

## Coverage

`coverage.json` is an array of the 55 WCAG 2.2 A and AA criteria, sorted by criterion:
`{"criterion": "1.1.1", "title": "Non-text Content", "level": "A", "status": "checked", "rules": ["img-alt",
"input-image-alt", "svg-name"], "reason": "A native rule decides the whole criterion from the HTML."}`. `status` is
`checked` when a native rule decides the criterion from the HTML, `partly` when a rule tests part of it or asks a person
to confirm, and `manual` when no static check can decide it; `reason` says which. A `checked` or `partly` row names at
least one rule id; a `manual` row names none. Every named rule id must exist in the registry, and every criterion of a
registered rule must appear in the table; `Coverage_RegistryAndTableAgree` enforces both, and
`WcagCoverageTests.CoverageFile_EqualsRows` keeps this file equal to `WcagCoverage.Rows`.

Both package READMEs carry the same table between `<!-- coverage:start -->` and `<!-- coverage:end -->`. The table is
the rendering of `coverage.json`, and `Coverage_ReadmeTableMatchesJson` fails when the two differ. Change
`coverage.json` and its table in the same commit.

## Running the fixtures

- .NET: the test project copies this folder to `fixtures/` next to the test assembly.
- Node: the test file reads it through `new URL("../../../fixtures/a11y-audit/", import.meta.url)`.

Both stacks read the same files, so a golden that one stack accepts and the other rejects shows a parity bug.
