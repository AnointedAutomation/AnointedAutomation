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
const FORM_CONTROL_TAGS = new Set(["input", "select", "textarea"]);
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
  return A11yFinding.fromOptions({
    ruleId: ruleValue.id,
    status,
    impact: ruleValue.impact,
    pageUrl: context.pageUrl,
    path: element.path,
    snippet,
    message,
    line: element.line,
    column: element.column,
    source: A11ySource.Native,
  });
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
  return computedName(document, element).name;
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
  return landmarkRoleFromTag(element);
}

/** The landmark role implied by an element's tag name, or "". */
function landmarkRoleFromTag(element) {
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

/** The value shape WAI-ARIA 1.2 gives every state and property, as the .NET AriaTables lists it. */
const ARIA_KINDS = new Map([
  ...["aria-atomic", "aria-busy", "aria-disabled", "aria-modal", "aria-multiline", "aria-multiselectable",
    "aria-readonly", "aria-required"].map((name) => [name, "boolean"]),
  ...["aria-checked", "aria-pressed"].map((name) => [name, "tristate"]),
  ...["aria-expanded", "aria-grabbed", "aria-hidden", "aria-selected"].map((name) => [name, "boolean-undefined"]),
  ...["aria-activedescendant", "aria-details", "aria-errormessage"].map((name) => [name, "id-reference"]),
  ...["aria-controls", "aria-describedby", "aria-flowto", "aria-labelledby", "aria-owns"]
    .map((name) => [name, "id-reference-list"]),
  ...["aria-colcount", "aria-colindex", "aria-colspan", "aria-level", "aria-posinset", "aria-rowcount",
    "aria-rowindex", "aria-rowspan", "aria-setsize"].map((name) => [name, "integer"]),
  ...["aria-valuemax", "aria-valuemin", "aria-valuenow"].map((name) => [name, "number"]),
  ...["aria-braillelabel", "aria-brailleroledescription", "aria-colindextext", "aria-description",
    "aria-keyshortcuts", "aria-label", "aria-placeholder", "aria-roledescription", "aria-rowindextext",
    "aria-valuetext"].map((name) => [name, "string"]),
  ...["aria-autocomplete", "aria-current", "aria-dropeffect", "aria-haspopup", "aria-invalid", "aria-live",
    "aria-orientation", "aria-sort"].map((name) => [name, "token"]),
  ...["aria-relevant"].map((name) => [name, "token-list"]),
]);

/** The tokens a token-typed state or property allows, from WAI-ARIA 1.2. */
const ARIA_TOKENS = new Map([
  ["aria-autocomplete", ["none", "inline", "list", "both"]],
  ["aria-current", ["page", "step", "location", "date", "time", "true", "false"]],
  ["aria-dropeffect", ["none", "copy", "execute", "link", "move", "popup"]],
  ["aria-haspopup", ["false", "true", "menu", "listbox", "tree", "grid", "dialog"]],
  ["aria-invalid", ["false", "true", "grammar", "spelling"]],
  ["aria-live", ["off", "assertive", "polite"]],
  ["aria-orientation", ["horizontal", "vertical", "undefined"]],
  ["aria-sort", ["none", "ascending", "descending", "other"]],
  ["aria-relevant", ["additions", "removals", "text", "all"]],
]);

/** The attributes a role requires, as WAI-ARIA 1.2 lists them; a role absent here requires none. */
const ARIA_REQUIRED = new Map([
  ["checkbox", ["aria-checked"]],
  ["combobox", ["aria-expanded"]],
  ["heading", ["aria-level"]],
  ["menuitemcheckbox", ["aria-checked"]],
  ["menuitemradio", ["aria-checked"]],
  ["meter", ["aria-valuenow"]],
  ["radio", ["aria-checked"]],
  ["scrollbar", ["aria-controls", "aria-valuenow"]],
  ["slider", ["aria-valuenow"]],
  ["switch", ["aria-checked"]],
]);

/** The HTML autofill field names of the HTML Living Standard, so an autocomplete value is checked offline. */
const AUTOFILL_FIELD_NAMES = new Set([
  "name", "honorific-prefix", "given-name", "additional-name", "family-name", "honorific-suffix", "nickname",
  "username", "new-password", "current-password", "one-time-code", "organization-title", "organization",
  "street-address", "address-line1", "address-line2", "address-line3", "address-level4", "address-level3",
  "address-level2", "address-level1", "country", "country-name", "postal-code", "cc-name", "cc-given-name",
  "cc-additional-name", "cc-family-name", "cc-number", "cc-exp", "cc-exp-month", "cc-exp-year", "cc-csc",
  "cc-type", "transaction-currency", "transaction-amount", "language", "bday", "bday-day", "bday-month",
  "bday-year", "sex", "url", "photo", "tel", "tel-country-code", "tel-national", "tel-area-code", "tel-local",
  "tel-local-prefix", "tel-local-suffix", "tel-extension", "email", "impp", "webauthn",
]);

/** The field names a home, work, mobile, fax or pager token may precede: the phone and email family. */
const CONTACT_FIELD_NAMES = new Set([
  "tel", "tel-country-code", "tel-national", "tel-area-code", "tel-local", "tel-local-prefix",
  "tel-local-suffix", "tel-extension", "email", "impp",
]);

/** The contact tokens a tel or an email field may carry. */
const CONTACT_TOKENS = new Set(["home", "work", "mobile", "fax", "pager"]);

/** The BCP 47 syntax of the .NET html-lang-valid rule: language, optional script, optional region and variants. */
const LANGUAGE_TAG = /^[A-Za-z]{2,3}(-[A-Za-z]{4})?(-([A-Za-z]{2}|[0-9]{3}))?(-([A-Za-z0-9]{5,8}|[0-9][A-Za-z0-9]{3}))*$/;

/** One id, label and script index per page, built once so a form with many fields costs one pass. */
const DOCUMENT_INDEXES = new WeakMap();

/** The role an element names, lower-cased and cut to its first token, or "". */
function roleOf(element) {
  const role = element.getAttribute("role");
  if (role === null) {
    return "";
  }
  const trimmed = role.trim();
  const space = trimmed.indexOf(" ");
  const first = space > 0 ? trimmed.slice(0, space) : trimmed;
  return first.toLowerCase();
}

/** Builds the id, for-label and script index of a page. */
function buildIndex(document) {
  const byId = new Map();
  const labelsByFor = new Map();
  let hasScript = false;
  for (const element of document.allElements) {
    if (element.tagName === "script") {
      hasScript = true;
    }
    indexId(byId, element);
    indexLabel(labelsByFor, element);
  }
  return { byId, labelsByFor, hasScript };
}

/** Records one element's id in the by-id index when it is present and not yet indexed. */
function indexId(byId, element) {
  const id = element.getAttribute("id");
  if (id !== null && id.length > 0 && !byId.has(id)) {
    byId.set(id, element);
  }
}

/** Records one label element in the for-attribute index when it names a target. */
function indexLabel(labelsByFor, element) {
  if (element.tagName !== "label") {
    return;
  }
  const target = element.getAttribute("for");
  if (target === null) {
    return;
  }
  const trimmed = target.trim();
  if (trimmed.length > 0 && !labelsByFor.has(trimmed)) {
    labelsByFor.set(trimmed, element);
  }
}

/** The index of a page, built on first use. */
function documentIndex(document) {
  if (!DOCUMENT_INDEXES.has(document)) {
    DOCUMENT_INDEXES.set(document, buildIndex(document));
  }
  return DOCUMENT_INDEXES.get(document);
}

/** Tells whether an element looks like a page template a browser would fill in later. */
function isTemplate(element) {
  for (const attribute of element.attributes) {
    if (attribute.value.includes("{{") || attribute.value.includes("${")) {
      return true;
    }
    const name = attribute.name;
    if (name.startsWith("v-") || name.startsWith("x-") || name.startsWith(":")) {
      return true;
    }
  }
  return false;
}

/** Tells whether an element is a form control, whose own content is not its name. */
function isFormControl(element) {
  return ["input", "select", "textarea", "meter", "progress", "output"].includes(element.tagName);
}

/** Reads an attribute trimmed, or "" when it is absent or blank. */
function attributeText(element, name) {
  const value = element.getAttribute(name);
  return value === null ? "" : value.trim();
}

/** The text of the first child with the given tag name, or "". */
function childText(element, tagName) {
  for (const child of element.children) {
    if (child.tagName === tagName) {
      return child.textContent();
    }
  }
  return "";
}

/** The alt text of the first nested image, so an image link is named by its alt. */
function childImageAlt(element) {
  for (const child of element.children) {
    if (child.tagName === "img") {
      const alt = attributeText(child, "alt");
      if (alt.length > 0) {
        return alt;
      }
    }
  }
  return "";
}

/** The text a label gives a form control: one whose for names its id, else the wrapping one. */
function labelName(index, control) {
  const id = control.getAttribute("id");
  if (id !== null && id.length > 0 && index.labelsByFor.has(id)) {
    const labelText = index.labelsByFor.get(id).textContent();
    if (labelText.length > 0) {
      return labelText;
    }
  }
  for (let parent = control.parent; parent !== null; parent = parent.parent) {
    if (parent.tagName === "label") {
      const text = parent.textContent();
      if (text.length > 0) {
        return text;
      }
    }
  }
  return "";
}

/** The native name of an input: its own name, or the label that names it. */
function nativeInputNameOrLabel(index, element) {
  const name = nativeInputName(element);
  return name !== null ? name : labelName(index, element);
}

/** The name a native HTML attribute gives an element, or "". */
function nativeName(index, element) {
  const tag = element.tagName;
  if (tag === "img" || tag === "area") {
    return attributeText(element, "alt");
  }
  if (tag === "input") {
    return nativeInputNameOrLabel(index, element);
  }
  if (isFormControl(element)) {
    return labelName(index, element);
  }
  return nativeContainerName(tag, element);
}

/** The native name of an input: alt for image inputs, value for submit/reset/button, else null. */
function nativeInputName(element) {
  const type = element.getAttribute("type");
  const kind = type === null ? "text" : type.trim().toLowerCase();
  if (kind === "image") {
    return attributeText(element, "alt");
  }
  if (kind === "submit" || kind === "reset" || kind === "button") {
    return attributeText(element, "value");
  }
  return null;
}

/** The native name given by a container element's child, or "". */
function nativeContainerName(tag, element) {
  if (tag === "svg") {
    return childText(element, "title");
  }
  if (tag === "table") {
    return childText(element, "caption");
  }
  if (tag === "fieldset") {
    return childText(element, "legend");
  }
  return "";
}

/**
 * The accessible name of an element and whether a template may still fill it in, in the order the .NET AccessibleName
 * computation reads the sources; a rule asks for a review instead of failing when the name may come from a script.
 * @param {object} document The parsed page.
 * @param {object} element The element to name.
 * @returns {{name: string, dynamic: boolean}} The name and the template flag.
 */
function computedName(document, element) {
  const index = documentIndex(document);
  let dynamic = isTemplate(element);
  const labelled = computedNameFromLabelledBy(index, element, dynamic);
  dynamic = labelled.dynamic;
  if (labelled.name !== null) {
    return { name: labelled.name, dynamic };
  }

  const ariaLabel = element.getAttribute("aria-label");
  if (ariaLabel !== null && ariaLabel.trim().length > 0) {
    return { name: ariaLabel.trim(), dynamic };
  }

  const native = nativeName(index, element);
  if (native.length > 0) {
    return { name: native, dynamic };
  }

  if (!isFormControl(element)) {
    const text = element.textContent();
    if (text.length > 0) {
      return { name: text, dynamic };
    }
  }

  const imageAlt = childImageAlt(element);
  if (imageAlt.length > 0) {
    return { name: imageAlt, dynamic };
  }

  const title = element.getAttribute("title");
  if (title !== null && title.trim().length > 0) {
    return { name: title.trim(), dynamic };
  }

  return { name: "", dynamic };
}

/** Collects the usable text parts contributed by each id in an aria-labelledby list. */
function collectLabelledByParts(index, labelledBy, dynamic) {
  let missing = false;
  const parts = [];
  for (const id of labelledBy.split(/\s+/).filter((part) => part.length > 0)) {
    const target = index.byId.has(id) ? index.byId.get(id) : null;
    if (target === null) {
      missing = true;
      continue;
    }
    if (isTemplate(target)) {
      dynamic = true;
    }
    const part = target.textContent();
    if (part.length > 0) {
      parts.push(part);
    }
  }
  return { parts, missing, dynamic };
}

/** The name contributed by aria-labelledby, or null when it names nothing usable. */
function computedNameFromLabelledBy(index, element, dynamic) {
  const labelledBy = element.getAttribute("aria-labelledby");
  if (labelledBy === null || labelledBy.trim().length === 0) {
    return { name: null, dynamic };
  }
  const { parts, missing, dynamic: collectedDynamic } = collectLabelledByParts(index, labelledBy, dynamic);
  dynamic = collectedDynamic;
  const named = parts.join(" ");
  if (named.length > 0) {
    return { name: named, dynamic };
  }
  if (missing && index.hasScript) {
    dynamic = true;
  }
  return { name: null, dynamic };
}

/** Roles allowed on an anchor that has an href. */
const LINK_ROLES = ["link", "button", "checkbox", "menuitem", "menuitemcheckbox", "menuitemradio", "option",
  "radio", "switch", "tab", "treeitem", "none", "presentation"];

/** Roles allowed on each element that takes a fixed role set, keyed by tag name. */
const TAG_ROLES = new Map([
  ["button", ["button", "checkbox", "combobox", "link", "menuitem", "menuitemcheckbox", "menuitemradio", "option",
    "radio", "slider", "switch", "tab"]],
  ["ul", ["list", "group", "listbox", "menu", "menubar", "none", "presentation", "radiogroup", "tablist",
    "toolbar", "tree"]],
  ["ol", ["list", "group", "listbox", "menu", "menubar", "none", "presentation", "radiogroup", "tablist",
    "toolbar", "tree"]],
  ["li", ["listitem", "menuitem", "menuitemcheckbox", "menuitemradio", "option", "radio", "tab", "treeitem",
    "none", "presentation"]],
  ["nav", ["navigation", "none", "presentation"]],
  ["main", ["main"]],
  ["header", ["banner", "group", "none", "presentation"]],
  ["footer", ["contentinfo", "group", "none", "presentation"]],
  ["section", ["region", "none", "presentation"]],
  ["article", ["article", "feed", "main", "none", "presentation", "region"]],
  ["aside", ["complementary", "feed", "note", "none", "presentation", "region", "search"]],
  ["table", ["table", "grid", "treegrid", "none", "presentation"]],
  ["form", ["form", "none", "presentation", "search"]],
  ["h1", ["heading", "tab", "none", "presentation"]],
  ["h2", ["heading", "tab", "none", "presentation"]],
  ["h3", ["heading", "tab", "none", "presentation"]],
  ["h4", ["heading", "tab", "none", "presentation"]],
  ["h5", ["heading", "tab", "none", "presentation"]],
  ["h6", ["heading", "tab", "none", "presentation"]],
]);

/** The roles an img element may take, depending on whether it has alt text. */
function imageAllowedRoles(element) {
  const alt = element.getAttribute("alt");
  if (alt === null || alt.trim().length === 0) {
    return ["img", "none", "presentation"];
  }
  return ["img"];
}

/** The roles an element may take, or null when the element accepts any role. */
function allowedRoles(element) {
  const tag = element.tagName;
  if (tag === "a") {
    if (!element.hasAttribute("href")) {
      return null;
    }
    return LINK_ROLES;
  }
  if (tag === "img") {
    return imageAllowedRoles(element);
  }
  if (tag === "input") {
    return inputRoles(element);
  }
  return TAG_ROLES.get(tag) ?? null;
}

/** The roles a native input of each type may still take, or null when it accepts any role. */
const INPUT_ROLES_BY_KIND = new Map([
  ["checkbox", ["checkbox", "menuitemcheckbox", "option", "switch"]],
  ["radio", ["menuitemradio", "radio"]],
  ["range", ["slider"]],
  ["number", ["spinbutton"]],
  ["search", ["searchbox"]],
  ["email", ["combobox", "searchbox", "spinbutton", "textbox"]],
  ["tel", ["combobox", "searchbox", "spinbutton", "textbox"]],
  ["url", ["combobox", "searchbox", "spinbutton", "textbox"]],
  ["text", ["combobox", "searchbox", "spinbutton", "textbox"]],
  ["button", ["button"]],
  ["submit", ["button"]],
  ["reset", ["button"]],
  ["image", ["button"]],
  ["hidden", ["none", "presentation"]],
]);

/** The roles a native input of a type may still take, or null when it accepts any role. */
function inputRoles(element) {
  const type = element.getAttribute("type");
  const kind = type === null ? "text" : type.trim().toLowerCase();
  return INPUT_ROLES_BY_KIND.get(kind) ?? null;
}

/** Tells whether a value is a token one attribute allows. */
function isAriaToken(value, name) {
  const tokens = ARIA_TOKENS.has(name) ? ARIA_TOKENS.get(name) : [];
  return tokens.some((token) => token === value.toLowerCase());
}

/** Tells whether a boolean-like value fits WAI-ARIA 1.2 for the given kind. */
function isValidBooleanish(kind, trimmed) {
  const lowered = trimmed.toLowerCase();
  if (lowered === "true" || lowered === "false") {
    return true;
  }
  if (kind === "tristate") {
    return lowered === "mixed";
  }
  if (kind === "boolean-undefined") {
    return lowered === "undefined";
  }
  return false;
}

/** Validators for each WAI-ARIA 1.2 value shape: (trimmed, name, document) => boolean. */
const ARIA_VALUE_VALIDATORS = new Map([
  ["boolean", (trimmed, name, document) => isValidBooleanish("boolean", trimmed)],
  ["tristate", (trimmed, name, document) => isValidBooleanish("tristate", trimmed)],
  ["boolean-undefined", (trimmed, name, document) => isValidBooleanish("boolean-undefined", trimmed)],
  ["id-reference", (trimmed, name, document) => !trimmed.includes(" ") && document.getElementById(trimmed) !== null],
  ["id-reference-list", (trimmed, name, document) => {
    const ids = trimmed.split(/\s+/).filter((id) => id.length > 0);
    return ids.length > 0 && ids.every((id) => document.getElementById(id) !== null);
  }],
  ["integer", (trimmed) => /^[+-]?\d+$/.test(trimmed)],
  ["number", (trimmed) => /^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$/.test(trimmed)],
  ["token", (trimmed, name) => isAriaToken(trimmed, name)],
  ["token-list", (trimmed, name, document) => {
    const parts = trimmed.split(/\s+/).filter((part) => part.length > 0);
    return parts.length > 0 && parts.every((part) => isAriaToken(part, name));
  }],
]);

/** Tells whether a value fits the shape WAI-ARIA 1.2 gives the attribute. */
function isValidAriaValue(kind, name, value, document) {
  const trimmed = value.trim();
  if (kind === "string") {
    return true;
  }
  if (trimmed.length === 0) {
    return false;
  }
  const validate = ARIA_VALUE_VALIDATORS.get(kind);
  return validate !== undefined && validate(trimmed, name, document);
}

/** Tells whether an autocomplete value is on, off or an HTML autofill token sequence. */
function isAutocompleteValid(value) {
  const trimmed = value.trim().toLowerCase();
  if (trimmed === "on" || trimmed === "off") {
    return true;
  }
  const parts = trimmed.split(/\s+/).filter((part) => part.length > 0);
  if (parts.length === 0) {
    return false;
  }
  let index = skipAutocompletePrefix(parts, 0);
  index = consumeContactToken(parts, index);
  if (index < 0) {
    return false;
  }
  if (index !== parts.length - 1) {
    return false;
  }
  return AUTOFILL_FIELD_NAMES.has(parts[index]);
}

/** Tells whether an element or an ancestor sets aria-hidden="true". */
function insideAriaHidden(element) {
  for (let current = element; current !== null; current = current.parent) {
    const ariaHidden = current.getAttribute("aria-hidden");
    if (ariaHidden !== null && ariaHidden.trim().toLowerCase() === "true") {
      return true;
    }
  }
  return false;
}

/** Tells whether a tabindex value is a negative integer. */
function isNegativeTabindex(tabindex) {
  const trimmed = tabindex.trim();
  return /^[+-]?\d+$/.test(trimmed) && Number.parseInt(trimmed, 10) < 0;
}

/** Tells whether a keyboard can still focus the element, as the .NET aria-hidden-focusable rule reads it. */
function isReachable(element) {
  if (element.hasAttribute("disabled")) {
    return false;
  }
  const tabindex = element.getAttribute("tabindex");
  if (tabindex !== null) {
    if (isNegativeTabindex(tabindex)) {
      return false;
    }
  } else if (!isKeyboardFocusable(element)) {
    return false;
  }
  if (isHiddenInput(element)) {
    return false;
  }
  return true;
}

/** Lower-cases the text, drops punctuation and collapses whitespace, so two names compare by their words. */
function normalizeName(value) {
  let text = "";
  let pendingSpace = false;
  for (const character of value) {
    if (/[\p{L}\p{N}]/u.test(character)) {
      if (pendingSpace && text.length > 0) {
        text += " ";
      }
      pendingSpace = false;
      text += character.toLowerCase();
    } else if (/\s/.test(character)) {
      pendingSpace = true;
    }
  }
  return text;
}

/** Tells whether an element is a link or a button, by tag or by role. */
function isNamedControl(element) {
  if (element.tagName === "a" || element.tagName === "button") {
    return true;
  }
  const role = roleOf(element);
  return role === "link" || role === "button";
}

/** The rule metadata of the whole kit, sorted by id as the .NET registry lists it. */
const accessibleAuthentication = rule("accessible-authentication", ["3.3.8"], A11yLevel.AA, A11yImpact.Serious,
  "Let the browser fill in the password: use autocomplete=\"current-password\" or \"new-password\", and do not block paste.",
  "https://www.w3.org/WAI/WCAG22/Understanding/accessible-authentication-minimum");

const areaAlt = rule("area-alt", ["1.1.1", "2.4.4", "4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Give every area in the image map alt text that says where it goes.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const ariaAllowedRole = rule("aria-allowed-role", ["4.1.2"], A11yLevel.A, A11yImpact.Minor,
  "Remove the role, or use one the element may take.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const ariaHiddenFocusable = rule("aria-hidden-focusable", ["4.1.2"], A11yLevel.A, A11yImpact.Serious,
  "Remove aria-hidden from the part that holds controls a keyboard can reach, or take the controls out of the tab order.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const ariaRequiredAttr = rule("aria-required-attr", ["4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Add the attributes the role requires, or remove the role.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const ariaValidAttr = rule("aria-valid-attr", ["4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Remove the invented aria- attribute, or use the real WAI-ARIA name.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const ariaValidAttrValue = rule("aria-valid-attr-value", ["4.1.2"], A11yLevel.A, A11yImpact.Critical,
  "Use a value the attribute allows, and make each id it names exist on the page.",
  "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value");

const autocompleteValid = rule("autocomplete-valid", ["1.3.5"], A11yLevel.AA, A11yImpact.Serious,
  "Use an HTML autofill name for the field, for example email, name or postal-code.",
  "https://www.w3.org/WAI/WCAG22/Understanding/identify-input-purpose");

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

const emptyLink = rule("empty-link", ["2.4.4"], A11yLevel.A, A11yImpact.Minor,
  "Delete the empty link, or give it text that says where it goes.",
  "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context");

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

const htmlLangValid = rule("html-lang-valid", ["3.1.1", "3.1.2"], A11yLevel.AA, A11yImpact.Serious,
  "Use a real language tag, for example en, en-GB or fr-CA.",
  "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page");

const imgAlt = rule("img-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Critical,
  "Describe the image in its alt text, or use alt=\"\" when it is decoration.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const inputImageAlt = rule("input-image-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Critical,
  "Give the image button an alt text that says what the button does.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

const labelContentNameMismatch = rule("label-content-name-mismatch", ["2.5.3"], A11yLevel.A, A11yImpact.Serious,
  "Make the aria-label start with the words the control shows, so a command by voice works.",
  "https://www.w3.org/WAI/WCAG22/Understanding/label-in-name");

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

const objectAlt = rule("object-alt", ["1.1.1"], A11yLevel.A, A11yImpact.Serious,
  "Give the embedded file a title, an aria-label or a short text description inside it.",
  "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content");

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

/** Tells whether a link or an area is a target a person must hit. */
function isLinkTarget(element) {
  const tag = element.tagName;
  return (tag === "a" || tag === "area") && element.hasAttribute("href");
}

/** Tells whether an element is a plain target control. */
function isPlainTarget(element) {
  const tag = element.tagName;
  return tag === "button" || tag === "select" || tag === "textarea" || tag === "summary";
}

/** Tells whether an input is a target: every type except hidden. */
function isInputTarget(element) {
  const type = element.getAttribute("type");
  return type === null || type.trim().toLowerCase() !== "hidden";
}

/** Tells whether a role makes an element a target. */
function isRoleTarget(element) {
  const role = element.getAttribute("role");
  return role !== null && ["button", "link"].includes(role.trim().toLowerCase());
}

/** Tells whether a cell is a target a person must hit. */
function isTarget(element) {
  if (isLinkTarget(element)) {
    return true;
  }
  if (isPlainTarget(element)) {
    return true;
  }
  if (element.tagName === "input") {
    return isInputTarget(element);
  }
  return isRoleTarget(element);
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

/** Tells whether a rule-checking loop should skip an element: hidden or without a role. */
function auditSkip(element) {
  return isHidden(element) || roleOf(element).length === 0;
}

/** Tells whether a checkbox role on an input already states its state through its type. */
function checkboxNeedsNoAriaChecked(element) {
  return element.tagName === "input"
    && (element.getAttribute("type") ?? "").trim().toLowerCase() === "checkbox";
}

/** Checks every aria attribute of every visible element and reports the ones a predicate flags. */
function findBadAriaAttributes(document, context, ruleValue, isBad, messageFor) {
  const findings = [];
  for (const element of document.allElements) {
    if (isHidden(element)) {
      continue;
    }
    for (const attribute of element.attributes) {
      const name = attribute.name.toLowerCase();
      if (!name.startsWith("aria-") || !isBad(name, attribute, document)) {
        continue;
      }
      findings.push(finding(ruleValue, A11yStatus.Failed, context, element, messageFor(name, attribute)));
    }
  }
  return findings;
}

/** Tells whether an element should be skipped when counting focusable targets. */
function isNotFocusableOrHidden(element) {
  return !isFocusable(element) || isHidden(element);
}

/** Tells whether an element links to an id or name that exists on this page. */
function linksToPageTarget(element, document) {
  const href = element.getAttribute("href");
  if (href === null) {
    return false;
  }
  const target = href.trim();
  return target.length > 1 && target.startsWith("#") && hasIdOrName(document, target.slice(1));
}

/** Tells whether a page exposes a main landmark, visible or not. */
function pageHasMainLandmark(document) {
  return document.allElements.some((element) => !isHidden(element) && landmarkRole(element) === "main");
}

/** Tells whether a meta element names the viewport. */
function isViewportMeta(meta) {
  return (meta.getAttribute("name") ?? "").trim().toLowerCase() === "viewport";
}

/** Tells whether user-scalable=no or 0 blocks zoom. */
function userScalableBlocksZoom(value) {
  const lowered = value.toLowerCase();
  return lowered === "no" || lowered === "0";
}

/** Tells whether maximum-scale caps zoom below the 2 WCAG requires. */
function maximumScaleTooSmall(value) {
  const scale = Number.parseFloat(value);
  if (Number.isNaN(scale)) {
    return false;
  }
  return scale < SMALLEST_MAXIMUM_SCALE;
}

/** Builds the viewport finding for one attribute pair, or null when there is none. */
function viewportFinding(meta, context, key, value) {
  if (key === "user-scalable") {
    if (!userScalableBlocksZoom(value)) {
      return null;
    }
    return finding(metaViewport, A11yStatus.Failed, context, meta,
      `The viewport tag blocks zoom with user-scalable=${value}, so a person who needs larger text cannot enlarge it. Remove user-scalable.`);
  }
  if (key !== "maximum-scale") {
    return null;
  }
  if (!maximumScaleTooSmall(value)) {
    return null;
  }
  return finding(metaViewport, A11yStatus.Failed, context, meta,
    `The viewport tag caps zoom at maximum-scale=${value}, below the 2 WCAG requires. Remove maximum-scale or raise it to 2 or more.`);
}

/** Tells whether an element has no visible text of its own. */
function isOwnTextEmpty(element) {
  return element.ownText.trim() === "";
}

/** Tells whether an element carries no reportable text: hidden or a non-text tag. */
function isNonTextElement(element) {
  return isHidden(element) || ["script", "style", "title", "head", "noscript"].includes(element.tagName);
}

/** Tells whether an anchor links to a spot on this same page. */
function isAnchorToPage(element) {
  if (element.tagName !== "a") {
    return false;
  }
  const href = element.getAttribute("href");
  return href !== null && href.trim().length > 1 && href.trim().startsWith("#");
}

/** Tells whether the text of an element sits outside every landmark. */
function textOutsideLandmarks(element) {
  let current = element;
  while (current !== null) {
    if (current.tagName === "body" || current.tagName === "html") {
      return true;
    }
    if (landmarkRole(current) !== "") {
      return false;
    }
    current = current.parent;
  }
  return false;
}

/** The dedup key of one form control: its autocomplete value, else its accessible name. */
function controlKey(document, element) {
  const autocomplete = element.getAttribute("autocomplete");
  if (autocomplete !== null && autocomplete.trim().length > 0) {
    return autocomplete.trim().toLowerCase();
  }
  return accessibleName(document, element).toLowerCase();
}

/** Skips an optional "section-" prefix token and an optional "shipping"/"billing" token. */
function skipAutocompletePrefix(parts, index) {
  if (parts[index].startsWith("section-") && parts[index].length > "section-".length) {
    index++;
  }
  if (index < parts.length && (parts[index] === "shipping" || parts[index] === "billing")) {
    index++;
  }
  return index;
}

/** Consumes an optional contact token and its following field name; returns -1 when invalid. */
function consumeContactToken(parts, index) {
  if (index >= parts.length || !CONTACT_TOKENS.has(parts[index])) {
    return index;
  }
  if (index + 1 >= parts.length || !CONTACT_FIELD_NAMES.has(parts[index + 1])) {
    return -1;
  }
  return index + 1;
}

/** Tells whether an element is keyboard-focusable when it has no explicit tabindex. */
function isKeyboardFocusable(element) {
  const tag = element.tagName;
  let focusable = tag === "button" || tag === "input" || tag === "select" || tag === "textarea"
    || tag === "summary";
  if (tag === "a" || tag === "area") {
    focusable = element.hasAttribute("href");
  }
  return focusable;
}

/** Tells whether an input is a hidden input, which is never reachable by keyboard. */
function isHiddenInput(element) {
  const type = element.getAttribute("type");
  return type !== null && element.tagName === "input" && type.trim().toLowerCase() === "hidden";
}

/** Builds the target-size finding for one element, or undefined when it passes. */
function targetSizeFinding(element, context) {
  const style = element.getAttribute("style");
  const width = styleValue(style, "width");
  const height = styleValue(style, "height");
  const widthPixels = pixelValue(width);
  const heightPixels = pixelValue(height);
  if (widthPixels !== null && widthPixels < SMALLEST_TARGET) {
    return finding(targetSize, A11yStatus.Failed, context, element,
      `This target is ${widthPixels} pixels wide, below the 24 WCAG requires. Make it at least 24 by 24 pixels.`);
  }
  if (heightPixels !== null && heightPixels < SMALLEST_TARGET) {
    return finding(targetSize, A11yStatus.Failed, context, element,
      `This target is ${heightPixels} pixels tall, below the 24 WCAG requires. Make it at least 24 by 24 pixels.`);
  }
  if (hasOtherUnit(width) || hasOtherUnit(height)) {
    return finding(targetSize, A11yStatus.NeedsReview, context, element,
      "This target is sized in a unit HTML cannot measure here. Check that it is at least 24 by 24 CSS pixels once the stylesheet applies.");
  }
  if (widthPixels !== null || heightPixels !== null) {
    return undefined;
  }
  if (hasAdjacentLinksWithoutSize(element.parent)) {
    return finding(targetSize, A11yStatus.NeedsReview, context, element,
      "This link sits in a row of links with no inline size. Check that each one is at least 24 by 24 CSS pixels.");
  }
  return undefined;
}

/** Tells whether a parent holds an adjacent row of links with no inline size. */
function hasAdjacentLinksWithoutSize(parent) {
  if (parent === null || !["li", "ul", "ol", "menu"].includes(parent.tagName)) {
    return false;
  }
  const links = subtree(parent).filter((entry) => entry.tagName === "a" && entry.hasAttribute("href")).length;
  return links >= ADJACENT_LINK_COUNT;
}

/** Splits a table's cells into rows, in document order. */
function tableRows(table) {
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
  return rows;
}

/** Tells whether a header cell has a data cell in its row or its column. */
function headerCellHasDataCell(rows, r, c) {
  for (let rr = 0; rr < rows.length; rr++) {
    for (let cc = 0; cc < rows[rr].length; cc++) {
      if (rows[rr][cc].tagName === "td" && (rr === r || cc === c)) {
        return true;
      }
    }
  }
  return false;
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

  pageRule(areaAlt, (document, context) => elements(document, "area")
    .filter((area) => area.hasAttribute("href"))
    .map((area) => {
      const name = computedName(document, area);
      if (name.name.length > 0) {
        return null;
      }
      const message = "This area of the image map has no name, so a screen reader cannot say where it goes. Add alt text or an aria-label.";
      return name.dynamic
        ? finding(areaAlt, A11yStatus.NeedsReview, context, area, `${message} The page may fill the name in at run time, so check it in a browser.`)
        : finding(areaAlt, A11yStatus.Failed, context, area, message);
    })
    .filter((entry) => entry !== null)),

  pageRule(ariaAllowedRole, (document, context) => document.allElements
    .filter((element) => !isHidden(element))
    .map((element) => {
      const role = roleOf(element);
      if (role.length === 0) {
        return null;
      }
      const allowed = allowedRoles(element);
      if (allowed === null || allowed.includes(role)) {
        return null;
      }
      return finding(ariaAllowedRole, A11yStatus.Failed, context, element,
        `The role "${role}" is not allowed on <${element.tagName}>, so a screen reader may ignore it. Remove the role or use one the element may take.`);
    })
    .filter((entry) => entry !== null)),

  pageRule(ariaHiddenFocusable, (document, context) => document.allElements
    .filter((element) => insideAriaHidden(element) && isReachable(element))
    .map((element) => finding(ariaHiddenFocusable, A11yStatus.Failed, context, element,
      "This control is inside a part of the page marked aria-hidden=\"true\", but a keyboard can still reach it, so focus disappears for a screen reader user. Remove aria-hidden or take the control out of the tab order."))),

  pageRule(ariaRequiredAttr, (document, context) => {
    const findings = [];
    for (const element of document.allElements) {
      if (auditSkip(element)) {
        continue;
      }
      const role = roleOf(element);
      if (role === "checkbox" && checkboxNeedsNoAriaChecked(element)) {
        continue;
      }
      const required = ARIA_REQUIRED.get(role) ?? [];
      for (const name of required) {
        if (element.hasAttribute(name)) {
          continue;
        }
        findings.push(finding(ariaRequiredAttr, A11yStatus.Failed, context, element,
          `The role "${role}" needs ${name}, and it is missing, so a screen reader cannot read the element. Add it or remove the role.`));
      }
    }
    return findings;
  }),

  pageRule(ariaValidAttr, (document, context) => findBadAriaAttributes(
    document, context, ariaValidAttr,
    (name) => !ARIA_KINDS.has(name),
    (name) => `The attribute "${name}" is not a WAI-ARIA 1.2 attribute, so a screen reader ignores it. Remove it or use the real name.`)),

  pageRule(ariaValidAttrValue, (document, context) => findBadAriaAttributes(
    document, context, ariaValidAttrValue,
    (name, attribute, page) => ARIA_KINDS.has(name)
      && !isValidAriaValue(ARIA_KINDS.get(name), name, attribute.value, page),
    (name, attribute) => `The value "${attribute.value.trim()}" is not allowed for ${name}. A screen reader misreads the element, so use a value its type allows.`)),

  pageRule(autocompleteValid, (document, context) => document.allElements
    .filter((element) => (element.tagName === "input" || element.tagName === "select" || element.tagName === "textarea")
      && !isHidden(element))
    .map((element) => {
      const autocomplete = element.getAttribute("autocomplete");
      if (autocomplete === null || isAutocompleteValid(autocomplete)) {
        return null;
      }
      return finding(autocompleteValid, A11yStatus.Failed, context, element,
        `The autocomplete value "${autocomplete.trim()}" is not an HTML autofill name, so a browser cannot fill the field for the person. Use a name such as email, name or postal-code.`);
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
      if (isNotFocusableOrHidden(element)) {
        continue;
      }
      if (landmarkRole(element) === "main") {
        return [];
      }
      focusable++;
      if (focusable > FOCUSABLE_SEARCH_LIMIT) {
        break;
      }
      if (linksToPageTarget(element, document)) {
        return [];
      }
    }
    if (pageHasMainLandmark(document)) {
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

  pageRule(emptyLink, (document, context) => elements(document, "a")
    .filter((link) => !link.hasAttribute("href") && !link.hasAttribute("role") && !link.hasAttribute("name")
      && !link.hasAttribute("id") && link.textContent().length === 0)
    .map((link) => finding(emptyLink, A11yStatus.Failed, context, link,
      "This anchor has no link text and no address, so a keyboard user can land on nothing. Delete it or give it a destination and text."))),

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

  pageRule(htmlLangValid, (document, context) => document.allElements
    .filter((element) => {
      const lang = element.getAttribute("lang");
      return lang !== null && lang.trim().length > 0 && !LANGUAGE_TAG.test(lang.trim());
    })
    .map((element) => {
      const lang = element.getAttribute("lang").trim();
      return finding(htmlLangValid, A11yStatus.Failed, context, element,
        `The lang value "${lang}" is not a language tag such as en or en-GB, so a screen reader cannot pick a voice.`);
    })),

  pageRule(imgAlt, (document, context) => elements(document, "img")
    .filter((image) => {
      const role = image.getAttribute("role");
      if (role === null) {
        return true;
      }
      const trimmed = role.trim().toLowerCase();
      return trimmed !== "presentation" && trimmed !== "none";
    })
    .filter((image) => {
      const alt = image.getAttribute("alt");
      return alt === null || (alt.length > 0 && alt.trim().length === 0);
    })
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

  pageRule(labelContentNameMismatch, (document, context) => document.allElements
    .filter((element) => isNamedControl(element) && !isHidden(element))
    .filter((element) => element.hasAttribute("aria-label") || element.hasAttribute("aria-labelledby"))
    .map((element) => {
      const visible = normalizeName(element.textContent());
      if (visible.length === 0) {
        return null;
      }
      const name = computedName(document, element).name;
      if (normalizeName(name).includes(visible)) {
        return null;
      }
      return finding(labelContentNameMismatch, A11yStatus.Failed, context, element,
        `The name "${name}" does not hold the words "${element.textContent()}" that the control shows, so a person who speaks the label cannot start it. Start the name with those words.`);
    })
    .filter((entry) => entry !== null)),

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
      if (!isViewportMeta(meta)) {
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
        const issue = viewportFinding(meta, context, pair[0].trim().toLowerCase(), pair[1].trim());
        if (issue !== null) {
          findings.push(issue);
        }
      }
    }
    return findings;
  }),

  pageRule(objectAlt, (document, context) => elements(document, "object")
    .map((element) => {
      const name = computedName(document, element);
      if (name.name.length > 0 || element.textContent().length > 0) {
        return null;
      }
      const message = "This embedded file has no name and no text, so a screen reader gives no idea what it holds. Add a title, an aria-label or a short text description.";
      return name.dynamic
        ? finding(objectAlt, A11yStatus.NeedsReview, context, element, `${message} The page may fill the name in at run time, so check it in a browser.`)
        : finding(objectAlt, A11yStatus.Failed, context, element, message);
    })
    .filter((entry) => entry !== null)),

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
      if (isOwnTextEmpty(element)) {
        continue;
      }
      if (isNonTextElement(element)) {
        continue;
      }
      if (isAnchorToPage(element)) {
        continue;
      }
      if (!textOutsideLandmarks(element)) {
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
        if (!FORM_CONTROL_TAGS.has(element.tagName)) {
          continue;
        }
        const key = controlKey(document, element);
        if (key.length > 0 && seen.has(key)) {
          findings.push(finding(redundantEntry, A11yStatus.NeedsReview, context, element,
            `This form asks for "${key}" a second time. Check that a person does not have to type it again, or fill it in for them.`));
          continue;
        }
        if (key.length > 0) {
          seen.add(key);
        }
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
      const result = targetSizeFinding(element, context);
      if (result !== undefined) {
        findings.push(result);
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
      const rows = tableRows(table);
      for (let r = 0; r < rows.length; r++) {
        for (let c = 0; c < rows[r].length; c++) {
          if (rows[r][c].tagName !== "th") {
            continue;
          }
          if (!headerCellHasDataCell(rows, r, c)) {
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
