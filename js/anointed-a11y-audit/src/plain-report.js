// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The plain-language report a content owner can act on: a verdict, the counts by impact in plain words, the top five
 * fixes ranked by how many people are hit and how easy the fix is, then each page with what is wrong, where, who it
 * hurts and how to fix it in a CMS, and what the tool could not check. It mirrors A11yReportBuilder and
 * A11yReportRenderer in AnointedAutomation.A11yAudit: one report model, three renderers, the same words and the same
 * layout, so the two stacks print one site the same way.
 */

import { escapeHtml } from "./model.js";
import { plainText } from "./plain-text.js";
import { ruleRegistry } from "./registry.js";

/** The plain word of each impact, most severe first. */
const IMPACTS = [
  { impact: 4, word: "Urgent" },
  { impact: 3, word: "Important" },
  { impact: 2, word: "Should fix" },
  { impact: 1, word: "Nice to fix" },
];

/** The title of the report in every format. */
export const REPORT_TITLE = "Accessibility report";

/** The footer line of the HTML report. */
export const REPORT_FOOTER = "Report made by Anointed Automation. Jesus is King.";

/** The sentence a page with only needs-review items shows. */
export const NEEDS_REVIEW_ONLY_PAGE = "No problem we can test for on this page. A person should also look at the items under What this tool cannot check.";

/** The prefix of the one line that lists the pages with no findings. */
export const CLEAN_PAGES_PREFIX = "No problems found on: ";

/** The label before the place of a finding. */
export const WHERE_LABEL = "Where: ";

/** The label before the person a finding affects. */
export const WHO_LABEL = "Who it affects: ";

/** The label before a finding's fix steps. */
export const HOW_TO_FIX_LABEL = "How to fix: ";

/** The label before a finding's technical line. */
export const DEVELOPER_LABEL = "For your developer: ";

const DATE = /^\d{4}-\d{2}-\d{2}$/;

/** Throws when a string the report must print is blank. */
function requireText(value, what) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`A report needs ${what}.`);
  }
  return value;
}

/** Throws when a list the report must read is not an array. */
function requireList(value, what) {
  if (!Array.isArray(value)) {
    throw new TypeError(`A report needs ${what}; use an empty list for none.`);
  }
  return value;
}

/**
 * Builds the plain-language report of one site.
 * @param {object} site The audited site, in the shape the kit returns.
 * @param {string} generatedOn The date the report says it was checked on, as yyyy-mm-dd.
 * @returns {object} The report content, which the renderers format.
 */
export function buildReport(site, generatedOn) {
  if (site === null || typeof site !== "object") {
    throw new TypeError("A report needs the site result.");
  }
  if (typeof generatedOn !== "string" || !DATE.test(generatedOn) || Number.isNaN(Date.parse(`${generatedOn}T00:00:00Z`))) {
    throw new TypeError("A report needs the date it was checked on, as yyyy-mm-dd.");
  }

  const counts = IMPACTS.map((entry) => Object.freeze({ word: entry.word, count: failedWithImpact(site, entry.impact) }));
  const cleanPages = [];
  const pages = pageSections(site, cleanPages);

  return Object.freeze({
    siteUrl: requireText(site.siteUrl, "the site URL"),
    verdict: verdict(site),
    generatedOn,
    counts: Object.freeze(counts),
    topFixes: Object.freeze(topFixes(site)),
    pages: Object.freeze(pages),
    cleanPages: Object.freeze(cleanPages),
    cannotCheck: Object.freeze(cannotCheck(site)),
  });
}

/**
 * Lists every fixed sentence the report uses, so the reading-level test scores the templates as well as the per-rule
 * text. A sentence with a value in it is listed with a sample value.
 * @returns {string[]} The fixed sentences, in report order.
 */
