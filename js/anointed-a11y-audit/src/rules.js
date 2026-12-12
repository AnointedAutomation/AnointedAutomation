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

const LANDMARK_ROLES = new Set(["banner", "complementary", "contentinfo", "form", "main", "navigation", "region", "search"]);
const SCOPE_VALUES = new Set(["row", "col", "rowgroup", "colgroup"]);
const REFERENCE_ATTRIBUTES = ["for", "aria-labelledby", "aria-describedby", "aria-controls", "headers"];
const HELP_WORDS = ["help", "contact", "support", "faq", "mailto:", "tel:"];
const LIST_CHILD_TAGS = new Set(["li", "script", "template"]);
const SMALLEST_TARGET = 24;
const ADJACENT_LINK_COUNT = 3;
const FOCUSABLE_SEARCH_LIMIT = 3;
const LONGEST_AUTOMATIC_DELAY = 72000;
const SMALLEST_MAXIMUM_SCALE = 2;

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

/** Tells whether an element carries a name, from a label or a title. */
function hasName(element) {
  const labelledBy = element.getAttribute("aria-labelledby");
  if (labelledBy !== null && labelledBy.trim().length > 0) {
    return true;
  }
  const ariaLabel = element.getAttribute("aria-label");
  if (ariaLabel !== null && ariaLabel.trim().length > 0) {
    return true;
  }
  const title = element.getAttribute("title");
  return title !== null && title.trim().length > 0;
}

/** The landmark role of an element, or "" when it is not a landmark. */
function landmarkRole(element) {
  const role = element.getAttribute("role");
  if (role !== null) {
    const trimmed = role.trim().toLowerCase();
    if (LANDMARK_ROLES.has(trimmed)) {
      return trimmed;
    }
    if (trimmed.length > 0) {
      return "";
    }
  }
  const tag = element.tagName;
  if (tag === "main") {
    return "main";
  }
  if (tag === "nav") {
    return "navigation";
  }
  if (tag === "header") {
    return "banner";
  }
  if (tag === "footer") {
    return "contentinfo";
  }
  if (tag === "aside") {
    return "complementary";
  }
  if (tag === "form" || tag === "section") {
    if (!hasName(element)) {
      return "";
    }
    return tag === "form" ? "form" : "region";
  }
  return "";
}

/** Tells whether an element can take the keyboard focus. */
function isFocusable(element) {
  if (element.hasAttribute("tabindex")) {
    return true;
  }
  const tag = element.tagName;
  if (tag === "a" || tag === "area") {
    return element.hasAttribute("href");
  }
  return tag === "button" || tag === "input" || tag === "select" || tag === "textarea" || tag === "summary";
}

/** Tells whether an element carries an id or a name with the given value. */
function hasIdOrName(document, value) {
  if (value.length === 0) {
    return false;
  }
  return document.allElements.some((element) => element.getAttribute("id") === value
    || element.getAttribute("name") === value);
}

/** The element a page finding reports: the body, or the root of a page without one. */
function bodyOrRoot(document) {
  return document.allElements.find((element) => element.tagName === "body") ?? document.root;
}

/** Parses a style attribute into its declarations, last value winning. */
function parseStyle(style) {
  const declarations = new Map();
  if (style === null || style.trim() === "") {
    return declarations;
  }
  for (const part of style.split(";")) {
    const colon = part.indexOf(":");
    if (colon < 1) {
      continue;
    }
    const name = part.slice(0, colon).trim().toLowerCase();
    const value = part.slice(colon + 1).trim();
    if (name.length === 0 || value.length === 0) {
      continue;
    }
    declarations.set(name, value);
  }
  return declarations;
}

/** Reads one declaration of a style attribute. */
function styleValue(style, property) {
  const declarations = parseStyle(style);
  return declarations.has(property) ? declarations.get(property) : null;
}

/** Reads an integer pixel length, the only length a static audit can number. */
function pixelValue(value) {
  if (value === null) {
    return null;
  }
  const trimmed = value.trim();
  if (trimmed.length < 3 || !trimmed.toLowerCase().endsWith("px")) {
    return null;
  }
  const number = trimmed.slice(0, -2).trim();
  if (!/^[+-]?\d+$/.test(number)) {
    return null;
  }
  return Number.parseInt(number, 10);
}

