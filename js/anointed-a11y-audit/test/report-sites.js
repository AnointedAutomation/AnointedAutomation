// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The fixed sites the report tests read: one with no findings, one with a finding of each impact and one with only
 * needs-review items. They are the npm mirror of ReportTestSites in AnointedAutomation.A11yAudit.Tests, with the same
 * pages, lines and snippets, so both stacks render the same snapshot from the same input.
 */

import { A11yFinding, A11ySource, A11yStatus } from "../src/model.js";
import { failedByImpact } from "../src/engine.js";

/** The injected date every report in these tests says it was checked on. */
export const GENERATED_ON = "2026-12-10";

/** The site URL every test site uses. */
export const SITE_URL = "https://example.com/";

/** Wraps pages in a site result with no site findings and no skipped pages, counting as the kit does. */
function site(pages) {
  const siteFindings = [];
  const all = [...pages.flatMap((page) => page.findings), ...siteFindings];
  return {
    siteUrl: SITE_URL,
    pagesAudited: pages.length,
    pagesFailed: pages.filter((page) => page.failure !== null).length,
    pagesSkippedByCap: 0,
    pagesSkippedByRobots: 0,
    needsReviewCount: all.filter((finding) => finding.status === A11yStatus.NeedsReview).length,
    failedByImpact: failedByImpact(all),
    pages,
    siteFindings,
  };
}

/** Builds one page result with a 200 answer and no failure. */
function page(url, findings) {
  return {
    url,
    finalUrl: url,
    statusCode: 200,
    contentType: "text/html",
    bytesRead: 1024,
    truncated: false,
    failure: null,
    findings,
  };
}

/** Builds one failed finding. */
function finding(ruleId, impact, path, snippet, message, line, options = {}) {
  const { elementText = null, headingText = null } = options;
  return A11yFinding.fromOptions({
    ruleId,
    status: A11yStatus.Failed,
    impact,
    pageUrl: SITE_URL,
    path,
    snippet,
    message,
    line,
    column: 1,
    source: A11ySource.Native,
    elementText,
    headingText,
  });
}

/** Builds one needs-review finding. */
function review(ruleId, impact, path, snippet, message, line) {
  return A11yFinding.fromOptions({
    ruleId,
    status: A11yStatus.NeedsReview,
    impact,
    pageUrl: SITE_URL,
    path,
    snippet,
    message,
    line,
    column: 1,
    source: A11ySource.Native,
  });
}

/** A site with two pages and no findings at all. */
export function cleanSite() {
  return site([
    page("https://example.com/", []),
    page("https://example.com/about", []),
  ]);
}

/** A site with one finding of each impact on one page and a clean second page. */
export function eachImpactSite() {
  return site([
    page("https://example.com/", [
      finding("img-alt", 4, "html > body > main > img:nth-of-type(1)", "<img src=\"team.jpg\">", "Give the image a short alt text.", 12, { elementText: null, headingText: "Our team" }),
      finding("form-label", 3, "html > body > main > form:nth-of-type(1) > input:nth-of-type(1)", "<input type=\"email\" name=\"email\">", "Give the form field a label.", 20, { elementText: "Sign up", headingText: null }),
      finding("heading-order", 2, "html > body > main > h4:nth-of-type(1)", "<h4>Directions</h4>", "Do not skip a heading level.", 30, { elementText: null, headingText: "Directions" }),
      finding("link-in-text-block", 1, "html > body > main > p:nth-of-type(2) > a:nth-of-type(1)", "<a href=\"/give\">Give</a>", "Make the link stand out from the text.", 40, { elementText: "Give", headingText: null }),
    ]),
    page("https://example.com/about", []),
  ]);
}

/** A site whose only page has two needs-review items and no failure. */
export function onlyNeedsReviewSite() {
  return site([
    page("https://example.com/", [
      review("img-alt", 3, "html > body > main > img:nth-of-type(1)", "<img src=\"{{ photo }}\">", "Check the alt text of this image.", 12),
      review("aria-hidden-focusable", 2, "html > body > div:nth-of-type(1)", "<div aria-hidden=\"true\">", "Check whether this part can be reached with the keyboard.", 18),
    ]),
  ]);
}

/** A site with two failed findings that share a score, to prove the tie order by rule id. */
export function tiedFixesSite() {
  return site([
    page("https://example.com/", [
      finding("aria-valid-attr", 3, "html > body > div:nth-of-type(1)", "<div aria-bogus=\"1\">", "Fix the attribute name.", 10),
      finding("aria-valid-attr", 3, "html > body > div:nth-of-type(2)", "<div aria-bogus=\"1\">", "Fix the attribute name.", 12),
      finding("aria-valid-attr", 3, "html > body > div:nth-of-type(3)", "<div aria-bogus=\"1\">", "Fix the attribute name.", 14),
      finding("area-alt", 3, "html > body > map:nth-of-type(1) > area:nth-of-type(1)", "<area href=\"/a\">", "Give the area an alt text.", 20),
    ]),
  ]);
}

/** A site with one minor problem, so the verdict uses its singular form. */
export function oneMinorSite() {
  return site([
    page("https://example.com/", [
      finding("link-in-text-block", 1, "html > body > main > p:nth-of-type(1) > a:nth-of-type(1)", "<a href=\"/give\">Give</a>", "Make the link stand out from the text.", 8, { elementText: "Give", headingText: null }),
    ]),
  ]);
}

/** A site whose place comes from the element text, then the heading, then the snippet alone. */
export function whereOrderSite() {
  return site([
    page("https://example.com/", [
      finding("link-in-text-block", 1, "html > body > main > p:nth-of-type(1) > a:nth-of-type(1)", "<a href=\"/give\">Give</a>", "Make the link stand out from the text.", 8, { elementText: "Give", headingText: "Ways to give" }),
      finding("img-alt", 4, "html > body > main > img:nth-of-type(1)", "<img src=\"team.jpg\">", "Give the image a short alt text.", 12, { elementText: null, headingText: "Our team" }),
      finding("form-label", 3, "html > body > main > form:nth-of-type(1) > input:nth-of-type(1)", "<input type=\"email\" name=\"email\">", "Give the form field a label.", 20),
    ]),
  ]);
}

/** A site whose snippet carries a script tag, so the escaping test has real user text. */
export function scriptInSnippetSite() {
  return site([
    page("https://example.com/", [
      finding("link-name", 3, "html > body > main > a:nth-of-type(1)", "<a href=\"/x\"><script>alert(1)</script></a>", "Give the link a text.", 9),
    ]),
  ]);
}