export function templateSentences() {
  return [
    "We checked 12 pages and found no problems we can test for. A person should still check the items listed under What this tool cannot check.",
    "Your site has 12 problems that make it hard for some visitors to use; 3 are urgent.",
    "Your site has 1 problem that makes it hard for some visitors to use; 1 is urgent.",
    "Your site has 1 problem that makes it hard for some visitors to use; it is not urgent.",
    "Your site has 12 problems that make it hard for some visitors to use; none of them are urgent.",
    "4 more need a person to look at them.",
    "1 more needs a person to look at it.",
    NEEDS_REVIEW_ONLY_PAGE,
    "3 places need a person to check them.",
    "1 place needs a person to check it.",
    "We could not read this page.",
    "Part of this page was too long to read.",
    "We did not check 3 pages because the site is large.",
    "We did not check 1 page because the site is large.",
    "We did not check 3 pages because the robot rule file says no.",
    "We did not check 1 page because the robot rule file says no.",
    "Colors and contrast: we cannot see the page, so a person must check each text color against its background.",
    "Keyboard use: we cannot send key presses, so a person must tab through each page.",
    "Focus and motion: a browser is needed to see where the focus goes and how things move.",
    "Video and audio: a person must check the captions and the transcripts.",
  ];
}

/** The one-paragraph verdict: how many problems there are, how many are urgent and how many items remain. */
function verdict(site) {
  const failed = failedCount(site);
  const urgent = failedWithImpact(site, 4) + failedWithImpact(site, 3);

  let text;
  if (failed === 0) {
    text = `We checked ${pageWord(site.pagesAudited)} and found no problems we can test for. `
      + "A person should still check the items listed under What this tool cannot check.";
  } else if (failed === 1) {
    text = urgent === 1
      ? "Your site has 1 problem that makes it hard for some visitors to use; 1 is urgent."
      : "Your site has 1 problem that makes it hard for some visitors to use; it is not urgent.";
  } else if (urgent === 0) {
    text = `Your site has ${failed} problems that make it hard for some visitors to use; none of them are urgent.`;
  } else {
    text = `Your site has ${failed} problems that make it hard for some visitors to use; ${urgent} ${urgent === 1 ? "is" : "are"} urgent.`;
  }

  const needsReview = site.needsReviewCount;
  if (needsReview === 1) {
    text = `${text} 1 more needs a person to look at it.`;
  } else if (needsReview > 1) {
    text = `${text} ${needsReview} more need a person to look at them.`;
  }
  return text;
}

/** Writes the top five fixes, best first: the impact weight times the places, divided by the ease of the fix. */
function topFixes(site) {
  const groups = [...groupByRule(site, 1).values()];
  groups.sort(compareGroups);

  return groups.slice(0, 5).map((group) => {
    const text = plainText(group.ruleId, group.message);
    return Object.freeze({
      ruleId: group.ruleId,
      whatIsWrong: text.whatIsWrong,
      occurrences: group.occurrences,
      howToFix: text.howToFix,
    });
  });
}

/** Builds the page sections, in crawl order, and collects the pages with no findings at all. */
function pageSections(site, cleanPages) {
  const sections = [];
  for (const page of site.pages) {
    if (page.failure !== null) {
      continue;
    }

    const items = [];
    let needsReview = false;
    for (const finding of page.findings) {
      if (finding.status === 1) {
        items.push(reportItem(finding));
      } else if (finding.status === 2) {
        needsReview = true;
      }
    }

    if (items.length === 0 && !needsReview) {
      cleanPages.push(page.url);
      continue;
    }

    sections.push(Object.freeze({ url: page.url, items: Object.freeze(items) }));
  }
  return sections;
}

/** Turns one failed finding into the words a content owner reads, then the developer line. */
function reportItem(finding) {
  const text = plainText(finding.ruleId, finding.message);
  return Object.freeze({
    whatIsWrong: text.whatIsWrong,
    where: where(finding),
    whoItAffects: text.whyItMatters,
    howToFix: text.howToFix,
    developerLine: developerLine(finding),
  });
}

