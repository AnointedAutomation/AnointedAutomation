# A11y audit: import an axe-core result
Jesus is King ✝️

This example adds a checked-in axe-core result to the home page of the
[static site](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/a11y-audit/static-site), so
one report carries both kinds of finding: the native ones the kit finds in the HTML, and the color contrast failure axe
saw in a browser. `axe-home.json` holds one violation and one incomplete item in the shape axe-core writes.

## run.sh: the CLI with `--axe-results`

```bash
examples/a11y-audit/axe-import/run.sh
```

The script serves `../static-site` on `http://localhost:8080/`, runs the command line tool with the checked-in file, and
stops the server when the run ends:

```text
Serving examples/a11y-audit/static-site on http://localhost:8080/.
Accessibility report for http://localhost:8080/

1 page checked, 1 could not be read. 1 problem stops someone from using the site. 1 more thing needs a person to look.

What to fix first:
  1. axe/color-contrast (1 place): See the help page for this rule.
     https://www.w3.org/WAI/WCAG22/quickref/

Page http://localhost:8080/
  Could not be read: The host localhost is a loopback or private address, so the crawler will not read it.

anointed-a11y: read 0 of 1 page; 1 new problem (0 accepted by the baseline, 1 to review), fail-under 0: fail. 250 ms delay between pages. No page could be read, so the gate fails.
```

The run exits 1. The crawler refuses the loopback host, so the page cannot be read. The imported axe-core findings still
reach the report, because the merge matches them to the page by URL. That is the point of the example: the import works
even when the fetch does not, and the gate never reads an unread page as a pass.

## merge-report.mjs: the full report, offline

```bash
node examples/a11y-audit/axe-import/merge-report.mjs
```

This script audits `../static-site/index.html` as `http://localhost:8080/`, merges the same file and prints the full
plain-language report. The imported finding sits next to the native ones:

```text
ACCESSIBILITY REPORT
====================
Site: http://localhost:8080/
Checked on: 2026-12-12

WHAT WE FOUND
-------------
Your site has 3 problems that make it hard for some visitors to use; 2 are urgent. 4 more need a person to look at them.
```

The words of the problem line are axe's own `failureSummary`; the kit supplies an independent plain-language sentence
for a known axe id when it has one.

## Make your own axe result

axe-core needs a browser, so run it yourself on the pages you can open:

```bash
npx @axe-core/cli https://example.org/ --save axe-home.json
```

Then give the file to the tool, one option per page:

```bash
anointed-a11y-audit https://example.org/ --axe-results axe-home.json --format text
```

From a clone, `node js/anointed-a11y-audit/cli.js` runs the same command. The kit does not bundle or wrap axe-core; it
only reads the JSON that axe wrote.

This tool does not include or modify axe-core. It can read the JSON that axe-core (MPL-2.0) writes when you run axe
yourself. Reading that JSON places no license duty on your code.
