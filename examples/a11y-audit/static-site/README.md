# A11y audit: a static site with known failures
Jesus is King ✝️

Three pages with a set of deliberate accessibility failures, so a first run of the kit prints real findings. The run
needs no server and no network: the script reads the three files and passes them to `auditPages`, which runs the same
rules a crawl runs.

| Page | What is wrong on purpose |
|---|---|
| `index.html` | The logo has no `alt`, the first heading is an `h3` under an `h1`, the table has no caption, and "Click here" is not a useful link name |
| `about.html` | A link has no text and no label |
| `contact.html` | The `html` element has no `lang`, and the email field has no label |

Run it:

```bash
examples/a11y-audit/static-site/run.sh
```

The script prints the plain-language text report and then the gate line. It exits 1, because the gate failed: the five
failures on these pages are the point of the example. The first lines are:

```text
ACCESSIBILITY REPORT
====================
Site: https://example.org/
Checked on: 2026-12-12

WHAT WE FOUND
-------------
Your site has 5 problems that make it hard for some visitors to use; 4 are urgent. 2 more need a person to look at them.
```

`run.sh` runs `node audit-pages.mjs`. The script imports the kit from `js/anointed-a11y-audit/src/index.js` and reads
`index.html`, `about.html` and `contact.html` from this folder.

## Why the example does not serve the folder on localhost

The crawler refuses a loopback or private host on every hop, so `python3 -m http.server 8080` on this folder cannot be
read by the tool: every page would come back as a failure, and the run would fail the gate without reading a page.

To audit a copy of these pages on a public host, serve the folder there with any web server and crawl that address:

```bash
# on the public host, in the folder that holds the three pages
python3 -m http.server 8080

# from your machine, once the address is reachable
anointed-a11y-audit https://www.example.com/ --pages --format text
```

Use the same offline route for a site that is not public yet. The
[axe import example](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/a11y-audit/axe-import)
adds a checked-in axe-core result to the same home page.
