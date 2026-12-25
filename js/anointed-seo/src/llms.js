// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";
import { isAbsoluteHttpUrl as isAbsoluteUrl } from "./url.js";

const URL_PATTERN = /^https?:\/\//i;

/**
 * One page or document linked from an llms.txt file: link text, absolute URL, an optional one line description and,
 * for /llms-full.txt, the page content.
 */
export class LlmsLink {
  /**
   * @param {string} name The link text.
   * @param {string} url The absolute page URL.
   * @param {string} [description] A one line description, rendered after a colon.
   * @param {string} [content] Page text, used only by /llms-full.txt.
   */
  constructor(name, url, description, content) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A link needs a name.");
    }
    if (typeof url !== "string" || url.trim() === "") {
      throw new TypeError("A link needs a URL.");
    }
    this.name = name.trim();
    this.url = url.trim();
    this.description = typeof description === "string" && description.trim() !== "" ? description.trim() : null;
    this.content = typeof content === "string" && content.trim() !== "" ? content.trim() : null;
  }
}

/** One H2 section of an llms.txt file: a title, optional details and the links it lists. */
export class LlmsSection {
  /**
   * @param {string} title The section heading.
   * @param {string} [details] Details, rendered as a paragraph under the heading.
   */
  constructor(title, details) {
    if (typeof title !== "string" || title.trim() === "") {
      throw new TypeError("A section needs a title.");
    }
    this.title = title.trim();
    this.details = typeof details === "string" && details.trim() !== "" ? details : null;
    this.links = [];
  }

  /**
   * Adds one link.
   * @param {LlmsLink|string} link A LlmsLink, or the link text.
   * @param {string} [url] The URL, when a link text is passed.
   * @param {string} [description] The description, when a link text is passed.
   * @returns {LlmsSection} This section, so calls chain.
   */
  add(link, url, description) {
    const entry = typeof link === "string" ? new LlmsLink(link, url, description) : link;
    if (!(entry instanceof LlmsLink)) {
      throw new TypeError("add() takes a LlmsLink or a name and URL.");
    }
    this.links.push(entry);
    return this;
  }
}

/**
 * One site model, rendered by buildLlmsTxt, buildLlmsFullTxt and buildLlmsJson. The shape follows
 * https://llmstxt.org/: one H1 title, an optional blockquote summary, optional details and H2 sections of links.
 */
export class LlmsSiteModel {
  /**
   * @param {string} title The site title, rendered as an H1.
   * @param {string} [summary] The summary, rendered as a blockquote.
   * @param {string} [details] Details, rendered as paragraphs after the summary.
   */
  constructor(title, summary, details) {
    if (typeof title !== "string" || title.trim() === "") {
      throw new TypeError("An llms.txt model needs a title.");
    }
    this.title = title.trim();
    this.summary = typeof summary === "string" && summary.trim() !== "" ? summary.trim() : null;
    this.details = typeof details === "string" && details.trim() !== "" ? details : null;
    this.fullTextUrl = null;
    this.sections = [];
  }

  /**
   * Adds a section.
   * @param {string} title The section heading.
   * @param {string} [details] Details, rendered as a paragraph under the heading.
   * @returns {LlmsSection} The new section, so links can be added to it.
   */
  addSection(title, details) {
    const section = new LlmsSection(title, details);
    this.sections.push(section);
    return section;
  }
}

function inline(value) {
  return String(value).replace(/\s+/g, " ").trim();
}

function block(value) {
  return String(value)
    .replace(/\r\n?/g, "\n")
    .split("\n")
    .map((line) => line.replace(/\s+$/, ""))
    .join("\n")
    .trim();
}

function indent(value) {
  return block(value)
    .split("\n")
    .map((line) => (line.length === 0 ? "" : `    ${line}`))
    .join("\n");
}

function escapeLinkText(value) {
  return value.replace(/\\/g, "\\\\").replace(/\[/g, "\\[").replace(/\]/g, "\\]");
}

function urlForMarkdown(value) {
  return /[\s()]/.test(value) ? `<${value}>` : value;
}

function linkLine(link) {
  let line = `- [${escapeLinkText(inline(link.name))}](${urlForMarkdown(link.url)})`;
  if (link.description !== null) {
    line += `: ${inline(link.description)}`;
  }
  return `${line}\n`;
}

function header(model, lines) {
  lines.push(`# ${inline(model.title)}\n`);
  if (model.summary !== null) {
    lines.push(`\n> ${inline(model.summary)}\n`);
  }
  if (model.details !== null) {
    lines.push(`\n${block(model.details)}\n`);
  }
}

function sectionHeadings(model, lines) {
  for (const section of model.sections) {
    lines.push(`\n## ${inline(section.title)}\n`);
    if (section.details !== null) {
      lines.push(`\n${block(section.details)}\n`);
    }
  }
}

/**
 * Renders the concise /llms.txt in the llmstxt.org shape: H1 title, blockquote summary, optional details, H2
 * sections and `- [name](url): description` lines. When fullTextUrl is set it links to /llms-full.txt.
 * @param {LlmsSiteModel} model
 * @returns {string}
 */
