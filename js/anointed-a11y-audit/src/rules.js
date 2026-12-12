// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The native rules, one for one with the .NET rules of AnointedAutomation.A11yAudit: the same ids, the same WCAG
 * criteria, the same impacts and the same help text, so a finding reads the same whichever stack wrote it.
 */

import { A11yFinding, A11yImpact, A11yLevel, A11yRule, A11ySource, A11yStatus } from "./model.js";

const LABELLED_INPUT_TYPES = new Set([
  "text", "search", "email", "url", "tel", "password", "number", "date", "datetime-local", "month", "week", "time",
  "color", "range", "file",
]);

const PERSONAL_WORDS = ["name", "email", "phone", "tel", "address"];
const HELP_WORDS = ["help", "contact", "support", "faq"];

/** Builds a rule. */
function rule(id, criteria, level, impact, help, helpUrl) {
  return new A11yRule(id, criteria, level, impact, help, helpUrl);
}

/** Turns a rule, a status and one element into a finding. */
function finding(ruleValue, status, context, element, message) {
  const snippet = element.startTagSource.length > 0 ? element.startTagSource : `<${element.tagName}>`;
  return new A11yFinding(ruleValue.id, status, ruleValue.impact, context.pageUrl, element.path, snippet, message,
    element.line, element.column, A11ySource.Native);
}

/** Tells whether an element or an ancestor is hidden from everyone. */
function isHidden(element) {
  let current = element;
  while (current !== null) {
    if (current.hasAttribute("hidden")) {
      return true;
    }
    const ariaHidden = current.getAttribute("aria-hidden");
    if (ariaHidden !== null && ariaHidden.trim().toLowerCase() === "true") {
      return true;
    }
    const style = current.getAttribute("style");
    if (style !== null) {
      const normalized = style.replaceAll(" ", "").toLowerCase();
      if (normalized.includes("display:none") || normalized.includes("visibility:hidden")) {
        return true;
      }
    }
    current = current.parent;
  }
  return false;
}

/** Every visible element of one tag, in document order. */
function elements(document, tagName) {
  return document.allElements.filter((element) => element.tagName === tagName && !isHidden(element));
}

/** The text of the elements an aria-labelledby names. */
function labelledByText(document, labelledBy) {
  if (labelledBy === null || labelledBy.trim() === "") {
    return "";
  }
  return labelledBy
    .split(/[\s]+/)
    .filter((id) => id.length > 0)
    .map((id) => document.getElementById(id))
    .filter((element) => element !== null)
    .map((element) => element.textContent())
    .filter((text) => text.length > 0)
    .join(" ");
}

/** The accessible name of an element, from aria-labelledby, aria-label, its text, a nested img alt or its title. */
function accessibleName(document, element) {
  const labelledBy = labelledByText(document, element.getAttribute("aria-labelledby"));
  if (labelledBy.length > 0) {
    return labelledBy;
  }
  const ariaLabel = element.getAttribute("aria-label");
  if (ariaLabel !== null && ariaLabel.trim().length > 0) {
    return ariaLabel.trim();
  }
  const text = element.textContent();
  if (text.length > 0) {
    return text;
  }
  for (const child of element.children) {
    if (child.tagName === "img") {
      const alt = child.getAttribute("alt");
      if (alt !== null && alt.trim().length > 0) {
        return alt.trim();
      }
    }
  }
  const title = element.getAttribute("title");
  return title === null ? "" : title.trim();
}

/** Tells whether a control needs a label. */
function needsLabel(element) {
  if (element.tagName === "select" || element.tagName === "textarea") {
    return true;
  }
  if (element.tagName !== "input") {
    return false;
  }
  const type = element.getAttribute("type");
  return type === null || LABELLED_INPUT_TYPES.has(type.trim().toLowerCase());
}