/** Writes the place of a finding: the element's words first, then the heading above it, then the snippet. */
function where(finding) {
  if (typeof finding.elementText === "string" && finding.elementText.trim() !== "") {
    return WHERE_LABEL + condense(finding.elementText);
  }
  if (typeof finding.headingText === "string" && finding.headingText.trim() !== "") {
    return WHERE_LABEL + condense(finding.headingText);
  }
  return WHERE_LABEL + condense(decodeHtml(finding.snippet));
}

/** Writes the technical line of a finding: the rule id, its WCAG criteria and level, and the selector path. */
function developerLine(finding) {
  const rule = findRule(finding.ruleId);
  if (rule === null) {
    return `${finding.ruleId}, ${finding.path}`;
  }
  return `${finding.ruleId}, WCAG ${rule.criteria.join(", ")} (${levelName(rule.level)}), ${finding.path}`;
}

/** Finds a registered rule, or null when the id is not a native rule. */
function findRule(ruleId) {
  for (const rule of ruleRegistry.allRules()) {
    if (rule.id === ruleId) {
      return rule;
    }
  }
  return null;
}

/** Returns the cannot-read text for a page, or null when the page was read fully. */
function pageCannotReadText(page) {
  if (page.failure !== null) {
    return `We could not read this page. ${page.url}`;
  }
  if (page.truncated) {
    return `Part of this page was too long to read. ${page.url}`;
  }
  return null;
}

/** Returns the skipped-by-cap sentence, or null when nothing was skipped. */
function skippedByCapText(count) {
  if (count === 1) {
    return "We did not check 1 page because the site is large.";
  }
  if (count > 1) {
    return `We did not check ${count} pages because the site is large.`;
  }
  return null;
}

/** Returns the skipped-by-robots sentence, or null when nothing was skipped. */
function skippedByRobotsText(count) {
  if (count === 1) {
    return "We did not check 1 page because the robot rule file says no.";
  }
  if (count > 1) {
    return `We did not check ${count} pages because the robot rule file says no.`;
  }
  return null;
}

/** Builds what the tool cannot check: the needs-review groups, the pages it could not read, and the fixed sentences. */
function cannotCheck(site) {
  const items = [];

  const review = [...groupByRule(site, 2).values()];
  review.sort(compareGroups);
  for (const group of review) {
    const text = plainText(group.ruleId, group.message);
    const count = group.occurrences === 1
      ? "1 place needs a person to check it: "
      : `${group.occurrences} places need a person to check them: `;
    items.push(Object.freeze({ text: count + text.whatIsWrong }));
  }

  for (const page of site.pages) {
    const text = pageCannotReadText(page);
    if (text !== null) {
      items.push(Object.freeze({ text }));
    }
  }

  const capText = skippedByCapText(site.pagesSkippedByCap);
  if (capText !== null) {
    items.push(Object.freeze({ text: capText }));
  }
  const robotsText = skippedByRobotsText(site.pagesSkippedByRobots);
  if (robotsText !== null) {
    items.push(Object.freeze({ text: robotsText }));
  }

  for (const sentence of [
    "Colors and contrast: we cannot see the page, so a person must check each text color against its background.",
    "Keyboard use: we cannot send key presses, so a person must tab through each page.",
    "Focus and motion: a browser is needed to see where the focus goes and how things move.",
    "Video and audio: a person must check the captions and the transcripts.",
  ]) {
    items.push(Object.freeze({ text: sentence }));
  }

  return items;
}

