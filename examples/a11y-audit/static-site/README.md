# A11y audit: a static site with known failures
Jesus is King ✝️

Three pages with a set of deliberate accessibility failures, so a first run of the kit prints real findings.

| Page | What is wrong on purpose |
|---|---|
| `index.html` | The logo has no `alt`, the first heading is an `h3` under an `h1`, the table has no caption, and "Click here" is not a useful link name |
| `about.html` | A link has no text and no label |
| `contact.html` | The `html` element has no `lang`, and the email field has no label |

## run.sh: serve the folder and run the CLI

```bash
examples/a11y-audit/static-site/run.sh
```

The script starts `python3 -m http.server 8080` in this folder, runs the command line tool on
`http://localhost:8080/`, and stops the server when the run ends:

```text
Serving this folder on http://localhost:8080/.
Accessibility report for http://localhost:8080/

1 page checked, 1 could not be read. 0 problems stop people from using the site. 0 more things need a person to look.

Page http://localhost:8080/
  Could not be read: The host localhost is a loopback or private address, so the crawler will not read it.

anointed-a11y: read 0 of 1 page; 0 new problems (0 accepted by the baseline, 0 to review), fail-under 0: fail. 250 ms delay between pages. No page could be read, so the gate fails.
```

The run exits 1. The crawler refuses a loopback or private host on every hop, before it sends a request, so a site on
`localhost` cannot be read. That is the guard working as designed, not a broken example.

The #859 spec names `--pages` in this command. The npm CLI has no `--pages` flag and exits 2 on it, so the script leaves
it out; the crawl reads the start page and its links already.

## audit-files.sh: the full report, offline

```bash
examples/a11y-audit/static-site/audit-files.sh
```

This script reads the three files and passes them to `auditPages`, which runs the same rules the crawl runs. It prints
the full plain-language report, so the example still shows what an adopter gets from a site the guard can read:

```text
ACCESSIBILITY REPORT
====================
Site: https://example.org/
Checked on: 2026-12-12

WHAT WE FOUND
-------------
Your site has 5 problems that make it hard for some visitors to use; 4 are urgent. 2 more need a person to look at them.
```

It exits 1 as well, because the gate failed: the five failures on these pages are the point of the example.

## A site the guard can read

To audit a copy of these pages on a public host, serve the folder there with any web server and crawl that address:

```bash
# on the public host, in the folder that holds the three pages
python3 -m http.server 8080

# from your machine, once the address is reachable
anointed-a11y-audit https://www.example.com/ --pages --format text
```

The [axe import example](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/a11y-audit/axe-import)
adds a checked-in axe-core result to the home page of this site.