/** Tells whether a control has a label: label[for], a wrapping label, aria-label, aria-labelledby or a title. */
function hasLabel(document, control) {
  const ariaLabel = control.getAttribute("aria-label");
  if (ariaLabel !== null && ariaLabel.trim().length > 0) {
    return true;
  }
  if (labelledByText(document, control.getAttribute("aria-labelledby")).length > 0) {
    return true;
  }
  const title = control.getAttribute("title");
  if (title !== null && title.trim().length > 0) {
    return true;
  }
  for (let parent = control.parent; parent !== null; parent = parent.parent) {
    if (parent.tagName === "label") {
      return true;
    }
  }
  const id = control.getAttribute("id");
  if (id === null || id.length === 0) {
    return false;
  }
  return document.allElements.some((element) => element.tagName === "label" && (element.getAttribute("for") ?? "").trim() === id);
}

/** The heading level of an h1 to h6, or 0. */
function headingLevel(element) {
  if (!/^h[1-6]$/.test(element.tagName)) {
    return 0;
  }
  return Number(element.tagName[1]);
}

/** Tells whether the page has a skip link to a real in-page target before any other link. */
function hasSkipLink(document) {
  for (const element of document.allElements) {
    if (element.tagName !== "a") {
      continue;
    }
    const href = element.getAttribute("href");
    if (href === null) {
      continue;
    }
    const target = href.trim();
    if (target.length < 2 || !target.startsWith("#")) {
      return false;
    }
    if (document.getElementById(target.slice(1)) !== null) {
      return true;
    }
  }
  return false;
}

/** One page rule: its metadata and the check over one parsed page. */
class PageRule {
  /**
   * @param {A11yRule} metadata The rule metadata.
   * @param {(document: object, context: {pageUrl: string, truncated: boolean}) => import("./model.js").A11yFinding[]} check
   * The check.
   */
  constructor(metadata, check) {
    this.rule = metadata;
    this.check = check;
  }

  /**
   * Evaluates the rule on one page.
   * @param {object} document The parsed page.
   * @param {{pageUrl: string, truncated: boolean}} context The page URL and truncation flag.
   * @returns {import("./model.js").A11yFinding[]} The findings, in document order.
   */
  evaluate(document, context) {
    return this.check(document, context);
  }
}

/** Builds a page rule. */
function pageRule(metadata, check) {
  return new PageRule(metadata, check);
}

