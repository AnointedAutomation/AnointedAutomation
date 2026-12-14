# A11y audit trial run, December 2026

Jesus is King ✝️

This folder holds the first real-world trial of `anointed-a11y-audit` (issue #860): one read-only run per site against
four public sites, with the JSON, Markdown and HTML reports and the run log kept under `<host>/`.

**Status: the trial did not run, so there are no per-site reports yet.** The machine that attempted the run (agent
sandbox, 2026-12-12) has no outbound network except an allowlist (npm, PyPI, the GitHub API). For the four sites the
DNS name does not resolve and the HTTP proxy answers `403` to a `CONNECT`, so no page was read. A report is not
written from guesses: a report with no page data is worse than no report.

This record does not close #860. The issue stays open until a machine with internet access writes the four reports,
fills the table, posts it on #860 and does the drift check. Its pull request references it, and does not close it.

A status comment with the empty table and the filed defects is on the issue:
[#860 comment](https://github.com/AnointedAutomation/AnointedAutomation/issues/860#issuecomment-7648032508).

## What the trial still has to do

On a machine with internet access, per host, in this order, never in parallel:

```bash
# one folder per host, all four names exactly as the issue gives them
# one crawl writes a11y-report.json, a11y-report.md and a11y-report.html into the folder (#997)
dotnet run --project dotnet/AnointedAutomation.A11yAudit.Cli -c Release -- \
  https://www.anointedautomation.net/ --max-pages 50 \
  --format json,md,html --out-dir docs/a11y-trial-2026-12/www.anointedautomation.net \
  2> docs/a11y-trial-2026-12/www.anointedautomation.net/run.log
```

Repeat for `https://www.alexanderfields.me/`, `https://www.animaldander.com/` and `https://store.anointed.company/`.

Three points about the command (see "Gaps" below):

- One crawl writes the three reports, so the JSON, the Markdown and the HTML describe the same page set and the site
  is read once (#997).
- The second run for the drift check goes to `/tmp/a11y-run2/<host>` and is compared with `diff -r`; drift is recorded
  in this README, not fixed.
- The gate at serious is not a flag. Count the findings with impact `critical` or `serious` in `a11y-report.json`;
  the gate fails when that count is more than 0.

## The table the issue asks for

| Site | Pages audited | Pages failed | Findings (crit/ser/mod/min) | Top five rules | Worst three pages | Score | Gate at serious | robots.txt honored | Requests to that host |
|---|---|---|---|---|---|---|---|---|---|
| www.anointedautomation.net | not run | not run | not run | not run | not run | not run | not run | not run | not run |
| www.alexanderfields.me | not run | not run | not run | not run | not run | not run | not run | not run | not run |
| www.animaldander.com | not run | not run | not run | not run | not run | not run | not run | not run | not run |
| store.anointed.company | not run | not run | not run | not run | not run | not run | not run | not run | not run |

The per-site fix list, the false-positive list and the drift note come from that data and are also still open.

## Gaps between the issue's command and the merged CLI

The issue names `--pages --max-pages 50 --format json,md,html --respect-robots --delay-ms 250 --user-agent ... --out-dir`.
The CLI that attempted the trial took none of those, so the command exited 2, "Unknown option", and audited nothing.
The CLI now takes every one of them (#996), and one crawl writes one report per format into `--out-dir` (#997).

What the CLI does give the trial:

| Requirement | State today |
|---|---|
| Only the four hosts | Met: `UrlGuard` keeps every request on the site's own host. |
| robots.txt | Met, and always on: `CrawlOptions` defaults `respectRobots` to true and the CLI always passes true. |
| User agent names the tool | Met, fixed at `anointed-a11y-audit/1.0 (+https://github.com/AnointedAutomation/AnointedAutomation)`. |
| 250 ms politeness delay | **Met: `--delay-ms` defaults to 250 ms in both stacks and the run log names the pacing (#995).** |
| Request count per host in the run log | **Met: the run log names the requests per host, the pages read, the paths robots.txt kept out and the delay (#998).** |
| JSON, Markdown and HTML in one run | **Met: `--format json,md,html --out-dir <host>` crawls once and writes `a11y-report.json`, `.md` and `.html` (#997).** |

## Defects confirmed while attempting the run

1. [#994](https://github.com/AnointedAutomation/AnointedAutomation/issues/994) A crawl that read no page at all
   passes the gate. A one-page probe of `https://www.anointedautomation.net/` failed at the transport, wrote a JSON
   report with `"pagesFailed": 1` and `"failure": "The request failed: ... 403"`, then printed
   `0 new problems ... fail-under 0: pass` and exited 0. A dead network reads as a clean site. Severity: medium.
2. [#995](https://github.com/AnointedAutomation/AnointedAutomation/issues/995) No politeness delay exists, so the
   250 ms the issue requires cannot be met and requests go back to back. Severity: medium.
3. [#996](https://github.com/AnointedAutomation/AnointedAutomation/issues/996) The flags the issue and the #856 flag
   spec name are absent, so the documented command exits 2 and audits nothing. Severity: medium.
4. [#997](https://github.com/AnointedAutomation/AnointedAutomation/issues/997) One report format per run, with no
   output folder: the three formats need three crawls of the same site. Severity: low. Fixed: `--format` takes a comma
   list and `--out-dir` names the folder, so one crawl writes `a11y-report.json`, `.md` and `.html`.
5. [#998](https://github.com/AnointedAutomation/AnointedAutomation/issues/998) No request log: the run log cannot show
   requests per host, which is an acceptance criterion of #860. Severity: low.

Each defect is its own issue in this repository, as #860 asks. None is fixed here: the issue puts tool fixes in their
own issues. No site was edited and nothing was filed in the sites' repositories.

## Acceptance criteria of #860

- [ ] Reports for all four sites in their folders, and the table complete: **open, blocked on network access.**
- [x] The comment lists tool defects, each a filed issue: **posted on #860
  ([comment](https://github.com/AnointedAutomation/AnointedAutomation/issues/860#issuecomment-7648032508)) with #994,
  #995, #996, #997 and #998.**
- [ ] No request to a host other than the four, with request counts in the run log: **blocked on #998.**
- [ ] robots.txt honored and the delay noted: **robots is honored and the delay is met: `--delay-ms` defaults to
  250 ms and the run log names it (#995).**

## Out of scope

Fixing the sites, issues in the sites' repositories, other domains, logins, and a recurring schedule.