/** Groups the findings of one status by rule id, over the pages and the site findings, in first-seen order. */
function groupByRule(site, status) {
  const groups = new Map();
  for (const finding of [...site.pages.flatMap((page) => page.findings), ...site.siteFindings]) {
    if (finding.status !== status) {
      continue;
    }
    const group = groups.get(finding.ruleId);
    if (group !== undefined) {
      group.add(finding);
      continue;
    }
    groups.set(finding.ruleId, {
      ruleId: finding.ruleId,
      message: finding.message,
      impact: finding.impact,
      occurrences: 1,
      add(added) {
        this.occurrences++;
        if (added.impact > this.impact) {
          this.impact = added.impact;
        }
      },
      score() {
        return (weight(this.impact) * this.occurrences) / plainText(this.ruleId, this.message).ease;
      },
    });
  }
  return groups;
}

/** Orders the groups by score, highest first, then by rule id. */
function compareGroups(left, right) {
  const byScore = right.score() - left.score();
  if (byScore !== 0) {
    return byScore;
  }
  return left.ruleId < right.ruleId ? -1 : left.ruleId > right.ruleId ? 1 : 0;
}

/** The weight of an impact in the score. */
function weight(impact) {
  switch (impact) {
    case 4:
      return 4;
    case 3:
      return 3;
    case 2:
      return 2;
    default:
      return 1;
  }
}

/** The level name the report prints, the same words the .NET enum prints. */
function levelName(level) {
  if (level === 2) {
    return "AA";
  }
  return level === 1 ? "A" : "None";
}

/** Counts every failed finding on the site. */
function failedCount(site) {
  let total = 0;
  for (const entry of IMPACTS) {
    total += failedWithImpact(site, entry.impact);
  }
  return total;
}

/** Counts the failed findings of one impact. */
function failedWithImpact(site, impact) {
  const counts = site.failedByImpact;
  if (counts === null || typeof counts !== "object") {
    throw new TypeError("A report needs the failed counts by impact.");
  }
  switch (impact) {
    case 4:
      return counts.critical;
    case 3:
      return counts.serious;
    case 2:
      return counts.moderate;
    default:
      return counts.minor;
  }
}

/** Writes the page count in words a person reads. */
function pageWord(pages) {
  if (!Number.isInteger(pages) || pages < 0) {
    throw new TypeError("A report needs how many pages were audited.");
  }
  return pages === 1 ? "1 page" : `${pages} pages`;
}

/** Collapses every whitespace run of a text to one space and trims the ends. */
function condense(text) {
  if (typeof text !== "string") {
    throw new TypeError("A place in the report needs text.");
  }
  return text.replace(/\s+/g, " ").trim();
}

/** Decodes the entities escapeHtml writes, so a snippet reads as the page wrote it. */
function decodeHtml(value) {
  return value
    .replaceAll("&lt;", "<")
    .replaceAll("&gt;", ">")
    .replaceAll("&quot;", "\"")
    .replaceAll("&#39;", "'")
    .replaceAll("&amp;", "&");
}

/** Writes a count of places in words a person reads. */
function places(count) {
  return count === 1 ? "1 place" : `${count} places`;
}

/** Writes the one line that lists the pages with no findings. */
function cleanPagesLine(report) {
  return `${CLEAN_PAGES_PREFIX}${report.cleanPages.join(", ")}.`;
}

/** Escapes the Markdown characters a snippet or a page URL can carry. */
function escapeMarkdown(text) {
  if (typeof text !== "string") {
    throw new TypeError("The Markdown report needs text to write.");
  }
  return text.replace(/[\\*_[\]<>|]/g, (character) => `\\${character}`);
}

/** Writes the verdict section of the HTML report. */
function htmlVerdict(lines, report) {
  lines.push("<h2>What we found</h2>");
  lines.push(`<p>${escapeHtml(report.verdict)}</p>`);
}

/** Writes the impact counts section of the HTML report. */
function htmlCounts(lines, report) {
  lines.push("<h2>How much it matters</h2>");
  lines.push("<ul>");
  for (const count of report.counts) {
    lines.push(`<li>${escapeHtml(count.word)}: ${count.count}</li>`);
  }
  lines.push("</ul>");
}

