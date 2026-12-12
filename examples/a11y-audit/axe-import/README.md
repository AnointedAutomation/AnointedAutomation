# A11y audit: import an axe-core result
Jesus is King ✝️

This example adds a checked-in axe-core result to the home page of the
[static site](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/a11y-audit/static-site) and
prints one report with both kinds of finding: the native ones the kit finds in the HTML, and the color contrast failure
axe saw in a browser.

Run it:

```bash
examples/a11y-audit/axe-import/run.sh
```

The script audits `../static-site/index.html` as `https://example.org/`, merges `axe-home.json` and prints the text
report, then the count of imported findings and the gate line. It exits 1, because the gate failed: the failures are
the point of the example. The imported finding appears in the page list as a colour problem:

```text
- Fix any of the following:
  Where: <p>We are a small volunteer group. We meet on the first Tuesday of each month at the community hall.</p>
  Who it affects: Some visitors may not be able to use this part of the page.
  How to fix: Ask your developer about this one.
  For your developer: axe/color-contrast, main > p:nth-of-type(1)
```

`axe-home.json` holds one violation and one incomplete item in the shape axe-core writes, so the report has one failed
finding and one needs-review finding from the import. The words of the problem line are axe's own
`failureSummary`; the kit supplies an independent plain-language sentence for a known axe id when it has one.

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