/** Tells whether a declaration value carries a length in a unit other than pixels. */
function hasOtherUnit(value) {
  if (value === null) {
    return false;
  }
  const trimmed = value.trim();
  if (trimmed.length === 0 || pixelValue(trimmed) !== null) {
    return false;
  }
  const last = trimmed.at(-1);
  return /[A-Za-z]/.test(last) || last === "%";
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

/** Every descendant of an element, the element included, in document order. */
function subtree(element) {
  const all = [];
  const stack = [element];
  while (stack.length > 0) {
    const current = stack.pop();
    all.push(current);
    for (let i = current.children.length - 1; i >= 0; i--) {
      stack.push(current.children[i]);
    }
  }
  return all;
}

/** The rule metadata of the whole kit, sorted by id as the .NET registry lists it. */
const accessibleAuthentication = rule("accessible-authentication", ["3.3.8"], A11yLevel.AA, A11yImpact.Serious,
  "Let the browser fill in the password: use autocomplete=\"current-password\" or \"new-password\", and do not block paste.",
  "https://www.w3.org/WAI/WCAG22/Understanding/accessible-authentication-minimum");

const blink = rule("blink", ["2.2.2"], A11yLevel.A, A11yImpact.Serious,
  "Remove the blink element; blink text cannot be paused or read.",
  "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide");

const buttonName = rule("button-name", ["4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Put text inside the button, or give it an aria-label.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const bypass = rule("bypass", ["2.4.1"], A11yLevel.A, A11yImpact.Serious,
  "Add a skip link as one of the first links on the page, for example <a href=\"#main\">Skip to content</a>, and give the target an id.",
  "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks");

const draggingMovements = rule("dragging-movements", ["2.5.7"], A11yLevel.AA, A11yImpact.Moderate,
  "Offer a button or a menu beside a drag action, so a person can move the item without dragging.",
  "https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements");

const duplicateId = rule("duplicate-id", ["4.1.2"], A11yLevel.A, A11yImpact.Serious,
  "Give every id a unique value, because a label and an aria-labelledby point at one element.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const emptyHeading = rule("empty-heading", ["1.3.1", "2.4.6"], A11yLevel.AA, A11yImpact.Minor,
  "Remove the empty heading, or put text in it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const focusNotObscured = rule("focus-not-obscured", ["2.4.11"], A11yLevel.AA, A11yImpact.Moderate,
  "Make sure a bar that stays on screen does not hide the element with the keyboard focus.",
  "https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum");

const formControlLabel = rule("form-control-label", ["1.3.1", "3.3.2", "4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Give the field a <label for> that names it, or an aria-label.",
  "https://www.w3.org/WAI/WCAG22/Understanding/labels-or-instructions");

const frameTitle = rule("frame-title", ["4.1.2"], A11yLevel.A, A11yImpact.Serious,
  "Give the iframe a title attribute that names what it shows.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const headingOrder = rule("heading-order", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Do not skip a heading level; a page that goes from h2 to h4 should use h3.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const htmlLang = rule("html-lang", ["3.1.1"], A11yLevel.A, A11yImpact.Serious,
  "Set the page language, for example <html lang=\"en\">.",
  "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page");

const imgAlt = rule("img-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Critical,
  "Describe the image in its alt text, or use alt=\"\" when it is decoration.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const inputImageAlt = rule("input-image-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Critical,
  "Give the image button an alt text that says what the button does.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const landmarkOneMain = rule("landmark-one-main", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Wrap the page content in one <main> element, and remove any other main landmark.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const landmarkUnique = rule("landmark-unique", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Give each landmark of the same kind its own name, for example aria-label=\"Main menu\" and \"Footer menu\".",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const linkInTextBlock = rule("link-in-text-block", ["1.4.1"], A11yLevel.A, A11yImpact.Minor,
  "Underline the link inside body text, or give it another cue besides color.",
  "https://www.w3.org/WAI/WCAG22/Understanding/use-of-color");

const linkName = rule("link-name", ["2.4.4", "4.1.2"], A11yLevel.A, A11yImpact.Serious,
  "Put text inside the link, or give it an aria-label, and give an image link alt text.",
  "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context");

const list = rule("list", ["1.3.1"], A11yLevel.A, A11yImpact.Serious,
  "Put every child of a ul or ol inside an li element.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const listitem = rule("listitem", ["1.3.1"], A11yLevel.A, A11yImpact.Serious,
  "Put every li element inside a ul, ol or menu element.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const marquee = rule("marquee", ["2.2.2"], A11yLevel.A, A11yImpact.Serious,
  "Remove the marquee element; moving text cannot be paused and is hard to read.",
  "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide");

const metaRefresh = rule("meta-refresh", ["2.2.1"], A11yLevel.A, A11yImpact.Critical,
  "Remove the meta refresh tag, or give a person a way to turn the refresh off.",
  "https://www.w3.org/WAI/WCAG22/Understanding/timing-adjustable");

const metaViewport = rule("meta-viewport", ["1.4.4"], A11yLevel.AA, A11yImpact.Critical,
  "Remove user-scalable=no and maximum-scale from the viewport tag, so a person can zoom the text.",
  "https://www.w3.org/WAI/WCAG22/Understanding/resize-text");

const pageHasHeadingOne = rule("page-has-heading-one", ["1.3.1", "2.4.6"], A11yLevel.AA, A11yImpact.Moderate,
  "Give the page one visible h1 that names it, and use the other heading levels below it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/headings-and-labels");

const pageTitle = rule("page-title", ["2.4.2"], A11yLevel.A, A11yImpact.Serious,
  "Give the page a <title> that names it, for example <title>Contact us</title>.",
  "https://www.w3.org/WAI/WCAG22/Understanding/page-titled");

const region = rule("region", ["1.3.1"], A11yLevel.A, A11yImpact.Minor,
  "Put every part of the page inside a landmark such as header, nav, main, aside or footer.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const redundantEntry = rule("redundant-entry", ["3.3.7"], A11yLevel.A, A11yImpact.Minor,
  "Do not ask for the same detail twice in one flow; carry it forward instead.",
  "https://www.w3.org/WAI/WCAG22/Understanding/redundant-entry");

const scopeAttrValid = rule("scope-attr-valid", ["1.3.1"], A11yLevel.A, A11yImpact.Moderate,
  "Put scope on a th element only, with the value row, col, rowgroup or colgroup.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const skipLinkTarget = rule("skip-link-target", ["2.4.1"], A11yLevel.A, A11yImpact.Moderate,
  "Point the in-page link at an id that exists, for example href=\"#main\" on an element with id=\"main\".",
  "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks");

const svgName = rule("svg-name", ["1.1.1"], A11yLevel.A, A11yImpact.Serious,
  "Give the image a <title> element or an aria-label, so a screen reader can read it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const tableCaption = rule("table-caption", ["1.3.1"], A11yLevel.A, A11yImpact.Minor,
  "Add a caption element to the table, or an aria-label that names what the table holds.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const tabindex = rule("tabindex", ["2.4.3"], A11yLevel.A, A11yImpact.Serious,
  "Remove tabindex values above zero; use the natural order of the page, and tabindex=\"0\" or \"-1\" when you must.",
  "https://www.w3.org/WAI/WCAG22/Understanding/focus-order");

const targetSize = rule("target-size", ["2.5.8"], A11yLevel.AA, A11yImpact.Serious,
  "Make every link and button at least 24 by 24 CSS pixels, with space around it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum");

const tdHeadersAttr = rule("td-headers-attr", ["1.3.1"], A11yLevel.A, A11yImpact.Serious,
  "Point the headers attribute of a cell at th elements of the same table only.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

const thHasDataCells = rule("th-has-data-cells", ["1.3.1"], A11yLevel.A, A11yImpact.Serious,
  "Remove a header cell that heads no data, or add the data cells it belongs to.",
  "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships");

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

/** Tells whether a cell is a target a person must hit. */
function isTarget(element) {
  const tag = element.tagName;
  if ((tag === "a" || tag === "area") && element.hasAttribute("href")) {
    return true;
  }
  if (tag === "button" || tag === "select" || tag === "textarea" || tag === "summary") {
    return true;
  }
  if (tag === "input") {
    const type = element.getAttribute("type");
    return type === null || type.trim().toLowerCase() !== "hidden";
  }
  const role = element.getAttribute("role");
  return role !== null && ["button", "link"].includes(role.trim().toLowerCase());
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

/** Every page rule of the kit, sorted by id. */
export const pageRules = Object.freeze([
  pageRule(accessibleAuthentication, (document, context) => elements(document, "input")
    .filter((input) => (input.getAttribute("type") ?? "").trim().toLowerCase() === "password"
      || (input.getAttribute("autocomplete") ?? "").trim().split(/\s+/).some((token) => token.toLowerCase() === "one-time-code"))
    .map((input) => {
      const password = (input.getAttribute("type") ?? "").trim().toLowerCase() === "password";
      const onPaste = input.getAttribute("onpaste");
      if (onPaste !== null) {
        const lowered = onPaste.toLowerCase();
        if (lowered.includes("return false") || lowered.includes("preventdefault")) {
          return finding(accessibleAuthentication, A11yStatus.Failed, context, input,
            "This field blocks paste, so a person who uses a password manager or a one-time code cannot fill it in. Remove the onpaste handler.");
        }
      }
      if (!password) {
        return null;
      }
      const value = (input.getAttribute("autocomplete") ?? "").trim();
      if (value.toLowerCase() === "off") {
        return finding(accessibleAuthentication, A11yStatus.Failed, context, input,
          "This password field turns autofill off, so a password manager cannot fill it in. Use autocomplete=\"current-password\" or \"new-password\".");
      }
      if (value.length === 0) {
        return finding(accessibleAuthentication, A11yStatus.NeedsReview, context, input,
          "This password field has no autocomplete token, so a password manager may not fill it. Use autocomplete=\"current-password\" or \"new-password\".");
      }
      return null;
    })
    .filter((entry) => entry !== null)),

  pageRule(blink, (document, context) => elements(document, "blink")
    .map((element) => finding(blink, A11yStatus.Failed, context, element,
      "This blink element flashes text, and a person cannot pause it. Remove the element."))),

  pageRule(buttonName, (document, context) => elements(document, "button")
    .filter((button) => accessibleName(document, button).length === 0)
    .map((button) => finding(buttonName, A11yStatus.Failed, context, button,
      "This button has no name, so a screen reader reads \"button\" and nothing else. Add text or an aria-label."))),

  pageRule(bypass, (document, context) => {
    let focusable = 0;
    for (const element of document.allElements) {
      if (!isFocusable(element) || isHidden(element)) {
        continue;
      }
      if (landmarkRole(element) === "main") {
        return [];
      }
      focusable++;
      if (focusable > FOCUSABLE_SEARCH_LIMIT) {
        break;
      }
      const href = element.getAttribute("href");
      if (href === null) {
        continue;
      }
      const target = href.trim();
      if (target.length > 1 && target.startsWith("#") && hasIdOrName(document, target.slice(1))) {
        return [];
      }
    }
    const hasMain = document.allElements.some((element) => !isHidden(element) && landmarkRole(element) === "main");
    if (hasMain) {
      return [];
    }
    return [finding(bypass, A11yStatus.Failed, context, bodyOrRoot(document),
      "This page has no main landmark and no working skip link, so a keyboard user must tab through every menu item to reach the content.")];
  }),

  pageRule(draggingMovements, (document, context) => document.allElements
    .filter((element) => !isHidden(element))
    .filter((element) => {
      const draggable = element.getAttribute("draggable");
      return (draggable !== null && draggable.trim().toLowerCase() === "true") || element.hasAttribute("ondragstart");
    })
    .map((element) => finding(draggingMovements, A11yStatus.NeedsReview, context, element,
      "This element can be dragged. Check that a person who cannot drag can move it another way, such as a button or a menu."))),

  pageRule(duplicateId, (document, context) => {
    const counts = new Map();
    for (const element of document.allElements) {
      const id = element.getAttribute("id");
      if (id === null || id.trim() === "") {
        continue;
      }
      counts.set(id, (counts.get(id) ?? 0) + 1);
    }
    const referenced = new Set();
    for (const element of document.allElements) {
      for (const attribute of REFERENCE_ATTRIBUTES) {
        const value = element.getAttribute(attribute);
        if (value === null) {
          continue;
        }
        for (const part of value.split(/\s+/).filter((id) => id.length > 0)) {
          referenced.add(part);
        }
      }
    }
    return document.allElements
      .filter((element) => {
        const id = element.getAttribute("id");
        return id !== null && id.trim() !== "" && (counts.get(id) ?? 0) > 1 && referenced.has(id);
      })
      .map((element) => {
        const id = element.getAttribute("id");
        return finding(duplicateId, A11yStatus.Failed, context, element,
          `The id "${id}" is used ${counts.get(id)} times on this page and another element points at it, so the reference reaches the first one only.`);
      });
  }),

  pageRule(emptyHeading, (document, context) => document.allElements
    .filter((element) => headingLevel(element) !== 0 && !isHidden(element))
    .filter((element) => accessibleName(document, element).length === 0)
    .map((element) => finding(emptyHeading, A11yStatus.Failed, context, element,
      "This heading has no text, so a screen reader announces an empty heading. Remove it or add text."))),

  pageRule(focusNotObscured, (document, context) => document.allElements
    .filter((element) => !isHidden(element))
    .filter((element) => {
      const position = styleValue(element.getAttribute("style"), "position");
      if (position === null) {
        return false;
      }
      const value = position.trim().toLowerCase();
      return value === "fixed" || value === "sticky";
    })
    .map((element) => finding(focusNotObscured, A11yStatus.NeedsReview, context, element,
      "This element stays on screen while the page scrolls. Check that it does not cover the element with the keyboard focus."))),

  pageRule(formControlLabel, (document, context) => document.allElements
    .filter((element) => needsLabel(element) && !isHidden(element) && !hasLabel(document, element))
    .map((element) => finding(formControlLabel, A11yStatus.Failed, context, element,
      "This form field has no label, so a screen reader does not say what to type. Add a <label for> or an aria-label."))),

  pageRule(frameTitle, (document, context) => elements(document, "iframe")
    .filter((frame) => (frame.getAttribute("title") ?? "").trim() === "")
    .map((frame) => finding(frameTitle, A11yStatus.Failed, context, frame,
      "This frame has no title, so a screen reader cannot say what it is. Add a title attribute."))),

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

  pageRule(landmarkOneMain, (document, context) => {
    const mains = document.allElements.filter((element) => !isHidden(element) && landmarkRole(element) === "main");
    if (mains.length === 1) {
      return [];
    }
    if (mains.length === 0) {
      return [finding(landmarkOneMain, A11yStatus.Failed, context, bodyOrRoot(document),
        "This page has no main landmark. A screen reader user cannot jump past the menu to the content.")];
    }
    return mains.map((element) => finding(landmarkOneMain, A11yStatus.Failed, context, element,
      `This page has ${mains.length} main landmarks. A screen reader user cannot tell which one holds the content. Keep one.`));
  }),

  pageRule(landmarkUnique, (document, context) => {
    const seen = new Set();
    const findings = [];
    for (const element of document.allElements) {
      const role = landmarkRole(element);
      if (role === "" || isHidden(element)) {
        continue;
      }
      const key = `${role}|${accessibleName(document, element).toLowerCase()}`;
      if (!seen.has(key)) {
        seen.add(key);
        continue;
      }
      findings.push(finding(landmarkUnique, A11yStatus.Failed, context, element,
        `This page has two ${role} landmarks with the same name, so a screen reader cannot tell them apart. Give each one its own name.`));
    }
    return findings;
  }),

  pageRule(linkInTextBlock, (document, context) => {
    for (const link of elements(document, "a")) {
      const parent = link.parent;
      if (parent === null || parent.tagName !== "p") {
        continue;
      }
      if (parent.textContent().length <= link.textContent().length) {
        continue;
      }
      const decoration = styleValue(link.getAttribute("style"), "text-decoration");
      if (decoration !== null && decoration.toLowerCase().includes("underline")) {
        continue;
      }
      return [finding(linkInTextBlock, A11yStatus.NeedsReview, context, link,
        "This link sits in a block of text without an underline, so the only cue may be color. Check that the link is easy to tell apart.")];
    }
    return [];
  }),

  pageRule(linkName, (document, context) => elements(document, "a")
    .filter((link) => link.hasAttribute("href"))
    .filter((link) => accessibleName(document, link).length === 0)
    .map((link) => finding(linkName, A11yStatus.Failed, context, link,
      "This link has no name, so a screen reader cannot say where it goes. Add link text or an aria-label."))),

  pageRule(list, (document, context) => {
    const findings = [];
    for (const element of document.allElements) {
      const role = element.getAttribute("role");
      const isListElement = element.tagName === "ul" || element.tagName === "ol" || element.tagName === "menu"
        || (role !== null && role.trim().toLowerCase() === "list");
      if (!isListElement || isHidden(element)) {
        continue;
      }
      const child = element.children.find((entry) => !LIST_CHILD_TAGS.has(entry.tagName));
      if (child === undefined) {
        continue;
      }
      findings.push(finding(list, A11yStatus.Failed, context, element,
        `This list holds a <${child.tagName}> directly, so a screen reader may not read it as a list. Wrap the child in an li element.`));
    }
    return findings;
  }),

  pageRule(listitem, (document, context) => elements(document, "li")
    .filter((item) => {
      const parent = item.parent;
      if (parent === null) {
        return false;
      }
      if (["ul", "ol", "menu"].includes(parent.tagName)) {
        return false;
      }
      const role = parent.getAttribute("role");
      return role === null || role.trim().toLowerCase() !== "list";
    })
    .map((item) => finding(listitem, A11yStatus.Failed, context, item,
      `This list item sits inside a <${item.parent.tagName}>, not a list, so a screen reader does not read it as an item. Move it into a ul, ol or menu.`))),

  pageRule(marquee, (document, context) => elements(document, "marquee")
    .map((element) => finding(marquee, A11yStatus.Failed, context, element,
      "This marquee element moves text on its own and offers no way to stop it. Remove the element."))),

  pageRule(metaRefresh, (document, context) => elements(document, "meta")
    .filter((meta) => (meta.getAttribute("http-equiv") ?? "").trim().toLowerCase() === "refresh")
    .map((meta) => {
      const content = (meta.getAttribute("content") ?? "").trim();
      const digits = /^\d+/.exec(content);
      if (digits === null) {
        return null;
      }
      const seconds = Number.parseInt(digits[0], 10);
      if (seconds <= 0 || seconds >= LONGEST_AUTOMATIC_DELAY) {
        return null;
      }
      return finding(metaRefresh, A11yStatus.Failed, context, meta,
        `This page reloads or moves by itself after ${seconds} seconds, so a person who reads slowly loses their place. Remove the refresh or let the person control it.`);
    })
    .filter((entry) => entry !== null)),

  pageRule(metaViewport, (document, context) => {
    const findings = [];
    for (const meta of elements(document, "meta")) {
      if ((meta.getAttribute("name") ?? "").trim().toLowerCase() !== "viewport") {
        continue;
      }
      const content = meta.getAttribute("content");
      if (content === null) {
        continue;
      }
      for (const part of content.split(",")) {
        const pair = part.split("=");
        if (pair.length < 2) {
          continue;
        }
        const key = pair[0].trim().toLowerCase();
        const value = pair[1].trim();
        if (key === "user-scalable") {
          if (value.toLowerCase() === "no" || value === "0") {
            findings.push(finding(metaViewport, A11yStatus.Failed, context, meta,
              `The viewport tag blocks zoom with user-scalable=${value}, so a person who needs larger text cannot enlarge it. Remove user-scalable.`));
          }
          continue;
        }
        if (key !== "maximum-scale") {
          continue;
        }
        const scale = Number.parseFloat(value);
        if (Number.isNaN(scale)) {
          continue;
        }
        if (scale < SMALLEST_MAXIMUM_SCALE) {
          findings.push(finding(metaViewport, A11yStatus.Failed, context, meta,
            `The viewport tag caps zoom at maximum-scale=${value}, below the 2 WCAG requires. Remove maximum-scale or raise it to 2 or more.`));
        }
      }
    }
    return findings;
  }),

  pageRule(pageHasHeadingOne, (document, context) => {
    for (const element of document.allElements) {
      if (isHidden(element)) {
        continue;
      }
      if (headingLevel(element) === 1) {
        return [];
      }
      const role = element.getAttribute("role");
      if (role === null || role.trim().toLowerCase() !== "heading") {
        continue;
      }
      const ariaLevel = element.getAttribute("aria-level");
      if (ariaLevel !== null && ariaLevel.trim() === "1") {
        return [];
      }
    }
    return [finding(pageHasHeadingOne, A11yStatus.Failed, context, bodyOrRoot(document),
      "This page has no visible h1, so a screen reader user does not hear what the page is about first. Add one h1 that names the page.")];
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

  pageRule(region, (document, context) => {
    for (const element of document.allElements) {
      if (element.ownText.trim() === "") {
        continue;
      }
      if (isHidden(element) || ["script", "style", "title", "head", "noscript"].includes(element.tagName)) {
        continue;
      }
      const href = element.tagName === "a" ? element.getAttribute("href") : null;
      if (href !== null && href.trim().length > 1 && href.trim().startsWith("#")) {
        continue;
      }
      let current = element;
      let outside = false;
      while (current !== null) {
        if (current.tagName === "body" || current.tagName === "html") {
          outside = true;
          break;
        }
        if (landmarkRole(current) !== "") {
          outside = false;
          break;
        }
        current = current.parent;
      }
      if (!outside) {
        continue;
      }
      return [finding(region, A11yStatus.NeedsReview, context, element,
        "This text sits outside every landmark. Check that it belongs to a landmark such as main or footer, and move it if it does not.")];
    }
    return [];
  }),

  pageRule(redundantEntry, (document, context) => {
    const findings = [];
    for (const form of elements(document, "form")) {
      const seen = new Set();
      for (const element of subtree(form)) {
        if (!["input", "select", "textarea"].includes(element.tagName)) {
          continue;
        }
        const autocomplete = element.getAttribute("autocomplete");
        const key = autocomplete !== null && autocomplete.trim().length > 0
          ? autocomplete.trim().toLowerCase()
          : accessibleName(document, element).toLowerCase();
        if (key.length === 0 || !seen.has(key)) {
          if (key.length > 0) {
            seen.add(key);
          }
          continue;
        }
        findings.push(finding(redundantEntry, A11yStatus.NeedsReview, context, element,
          `This form asks for "${key}" a second time. Check that a person does not have to type it again, or fill it in for them.`));
      }
    }
    return findings;
  }),

  pageRule(scopeAttrValid, (document, context) => {
    const findings = [];
    for (const element of document.allElements) {
      const scope = element.getAttribute("scope");
      if (scope === null || isHidden(element)) {
        continue;
      }
      if (element.tagName !== "th") {
        findings.push(finding(scopeAttrValid, A11yStatus.Failed, context, element,
          `This <${element.tagName}> carries a scope attribute, which HTML allows on a th element only. Move the scope to the header cell or remove it.`));
        continue;
      }
      if (SCOPE_VALUES.has(scope.trim().toLowerCase())) {
        continue;
      }
      findings.push(finding(scopeAttrValid, A11yStatus.Failed, context, element,
        `The scope value "${scope.trim()}" is not row, col, rowgroup or colgroup, so a screen reader ignores it.`));
    }
    return findings;
  }),

  pageRule(skipLinkTarget, (document, context) => elements(document, "a")
    .filter((link) => {
      const href = link.getAttribute("href");
      return href !== null && href.trim().length > 1 && href.trim().startsWith("#");
    })
    .filter((link) => !hasIdOrName(document, link.getAttribute("href").trim().slice(1)))
    .map((link) => finding(skipLinkTarget, A11yStatus.Failed, context, link,
      `This link points at "${link.getAttribute("href").trim()}", but no element on the page has that id, so the link does nothing.`))),

  pageRule(svgName, (document, context) => elements(document, "svg")
    .filter((svg) => (svg.getAttribute("role") ?? "").trim().toLowerCase() === "img")
    .filter((svg) => !svg.hasAttribute("aria-label") && !svg.hasAttribute("aria-labelledby"))
    .filter((svg) => !svg.children.some((child) => child.tagName === "title"))
    .map((svg) => finding(svgName, A11yStatus.Failed, context, svg,
      "This image SVG has no name. Add a <title> element or an aria-label that says what it shows."))),

  pageRule(tableCaption, (document, context) => elements(document, "table")
    .filter((table) => !hasName(table))
    .filter((table) => {
      const inside = subtree(table);
      return inside.some((element) => element.tagName === "th") && !inside.some((element) => element.tagName === "caption");
    })
    .map((table) => finding(tableCaption, A11yStatus.NeedsReview, context, table,
      "This table has header cells and no caption. Check that it is a data table, and add a caption or an aria-label that names what it holds."))),

  pageRule(tabindex, (document, context) => document.allElements
    .filter((element) => !isHidden(element))
    .map((element) => ({ element, value: (element.getAttribute("tabindex") ?? "").trim() }))
    .filter((entry) => /^[+-]?\d+$/.test(entry.value) && Number.parseInt(entry.value, 10) > 0)
    .map((entry) => finding(tabindex, A11yStatus.Failed, context, entry.element,
      `This element has tabindex="${Number.parseInt(entry.value, 10)}", so it jumps ahead of the other content in the keyboard order. Remove the positive value.`))),

  pageRule(targetSize, (document, context) => {
    const findings = [];
    for (const element of document.allElements) {
      if (!isTarget(element) || isHidden(element)) {
        continue;
      }
      const style = element.getAttribute("style");
      const width = styleValue(style, "width");
      const height = styleValue(style, "height");
      const widthPixels = pixelValue(width);
      const heightPixels = pixelValue(height);
      if (widthPixels !== null && widthPixels < SMALLEST_TARGET) {
        findings.push(finding(targetSize, A11yStatus.Failed, context, element,
          `This target is ${widthPixels} pixels wide, below the 24 WCAG requires. Make it at least 24 by 24 pixels.`));
        continue;
      }
      if (heightPixels !== null && heightPixels < SMALLEST_TARGET) {
        findings.push(finding(targetSize, A11yStatus.Failed, context, element,
          `This target is ${heightPixels} pixels tall, below the 24 WCAG requires. Make it at least 24 by 24 pixels.`));
        continue;
      }
      if (hasOtherUnit(width) || hasOtherUnit(height)) {
        findings.push(finding(targetSize, A11yStatus.NeedsReview, context, element,
          "This target is sized in a unit HTML cannot measure here. Check that it is at least 24 by 24 CSS pixels once the stylesheet applies."));
        continue;
      }
      if (widthPixels !== null || heightPixels !== null) {
        continue;
      }
      const parent = element.parent;
      if (parent === null || !["li", "ul", "ol", "menu"].includes(parent.tagName)) {
        continue;
      }
      const links = subtree(parent).filter((entry) => entry.tagName === "a" && entry.hasAttribute("href")).length;
      if (links >= ADJACENT_LINK_COUNT) {
        findings.push(finding(targetSize, A11yStatus.NeedsReview, context, element,
          "This link sits in a row of links with no inline size. Check that each one is at least 24 by 24 CSS pixels."));
      }
    }
    return findings;
  }),

  pageRule(tdHeadersAttr, (document, context) => {
    const findings = [];
    for (const table of elements(document, "table")) {
      const headers = new Set(subtree(table)
        .filter((element) => element.tagName === "th")
        .map((element) => element.getAttribute("id"))
        .filter((id) => id !== null && id.trim().length > 0));
      for (const element of subtree(table)) {
        if (element.tagName !== "td" && element.tagName !== "th") {
          continue;
        }
        const value = element.getAttribute("headers");
        if (value === null) {
          continue;
        }
        const missing = value.split(/\s+/).filter((id) => id.length > 0).find((id) => !headers.has(id));
        if (missing === undefined) {
          continue;
        }
        findings.push(finding(tdHeadersAttr, A11yStatus.Failed, context, element,
          `This cell names "${missing}" in its headers attribute, but no header cell of this table has that id, so a screen reader cannot pair the cell with a header.`));
      }
    }
    return findings;
  }),

  pageRule(thHasDataCells, (document, context) => {
    const findings = [];
    for (const table of elements(document, "table")) {
      const rows = [];
      let current = [];
      for (const element of subtree(table)) {
        if (element.tagName === "tr") {
          if (current.length > 0) {
            rows.push(current);
          }
          current = [];
        } else if (element.tagName === "td" || element.tagName === "th") {
          current.push(element);
        }
      }
      if (current.length > 0) {
        rows.push(current);
      }
      for (let r = 0; r < rows.length; r++) {
        for (let c = 0; c < rows[r].length; c++) {
          if (rows[r][c].tagName !== "th") {
            continue;
          }
          let hasData = false;
          for (let rr = 0; rr < rows.length; rr++) {
            for (let cc = 0; cc < rows[rr].length; cc++) {
              if (rows[rr][cc].tagName === "td" && (rr === r || cc === c)) {
                hasData = true;
              }
            }
          }
          if (!hasData) {
            findings.push(finding(thHasDataCells, A11yStatus.Failed, context, rows[r][c],
              "This header cell has no data cell in its row or its column, so a screen reader reads a header that heads nothing."));
          }
        }
      }
    }
    return findings;
  }),
]);

/** Finds the first link whose name or href names a help mechanism. */
function findHelpMechanism(document) {
  for (const element of document.allElements) {
    if (element.tagName !== "a" || !element.hasAttribute("href")) {
      continue;
    }
    const aria = element.getAttribute("aria-label");
    const href = element.getAttribute("href");
    const label = `${element.textContent()} ${aria === null ? "" : aria} ${href === null ? "" : href}`.toLowerCase();
    if (HELP_WORDS.some((word) => label.includes(word))) {
      return element;
    }
  }
  return null;
}

/** The first link of a page, or its root when it has none, so a finding has a place to report. */
function firstLinkOrRoot(document) {
  return document.allElements.find((element) => element.tagName === "a") ?? document.root;
}

/** The site rules, in the order the engine runs them. */
export const siteRules = Object.freeze([
  {
    rule: consistentHelp,
    /**
     * Reports the pages that lack a help mechanism when another page has one.
     * @param {{context: {pageUrl: string, truncated: boolean}, document: object}[]} pages Every audited page.
     * @returns {import("./model.js").A11yFinding[]} The findings.
     */
    evaluate(pages) {
      if (pages.length === 0) {
        return [];
      }
      const withHelp = pages.filter((page) => findHelpMechanism(page.document) !== null).length;
      if (withHelp === 0) {
        return [finding(consistentHelp, A11yStatus.NeedsReview, pages[0].context, firstLinkOrRoot(pages[0].document),
          "No page of this site offers a help or contact link. WCAG 3.2.6 applies when a site does, so check whether one is needed.")];
      }
      if (pages.length === 1) {
        return [finding(consistentHelp, A11yStatus.NeedsReview, pages[0].context, firstLinkOrRoot(pages[0].document),
          "The site has one page, so the same help on every page cannot be checked. Add the help link to the shared template.")];
      }
      return pages
        .filter((page) => findHelpMechanism(page.document) === null)
        .map((page) => finding(consistentHelp, A11yStatus.Failed, page.context, firstLinkOrRoot(page.document),
          "Other pages of this site offer a help or contact link and this page does not. Add the same help link in the same place."));
    },
  },
]);