/** Writes the top fixes section of the HTML report, or nothing when there are none. */
function htmlTopFixes(lines, report) {
  if (report.topFixes.length === 0) {
    return;
  }
  lines.push("<h2>Fix these first</h2>");
  lines.push("<ol>");
  for (const fix of report.topFixes) {
    lines.push(`<li><strong>${escapeHtml(fix.whatIsWrong)}</strong> ${places(fix.occurrences)}. ${escapeHtml(fix.howToFix)}</li>`);
  }
  lines.push("</ol>");
}

/** Writes one page of the HTML report, including its findings or its needs-review-only line. */
function htmlPage(lines, page) {
  lines.push(`<h3>${escapeHtml(page.url)}</h3>`);
  if (page.items.length === 0) {
    lines.push(`<p>${escapeHtml(NEEDS_REVIEW_ONLY_PAGE)}</p>`);
    return;
  }
  lines.push("<ul>");
  for (const entry of page.items) {
    lines.push("<li>");
    lines.push(`<p>${escapeHtml(entry.whatIsWrong)}</p>`);
    lines.push(`<p>${escapeHtml(entry.where)}</p>`);
    lines.push(`<p>${escapeHtml(WHO_LABEL + entry.whoItAffects)}</p>`);
    lines.push(`<p>${escapeHtml(HOW_TO_FIX_LABEL + entry.howToFix)}</p>`);
    lines.push(`<p class="dev">${escapeHtml(DEVELOPER_LABEL + entry.developerLine)}</p>`);
    lines.push("</li>");
  }
  lines.push("</ul>");
}

/** Writes every page section of the HTML report, or nothing when there are no pages. */
function htmlPages(lines, report) {
  if (report.pages.length === 0) {
    return;
  }
  lines.push("<h2>Page by page</h2>");
  for (const page of report.pages) {
    htmlPage(lines, page);
  }
}

/** Writes the clean pages section of the HTML report, or nothing when there are none. */
function htmlCleanPages(lines, report) {
  if (report.cleanPages.length === 0) {
    return;
  }
  lines.push("<h2>Pages with no problems</h2>");
  lines.push(`<p>${escapeHtml(cleanPagesLine(report))}</p>`);
}

/** Writes the cannot-check section of the HTML report, or nothing when there are none. */
function htmlCannotCheck(lines, report) {
  if (report.cannotCheck.length === 0) {
    return;
  }
  lines.push("<h2>What this tool cannot check</h2>");
  lines.push("<ul>");
  for (const item of report.cannotCheck) {
    lines.push(`<li>${escapeHtml(item.text)}</li>`);
  }
  lines.push("</ul>");
}