const imgAlt = rule("img-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Critical,
  "Describe the image in its alt text, or use alt=\"\" when it is decoration.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const inputImageAlt = rule("input-image-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Critical,
  "Give the image button an alt text that says what the button does.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const svgName = rule("svg-name", ["1.1.1"], A11yLevel.A, A11yImpact.Serious,
  "Give the image a <title> element or an aria-label, so a screen reader can read it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const frameTitle = rule("frame-title", ["4.1.2"], A11yLevel.A, A11yImpact.Serious,
  "Give the iframe a title attribute that names what it shows.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const buttonName = rule("button-name", ["4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Put text inside the button, or give it an aria-label.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const linkName = rule("link-name", ["2.4.4", "4.1.2"], A11yLevel.A, A11yImpact.Serious,
  "Put text inside the link, or give it an aria-label, and give an image link alt text.",
  "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context");

const formControlLabel = rule("form-control-label", ["1.3.1", "3.3.2", "4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Give the field a <label for> that names it, or an aria-label.",
  "https://www.w3.org/WAI/WCAG22/Understanding/labels-or-instructions");

const htmlLang = rule("html-lang", ["3.1.1"], A11yLevel.A, A11yImpact.Serious,
  "Set the page language, for example <html lang=\"en\">.",
  "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page");

const pageTitle = rule("page-title", ["2.4.2"], A11yLevel.A, A11yImpact.Serious,
  "Give the page a <title> that names it, for example <title>Contact us</title>.",
  "https://www.w3.org/WAI/WCAG22/Understanding/page-titled");

const headingOrder = rule("heading-order", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Do not skip a heading level; a page that goes from h2 to h4 should use h3.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const emptyHeading = rule("empty-heading", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Remove the empty heading, or put text in it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const landmarkMain = rule("landmark-main", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Wrap the page content in a <main> element, once per page.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const duplicateId = rule("duplicate-id", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Give every id a unique value, because labels and skip links point at one element.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const tableHeaderScope = rule("table-header-scope", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Add scope=\"col\" or scope=\"row\" to every <th>, so a screen reader can read the table.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const bypassBlocks = rule("bypass-blocks", ["2.4.1"], A11yLevel.A, A11yImpact.Serious,
  "Add a skip link as the first link on the page, for example <a href=\"#main\">Skip to content</a>, and give the target an id.",
  "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks");

const targetSize = rule("target-size", ["2.5.8"], A11yLevel.AA, A11yImpact.Serious,
  "Make every link and button at least 24 by 24 CSS pixels, with space around it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum");

const redundantEntry = rule("redundant-entry", ["3.3.7"], A11yLevel.A, A11yImpact.Moderate,
  "Add an autocomplete token to fields that ask for a name, email, phone or address, so the browser fills them in.",
  "https://www.w3.org/WAI/WCAG22/Understanding/redundant-entry");

const accessibleAuthentication = rule("accessible-authentication", ["3.3.8"], A11yLevel.AA, A11yImpact.Serious,
  "Let the browser fill in the password: use autocomplete=\"current-password\" or \"new-password\".",
  "https://www.w3.org/WAI/WCAG22/Understanding/accessible-authentication-minimum");

const consistentHelp = rule("consistent-help", ["3.2.6"], A11yLevel.A, A11yImpact.Moderate,
  "Put the help or contact link in the same place, in the same order, on every page.",
  "https://www.w3.org/WAI/WCAG22/Understanding/consistent-help");

/** Tells whether a lang value looks like a language tag. */
function isLanguageTag(value) {
  const trimmed = value.trim();
  if (trimmed.length < 2) {
    return false;
  }
  const parts = trimmed.split("-");
  for (const part of parts) {
    if (part.length < 1 || part.length > 8 || !/^[A-Za-z0-9]+$/.test(part)) {
      return false;
    }
  }
  return parts[0].length === 2 || parts[0].length === 3;
}

/** Every page rule of the kit, in the order the engine runs it. */
export const pageRules = Object.freeze([
  pageRule(imgAlt, (document, context) => elements(document, "img")
    .filter((image) => !image.hasAttribute("alt"))
    .map((image) => {
      const src = image.getAttribute("src");
      const named = src === null || src.trim() === "" ? "" : ` (${src.trim().slice(0, 80)})`;
      return finding(imgAlt, A11yStatus.Failed, context, image,
        `This image has no alt text${named}. Screen readers announce the file name or nothing at all.`);
    })),

  pageRule(inputImageAlt, (document, context) => elements(document, "input")
    .filter((input) => (input.getAttribute("type") ?? "").trim().toLowerCase() === "image")
    .filter((input) => !input.hasAttribute("alt") && !input.hasAttribute("aria-label") && !input.hasAttribute("aria-labelledby"))
    .map((input) => finding(inputImageAlt, A11yStatus.Failed, context, input,
      "This image button has no alt text, so it has no name. Add alt text that says what the button does."))),

  pageRule(svgName, (document, context) => elements(document, "svg")
    .filter((svg) => (svg.getAttribute("role") ?? "").trim().toLowerCase() === "img")
    .filter((svg) => !svg.hasAttribute("aria-label") && !svg.hasAttribute("aria-labelledby"))
    .filter((svg) => !svg.children.some((child) => child.tagName === "title"))
    .map((svg) => finding(svgName, A11yStatus.Failed, context, svg,
      "This image SVG has no name. Add a <title> element or an aria-label that says what it shows."))),

  pageRule(frameTitle, (document, context) => elements(document, "iframe")
    .filter((frame) => (frame.getAttribute("title") ?? "").trim() === "")
    .map((frame) => finding(frameTitle, A11yStatus.Failed, context, frame,
      "This frame has no title, so a screen reader cannot say what it is. Add a title attribute."))),

  pageRule(buttonName, (document, context) => elements(document, "button")
    .filter((button) => accessibleName(document, button).length === 0)
    .map((button) => finding(buttonName, A11yStatus.Failed, context, button,
      "This button has no name, so a screen reader reads \"button\" and nothing else. Add text or an aria-label."))),

  pageRule(linkName, (document, context) => elements(document, "a")
    .filter((link) => link.hasAttribute("href"))
    .filter((link) => accessibleName(document, link).length === 0)
    .map((link) => finding(linkName, A11yStatus.Failed, context, link,
      "This link has no name, so a screen reader cannot say where it goes. Add link text or an aria-label."))),

  pageRule(formControlLabel, (document, context) => document.allElements
    .filter((element) => needsLabel(element) && !isHidden(element) && !hasLabel(document, element))
    .map((element) => finding(formControlLabel, A11yStatus.Failed, context, element,
      "This form field has no label, so a screen reader does not say what to type. Add a <label for> or an aria-label."))),

  pageRule(htmlLang, (document, context) => {
    const html = document.allElements.find((element) => element.tagName === "html") ?? document.root;
    const lang = html.getAttribute("lang");
    if (lang !== null && isLanguageTag(lang)) {
      return [];
    }
    const message = lang === null
      ? "The page does not say which language it is in. Add lang to the <html> element, for example lang=\"en\"."
      : `The lang value "${lang.trim()}" is not a language tag such as "en" or "en-GB".`;
    return [finding(htmlLang, A11yStatus.Failed, context, html, message)];
  }),

  pageRule(pageTitle, (document, context) => {
    const title = document.allElements.find((element) => element.tagName === "title") ?? null;
    if (title !== null && title.textContent().length > 0) {
      return [];
    }
    const message = title === null
      ? "The page has no <title>. Screen readers and browser tabs show nothing for it."
      : "The page has an empty <title>. Screen readers and browser tabs show nothing for it.";
    return [finding(pageTitle, A11yStatus.Failed, context, title ?? document.root, message)];
  }),

  pageRule(headingOrder, (document, context) => {
    const findings = [];
    let previous = 0;
    for (const element of document.allElements) {
      const level = headingLevel(element);
      if (level === 0 || isHidden(element)) {
        continue;
      }
      if (previous > 0 && level > previous + 1) {
        findings.push(finding(headingOrder, A11yStatus.Failed, context, element,
          `This h${level} comes after an h${previous}, so it skips a level. Use h${previous + 1} instead, or move the heading.`));
      }
      previous = level;
    }
    return findings;
  }),

  pageRule(emptyHeading, (document, context) => document.allElements
    .filter((element) => headingLevel(element) !== 0 && !isHidden(element))
    .filter((element) => accessibleName(document, element).length === 0)
    .map((element) => finding(emptyHeading, A11yStatus.Failed, context, element,
      "This heading has no text, so a screen reader announces an empty heading. Remove it or add text."))),

  pageRule(landmarkMain, (document, context) => {
    const hasMain = document.allElements.some((element) => element.tagName === "main"
      || (element.getAttribute("role") ?? "").trim().toLowerCase() === "main");
    if (hasMain) {
      return [];
    }
    const body = document.allElements.find((element) => element.tagName === "body") ?? document.root;
    return [finding(landmarkMain, A11yStatus.Failed, context, body,
      "This page has no main landmark. A screen reader user cannot jump past the menu to the content.")];
  }),

  pageRule(duplicateId, (document, context) => {
    const counts = new Map();
    for (const element of document.allElements) {
      const id = element.getAttribute("id");
      if (id === null || id.trim() === "") {
        continue;
      }
      counts.set(id, (counts.get(id) ?? 0) + 1);
    }
    return document.allElements
      .filter((element) => {
        const id = element.getAttribute("id");
        return id !== null && id.trim() !== "" && (counts.get(id) ?? 0) > 1;
      })
      .map((element) => {
        const id = element.getAttribute("id");
        return finding(duplicateId, A11yStatus.Failed, context, element,
          `The id "${id}" is used ${counts.get(id)} times on this page. A label or a skip link that points at it reaches the first one only.`);
      });
  }),

  pageRule(tableHeaderScope, (document, context) => elements(document, "table")
    .filter((table) => (table.getAttribute("role") ?? "").trim().toLowerCase() !== "presentation")
    .map((table) => {
      const headers = [];
      const stack = [table];
      while (stack.length > 0) {
        const element = stack.pop();
        if (element.tagName === "th") {
          headers.push(element);
        }
        stack.push(...[...element.children].reverse());
      }
      const scoped = headers.some((header) => (header.getAttribute("scope") ?? "").trim().length > 0);
      return headers.length === 0 || scoped
        ? null
        : finding(tableHeaderScope, A11yStatus.Failed, context, table,
          `This table has ${headers.length} header cells and none says what it heads. Add scope="col" or scope="row".`);
    })
    .filter((entry) => entry !== null)),

  pageRule(bypassBlocks, (document, context) => {
    const navigation = document.allElements.find((element) => element.tagName === "nav") ?? null;
    if (navigation === null || hasSkipLink(document)) {
      return [];
    }
    return [finding(bypassBlocks, A11yStatus.Failed, context, navigation,
      "This page has a navigation block and no skip link. Keyboard and screen reader users must tab through every menu item on every page.")];
  }),

  pageRule(targetSize, (document, context) => {
    const target = document.allElements.find((element) => (element.tagName === "a" || element.tagName === "button") && !isHidden(element));
    if (target === undefined) {
      return [];
    }
    return [finding(targetSize, A11yStatus.NeedsReview, context, target,
      "Check that every link and button is at least 24 by 24 CSS pixels. HTML alone cannot measure the size.")];
  }),

  pageRule(redundantEntry, (document, context) => elements(document, "input")
    .filter((input) => (input.getAttribute("autocomplete") ?? "").trim() === "")
    .filter((input) => {
      const name = (input.getAttribute("name") ?? "").toLowerCase();
      const id = (input.getAttribute("id") ?? "").toLowerCase();
      return PERSONAL_WORDS.some((word) => name.includes(word) || id.includes(word));
    })
    .map((input) => finding(redundantEntry, A11yStatus.NeedsReview, context, input,
      "This field asks for a personal detail and has no autocomplete token. Check whether a person must type it again, and add autocomplete such as \"name\" or \"email\"."))),

  pageRule(accessibleAuthentication, (document, context) => elements(document, "input")
    .filter((input) => (input.getAttribute("type") ?? "").trim().toLowerCase() === "password")
    .filter((input) => {
      const autocomplete = (input.getAttribute("autocomplete") ?? "").trim();
      return autocomplete === "" || autocomplete.toLowerCase() === "off";
    })
    .map((input) => finding(accessibleAuthentication, A11yStatus.NeedsReview, context, input,
      "This password field has no autocomplete token, so a password manager may not fill it. Use autocomplete=\"current-password\" or \"new-password\"."))),
]);

/** Finds the first link whose text names help, contact, support or an FAQ. */
function findHelpLink(document) {
  for (const element of document.allElements) {
    if (element.tagName !== "a" || !element.hasAttribute("href")) {
      continue;
    }
    const aria = element.getAttribute("aria-label");
    const label = `${element.textContent()} ${aria === null ? "" : aria}`.toLowerCase();
    if (HELP_WORDS.some((word) => label.includes(word))) {
      return element;
    }
  }
  return null;
}

/** The site rules, in the order the engine runs them. */
export const siteRules = Object.freeze([
  {
    rule: consistentHelp,
    /**
     * Reports the pages that lack a help link when other pages of the site have one.
     * @param {{context: {pageUrl: string, truncated: boolean}, document: object}[]} pages Every audited page.
     * @returns {import("./model.js").A11yFinding[]} The findings.
     */
    evaluate(pages) {
      const anyHelp = pages.some((page) => findHelpLink(page.document) !== null);
      if (!anyHelp) {
        return [];
      }
      return pages
        .filter((page) => findHelpLink(page.document) === null)
        .map((page) => {
          const target = page.document.allElements.find((element) => element.tagName === "a") ?? page.document.root;
          return finding(consistentHelp, A11yStatus.Failed, page.context, target,
            "Other pages of this site offer a help or contact link and this page does not. Add the same help link in the same place.");
        });
    },
  },
]);