export function buildLlmsTxt(model) {
  if (!(model instanceof LlmsSiteModel)) {
    throw new TypeError("buildLlmsTxt() takes a LlmsSiteModel.");
  }
  const lines = [];
  header(model, lines);
  if (model.fullTextUrl !== null) {
    lines.push(`\nFull text: [llms-full.txt](${urlForMarkdown(model.fullTextUrl)})\n`);
  }
  sectionHeadings(model, lines);
  for (const section of model.sections) {
    for (const link of section.links) {
      lines.push(linkLine(link));
    }
  }
  return lines.join("");
}

/**
 * Renders /llms-full.txt: the same header and sections, but every link and its page text, so an agent can read the
 * whole site from one file.
 * @param {LlmsSiteModel} model
 * @returns {string}
 */
export function buildLlmsFullTxt(model) {
  if (!(model instanceof LlmsSiteModel)) {
    throw new TypeError("buildLlmsFullTxt() takes a LlmsSiteModel.");
  }
  const lines = [];
  header(model, lines);
  for (const section of model.sections) {
    lines.push(`\n## ${inline(section.title)}\n`);
    if (section.details !== null) {
      lines.push(`\n${block(section.details)}\n`);
    }
    for (const link of section.links) {
      lines.push(linkLine(link));
      if (link.content !== null) {
        lines.push(`\n${indent(link.content)}\n`);
      }
    }
  }
  return lines.join("");
}

/**
 * Renders /llms.json, the machine-readable form of the same model.
 * @param {LlmsSiteModel} model
 * @returns {string}
 */
export function buildLlmsJson(model) {
  if (!(model instanceof LlmsSiteModel)) {
    throw new TypeError("buildLlmsJson() takes a LlmsSiteModel.");
  }
  const json = { title: inline(model.title) };
  if (model.summary !== null) {
    json.summary = inline(model.summary);
  }
  if (model.details !== null) {
    json.details = block(model.details);
  }
  if (model.fullTextUrl !== null) {
    json.fullTextUrl = model.fullTextUrl;
  }
  json.sections = model.sections.map((section) => {
    const entry = { title: inline(section.title) };
    if (section.details !== null) {
      entry.details = block(section.details);
    }
    entry.links = section.links.map((link) => {
      const target = { name: inline(link.name), url: link.url };
      if (link.description !== null) {
        target.description = inline(link.description);
      }
      return target;
    });
    return entry;
  });
  return JSON.stringify(json);
}

/** Reports an invalid full text URL, when there is one. */
function addFullTextFinding(model, report) {
  if (model.fullTextUrl !== null && !URL_PATTERN.test(model.fullTextUrl)) {
    report.add(new SeoFinding("llms.full-text.url", SeoSeverity.Error, `The full text URL "${model.fullTextUrl}" is not an absolute http(s) URL.`));
  }
}

/** Reports a missing summary blockquote. */
function addSummaryFinding(model, report) {
  if (model.summary === null) {
    report.add(new SeoFinding("llms.summary.missing", SeoSeverity.Info, "The model has no summary blockquote; llmstxt.org recommends one."));
  }
}

/** Reports a model with no sections. */
function addEmptySectionsFinding(model, report) {
  if (model.sections.length === 0) {
    report.add(new SeoFinding("llms.sections.empty", SeoSeverity.Warning, "The model has no sections, so llms.txt would list no pages."));
  }
}

/** Validates every link in every section and returns the number of links seen. */
function validateLinks(model, report) {
  let linkCount = 0;
  for (const section of model.sections) {
    if (section.links.length === 0) {
      report.add(new SeoFinding("llms.section.empty", SeoSeverity.Warning, `Section "${section.title}" lists no links.`, section.title));
    }
    for (const link of section.links) {
      linkCount += 1;
      if (!isAbsoluteUrl(link.url)) {
        report.add(new SeoFinding("llms.link.url", SeoSeverity.Error, `Link "${link.name}" points at "${link.url}", which is not an absolute http(s) URL.`, link.url));
      }
      if (link.description === null) {
        report.add(new SeoFinding("llms.link.description", SeoSeverity.Info, `Link "${link.name}" has no description.`, link.url));
      }
    }
  }
  return linkCount;
}

/**
 * Validates a site model: the full text and every link URL must be absolute, sections should list links and a model
 * with no links has nothing for an agent to read. The title is required by the LlmsSiteModel constructor.
 * @param {LlmsSiteModel} model
 * @returns {SeoReport}
 */
export function validateLlms(model) {
  if (!(model instanceof LlmsSiteModel)) {
    throw new TypeError("validateLlms() takes a LlmsSiteModel.");
  }
  const report = new SeoReport();

  addFullTextFinding(model, report);
  addSummaryFinding(model, report);
  addEmptySectionsFinding(model, report);

  const linkCount = validateLinks(model, report);

  if (linkCount === 0 && model.sections.length > 0) {
    report.add(new SeoFinding("llms.links.empty", SeoSeverity.Warning, "The model lists no pages at all."));
  }
  return report;
}