/** Renders the report as a self-contained, accessible HTML document. */
export function renderReportHtml(report) {
  if (report === null || typeof report !== "object") {
    throw new TypeError("The HTML report needs the report content.");
  }

  const html = [];
  const line = (text) => html.push(text);
  line("<!DOCTYPE html>");
  line("<html lang=\"en\">");
  line("<head>");
  line("<meta charset=\"utf-8\">");
  line("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
  line(`<title>${escapeHtml(`${REPORT_TITLE} for ${report.siteUrl}`)}</title>`);
  line("<style>");
  line("body{font-family:system-ui,-apple-system,\"Segoe UI\",Arial,sans-serif;color:#1a1a1a;background:#ffffff;line-height:1.6;margin:0;padding:1.5rem}");
  line("header,main,footer{max-width:52rem;margin:0 auto}");
  line("h1,h2,h3{line-height:1.3;margin:1.5rem 0 0.5rem}");
  line("p,li{margin:0 0 0.75rem}");
  line("li{margin-bottom:1.25rem}");
  line("a{color:#0645ad;text-decoration:underline}");
  line(".skip-link{display:inline-block;background:#1a1a1a;color:#ffffff;padding:0.5rem 1rem}");
  line(".dev{font-size:0.9rem}");
  line("ul,ol{padding-left:1.5rem}");
  line("</style>");
  line("</head>");
  line("<body>");
  line("<a class=\"skip-link\" href=\"#main\">Skip to the report</a>");
  line("<header>");
  line(`<h1>${escapeHtml(REPORT_TITLE)}</h1>`);
  line(`<p>Site: ${escapeHtml(report.siteUrl)}</p>`);
  line(`<p>Checked on ${report.generatedOn}.</p>`);
  line("</header>");
  line("<main id=\"main\">");

  htmlVerdict(html, report);
  htmlCounts(html, report);
  htmlTopFixes(html, report);
  htmlPages(html, report);
  htmlCleanPages(html, report);
  htmlCannotCheck(html, report);

  line("</main>");
  line("<footer>");
  line(`<p>${escapeHtml(REPORT_FOOTER)}</p>`);
  line("</footer>");
  line("</body>");
  line("</html>");
  return `${html.join("\n")}\n`;
}

/** Writes the counts section of the Markdown report. */
function markdownCounts(lines, report) {
  lines.push("## How much it matters");
  lines.push("");
  for (const count of report.counts) {
    lines.push(`- ${escapeMarkdown(count.word)}: ${count.count}`);
  }
  lines.push("");
}

/** Writes the top fixes section of the Markdown report, or nothing when there are none. */
function markdownTopFixes(lines, report) {
  if (report.topFixes.length === 0) {
    return;
  }
  lines.push("## Fix these first");
  lines.push("");
  report.topFixes.forEach((fix, index) => {
    lines.push(`${index + 1}. **${escapeMarkdown(fix.whatIsWrong)}** ${places(fix.occurrences)}. ${escapeMarkdown(fix.howToFix)}`);
  });
  lines.push("");
}

/** Writes one page of the Markdown report, including its findings or its needs-review-only line. */
function markdownPage(lines, page) {
  lines.push(`### ${escapeMarkdown(page.url)}`);
  lines.push("");
  if (page.items.length === 0) {
    lines.push(escapeMarkdown(NEEDS_REVIEW_ONLY_PAGE));
    lines.push("");
    return;
  }
  for (const entry of page.items) {
    lines.push(`- ${escapeMarkdown(entry.whatIsWrong)}`);
    lines.push(`  ${escapeMarkdown(entry.where)}`);
    lines.push(`  ${escapeMarkdown(WHO_LABEL + entry.whoItAffects)}`);
    lines.push(`  ${escapeMarkdown(HOW_TO_FIX_LABEL + entry.howToFix)}`);
    lines.push(`  ${escapeMarkdown(DEVELOPER_LABEL + entry.developerLine)}`);
    lines.push("");
  }
}

/** Writes every page section of the Markdown report, or nothing when there are no pages. */
function markdownPages(lines, report) {
  if (report.pages.length === 0) {
    return;
  }
  lines.push("## Page by page");
  lines.push("");
  for (const page of report.pages) {
    markdownPage(lines, page);
  }
}

/** Writes the clean pages section of the Markdown report, or nothing when there are none. */
function markdownCleanPages(lines, report) {
  if (report.cleanPages.length === 0) {
    return;
  }
  lines.push("## Pages with no problems");
  lines.push("");
  lines.push(escapeMarkdown(cleanPagesLine(report)));
  lines.push("");
}

/** Writes the cannot-check section of the Markdown report, or nothing when there are none. */
function markdownCannotCheck(lines, report) {
  if (report.cannotCheck.length === 0) {
    return;
  }
  lines.push("## What this tool cannot check");
  lines.push("");
  for (const item of report.cannotCheck) {
    lines.push(`- ${escapeMarkdown(item.text)}`);
  }
}

/** Renders the report as Markdown. */
export function renderReportMarkdown(report) {
  if (report === null || typeof report !== "object") {
    throw new TypeError("The Markdown report needs the report content.");
  }

  const lines = [];
  const line = (text) => lines.push(text);
  line(`# ${REPORT_TITLE}`);
  line("");
  line(`Site: ${escapeMarkdown(report.siteUrl)}`);
  line(`Checked on: ${report.generatedOn}`);
  line("");

  line("## What we found");
  line("");
  line(escapeMarkdown(report.verdict));
  line("");

  markdownCounts(lines, report);
  markdownTopFixes(lines, report);
  markdownPages(lines, report);
  markdownCleanPages(lines, report);
  markdownCannotCheck(lines, report);

  return `${lines.join("\n")}\n`;
}

/** Writes the counts section of the plain-text report. */
function textCounts(lines, report) {
  lines.push("HOW MUCH IT MATTERS");
  lines.push("-------------------");
  for (const count of report.counts) {
    lines.push(`${count.word}: ${count.count}`);
  }
  lines.push("");
}

/** Writes the top fixes section of the plain-text report, or nothing when there are none. */
function textTopFixes(lines, report) {
  if (report.topFixes.length === 0) {
    return;
  }
  lines.push("FIX THESE FIRST");
  lines.push("---------------");
  report.topFixes.forEach((fix, index) => {
    lines.push(`${index + 1}. ${fix.whatIsWrong} ${places(fix.occurrences)}.`);
    lines.push(`   ${fix.howToFix}`);
  });
  lines.push("");
}

/** Writes one page of the plain-text report, including its findings or its needs-review-only line. */
function textPage(lines, page) {
  lines.push(page.url);
  if (page.items.length === 0) {
    lines.push(`  ${NEEDS_REVIEW_ONLY_PAGE}`);
    lines.push("");
    return;
  }
  for (const entry of page.items) {
    lines.push(`- ${entry.whatIsWrong}`);
    lines.push(`  ${entry.where}`);
    lines.push(`  ${WHO_LABEL}${entry.whoItAffects}`);
    lines.push(`  ${HOW_TO_FIX_LABEL}${entry.howToFix}`);
    lines.push(`  ${DEVELOPER_LABEL}${entry.developerLine}`);
  }
  lines.push("");
}

/** Writes every page section of the plain-text report, or nothing when there are no pages. */
function textPages(lines, report) {
  if (report.pages.length === 0) {
    return;
  }
  lines.push("PAGE BY PAGE");
  lines.push("------------");
  for (const page of report.pages) {
    textPage(lines, page);
  }
}

/** Writes the clean pages section of the plain-text report, or nothing when there are none. */
function textCleanPages(lines, report) {
  if (report.cleanPages.length === 0) {
    return;
  }
  lines.push("PAGES WITH NO PROBLEMS");
  lines.push("----------------------");
  lines.push(cleanPagesLine(report));
  lines.push("");
}

/** Writes the cannot-check section of the plain-text report, or nothing when there are none. */
function textCannotCheck(lines, report) {
  if (report.cannotCheck.length === 0) {
    return;
  }
  lines.push("WHAT THIS TOOL CANNOT CHECK");
  lines.push("---------------------------");
  for (const item of report.cannotCheck) {
    lines.push(`- ${item.text}`);
  }
}

/** Renders the report as plain text, for a terminal or an email. */
export function renderReportText(report) {
  if (report === null || typeof report !== "object") {
    throw new TypeError("The text report needs the report content.");
  }

  const lines = [];
  const line = (text) => lines.push(text);
  line(REPORT_TITLE.toUpperCase());
  line("====================");
  line(`Site: ${report.siteUrl}`);
  line(`Checked on: ${report.generatedOn}`);
  line("");

  line("WHAT WE FOUND");
  line("-------------");
  line(report.verdict);
  line("");

  textCounts(lines, report);
  textTopFixes(lines, report);
  textPages(lines, report);
  textCleanPages(lines, report);
  textCannotCheck(lines, report);

  return `${lines.join("\n")}\n`;
}
