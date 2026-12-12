// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The one table of plain-language text per rule, written by us: what is wrong, why it matters to a real person, how a
 * content editor fixes it in a CMS, and how hard that fix is. It is the npm mirror of RulePlainText in
 * AnointedAutomation.A11yAudit, with the same words, so the two stacks print the same report. A rule id with no row
 * falls back to the finding's own message and asks for a developer, so an imported axe rule never blocks a report.
 */

/** How hard a fix is for a content editor. None is the undetermined value and a row never carries it. */
export const FixEase = Object.freeze({
  None: 0,
  Easy: 1,
  Medium: 2,
  Hard: 3,
});

/** What the report says when a rule has no row. */
export const UNKNOWN_WHY_IT_MATTERS = "Some visitors may not be able to use this part of the page.";

/** The fix the report gives when a rule has no row. */
export const UNKNOWN_HOW_TO_FIX = "Ask your developer about this one.";

/** The crawler finding ids, in the order the report lists them. */
export const CRAWLER_IDS = Object.freeze([
  "foreign-host",
  "page.not-html",
  "page.failed",
  "page.truncated",
  "robots.disallowed",
  "robots.unavailable",
]);

/**
 * Builds one checked row.
 * @param {string} ruleId The rule id the row belongs to.
 * @param {string} whatIsWrong What is wrong, in everyday language.
 * @param {string} whyItMatters The one person the problem hurts.
 * @param {string} howToFix The fix steps for a common CMS.
 * @param {number} ease One of FixEase, Easy, Medium or Hard.
 * @returns {{ruleId: string, whatIsWrong: string, whyItMatters: string, howToFix: string, ease: number}} The row.
 */
function row(ruleId, whatIsWrong, whyItMatters, howToFix, ease) {
  for (const [value, label] of [[ruleId, "rule id"], [whatIsWrong, "statement of the problem"], [whyItMatters, "person it affects"], [howToFix, "fix steps"]]) {
    if (typeof value !== "string" || value.trim() === "") {
      throw new TypeError(`A plain-language row needs its ${label}.`);
    }
  }
  if (ease !== FixEase.Easy && ease !== FixEase.Medium && ease !== FixEase.Hard) {
    throw new TypeError("A plain-language row needs a fix ease of Easy, Medium or Hard.");
  }
  return Object.freeze({ ruleId, whatIsWrong, whyItMatters, howToFix, ease });
}

/** The rows, in table order. */
const ROW_LIST = [
  // Text alternatives.
  row("area-alt",
    "A clickable area on an image map has no name.",
    "A person using a screen reader cannot tell what this part of the image does.",
    "In your page editor, open the image map and give every area a short Alt text.",
    FixEase.Easy),
  row("img-alt",
    "This photo has no description.",
    "A person using a screen reader hears only \"image\", so they miss what the photo shows.",
    "In your page editor, click the photo, open its settings and type a short description in the Alt text box.",
    FixEase.Easy),
  row("input-image-alt",
    "A picture button has no name.",
    "A person using a screen reader hears \"button\" and does not know what it does.",
    "In your page editor, open the picture button and fill in the Alternate text field.",
    FixEase.Easy),
  row("object-alt",
    "A file or a moving picture on this page has no words for a screen reader.",
    "A person using a screen reader gets no idea what this part holds.",
    "In your page editor, open the file and type a short title or a few words about it.",
    FixEase.Medium),
  row("svg-img-alt",
    "A drawing on the page has no name.",
    "A person using a screen reader hears nothing where the drawing sits.",
    "Ask your developer to give the drawing a title and a label, or add a text version of it.",
    FixEase.Hard),

  // Names of links and buttons.
  row("button-name",
    "A button has no text or label.",
    "A person using a screen reader hears \"button\" with no name and cannot use it.",
    "In your page editor, open the button and type its text, or a label when it shows only an icon.",
    FixEase.Easy),
  row("empty-link",
    "A link has no text at all.",
    "A keyboard or screen reader user can land on it and hear nothing.",
    "In your page editor, delete the empty link or type text inside it.",
    FixEase.Easy),
  row("link-name",
    "A link has no text or label.",
    "A person using a screen reader hears \"link\" with no name and cannot tell where it goes.",
    "In your page editor, open the link and type text that says where it goes.",
    FixEase.Easy),

  // Forms.
  row("form-label",
    "A form field has no label.",
    "A person using a screen reader cannot tell what to type in this field.",
    "In your page editor, open the form field and add a label that says what to enter.",
    FixEase.Easy),
  row("label-content-name-mismatch",
    "A field label does not match the text the field shows.",
    "A person who speaks a command into their computer cannot start this control.",
    "In your page editor, make the label text match the text shown on the button or field.",
    FixEase.Medium),

  // Page title and language.
  row("document-title",
    "The page has no title.",
    "A person using a screen reader hears the address instead of a page name, and browser tabs stay blank.",
    "In your page editor, open the page settings and fill in the page title.",
    FixEase.Easy),
  row("html-has-lang",
    "The page does not say which language it is in.",
    "A person using a screen reader may hear the page in the wrong accent, so it is hard to follow.",
    "Ask your developer to set the page language in the site template.",
    FixEase.Hard),
  row("html-lang-valid",
    "The page language code is not a real language.",
    "A person using a screen reader cannot pick a voice, so the page reads in the wrong accent.",
    "Ask your developer to correct the language code in the site template.",
    FixEase.Hard),

  // Frames and ARIA.
  row("frame-title",
    "An embedded frame has no title.",
    "A person using a screen reader cannot tell what the frame holds before they enter it.",
    "In your page editor, open the embedded frame and give it a title, for example \"Our map\".",
    FixEase.Medium),
  row("aria-hidden-focusable",
    "Part of the page is hidden but can still be reached with the keyboard.",
    "A keyboard user lands on something they cannot see and loses their place.",
    "Ask your developer to take this part out of the keyboard order.",
    FixEase.Hard),
  row("aria-required-attr",
    "A custom control is missing an attribute it must have.",
    "A person using a screen reader gets an incomplete control and cannot use it.",
    "Ask your developer to add the missing attribute.",
    FixEase.Hard),
  row("aria-valid-attr",
    "A custom control uses an attribute that does not exist.",
    "A screen reader ignores the bad attribute, so the control loses its meaning.",
    "Ask your developer to fix the attribute name.",
    FixEase.Hard),
  row("aria-valid-attr-value",
    "A custom control has an attribute value a screen reader cannot read.",
    "A screen reader user may not hear the state of the control, so they cannot use it.",
    "Ask your developer to correct the value.",
    FixEase.Hard),
  row("aria-allowed-role",
    "A role is set on an element that cannot take it.",
    "A screen reader may announce the wrong thing, which confuses the visitor.",
    "Ask your developer to move the role to the right element.",
    FixEase.Hard),
  row("autocomplete-valid",
    "A form field asks the browser for autofill help the wrong way.",
    "People who use autofill or voice entry cannot fill this field quickly.",
    "In your page editor, open the field and choose the right autofill value, such as Email.",
    FixEase.Medium),

  // Structure, navigation and the WCAG 2.2 additions.
  row("accessible-authentication",
    "A password field blocks a password manager or a paste.",
    "A person who cannot type easily cannot sign in.",
    "Ask your developer to allow paste and password managers on the sign-in form.",
    FixEase.Hard),
  row("blink",
    "Part of the page blinks.",
    "Blinking text is hard to read and can cause a headache or a seizure.",
    "In your page editor, remove the blinking text.",
    FixEase.Easy),
  row("bypass",
    "The page has no way to skip the menu.",
    "A keyboard user must tab through every menu link to reach the content.",
    "Ask your developer to add a \"Skip to content\" link at the top of the page.",
    FixEase.Hard),
  row("consistent-help",
    "One page has a help or contact link and another page does not.",
    "A person who needs help finds it on one page and not on the next.",
    "In your page editor, add the same help or contact link to every page.",
    FixEase.Easy),
  row("duplicate-id",
    "Two parts of the page have the same ID.",
    "A screen reader may read the wrong label for a field or a button.",
    "Ask your developer to make every ID unique.",
    FixEase.Hard),
  row("empty-heading",
    "A heading is empty.",
    "A screen reader user hears \"heading\" with no name and does not know what follows.",
    "In your page editor, type the heading text or change it to normal text.",
    FixEase.Easy),
  row("focus-not-obscured",
    "A pop-up or banner can cover the part of the page a keyboard user is on.",
    "A keyboard user cannot see where they are on the page.",
    "Ask your developer to keep sticky banners away from the part in focus.",
    FixEase.Hard),
  row("heading-order",
    "The headings jump a level, for example from Heading 2 to Heading 4.",
    "A person who moves by heading hears a list with gaps, so the page is hard to follow.",
    "In your page editor, change the level so each heading is one step below the one above it.",
    FixEase.Easy),
  row("landmark-one-main",
    "The page has no main area, or more than one.",
    "A screen reader user cannot jump straight to the page content.",
    "Ask your developer to wrap the page content in one main area.",
    FixEase.Hard),
  row("landmark-unique",
    "Two page areas have the same name.",
    "A screen reader user cannot tell one area from the other.",
    "Ask your developer to give each area a different label.",
    FixEase.Hard),
  row("link-in-text-block",
    "A link inside a sentence looks like the text around it.",
    "A person with low vision may not see that it is a link.",
    "In your page editor, underline the link or put it on its own line.",
    FixEase.Easy),
  row("list",
    "A list has something inside it that is not a list item.",
    "A screen reader may read a different number of items than the page shows.",
    "In your page editor, put only list items inside a list.",
    FixEase.Medium),
  row("listitem",
    "A list item is not inside a list.",
    "A screen reader does not announce it as part of a list.",
    "In your page editor, move the item into a bullet or number list.",
    FixEase.Easy),
  row("marquee",
    "Text scrolls or moves on its own.",
    "A person with low vision cannot keep up with text that moves.",
    "In your page editor, remove the scrolling text and show it still.",
    FixEase.Easy),
  row("meta-refresh",
    "The page reloads or moves on by itself.",
    "A person who reads slowly may lose the page before they finish.",
    "Ask your developer to remove the timer that reloads the page.",
    FixEase.Hard),
  row("meta-viewport",
    "The page blocks zoom on a phone.",
    "A person with low vision cannot make the text bigger.",
    "Ask your developer to allow zoom in the page settings.",
    FixEase.Hard),
  row("page-has-heading-one",
    "The page has no main heading.",
    "A screen reader user hears no name for the page content.",
    "In your page editor, set the main title of the page to Heading 1.",
    FixEase.Easy),
  row("redundant-entry",
    "A form asks for the same information twice.",
    "A person who forgets things must type the same detail again.",
    "In your page editor, keep one field per detail or fill the second one in for the visitor.",
    FixEase.Medium),
  row("region",
    "Some text sits outside every page area.",
    "A screen reader user who jumps between areas will miss this text.",
    "In your page editor, move the text into the main area of the page.",
    FixEase.Medium),
  row("scope-attr-valid",
    "A table header has a scope value that is not allowed.",
    "A screen reader may connect a cell to the wrong header.",
    "Ask your developer to set the header scope to row or column.",
    FixEase.Hard),
  row("skip-link-target",
    "A skip link points to a place that does not exist.",
    "A keyboard user selects it and nothing happens.",
    "Ask your developer to point the skip link at the main content.",
    FixEase.Hard),
  row("table-caption",
    "A table has no caption.",
    "A screen reader user hears an unnamed table, so they cannot tell what it holds.",
    "In your page editor, open the table settings and add a caption.",
    FixEase.Easy),
  row("tabindex",
    "A part of the page is reached before its natural place in the tab order.",
    "A keyboard user is pulled out of order and loses track.",
    "Ask your developer to remove the number from the tab order setting.",
    FixEase.Hard),
  row("target-size",
    "A button or link is too small to tap.",
    "A person with a tremor or a large finger cannot hit it on a phone.",
    "In your page editor, make the button bigger or add space around it.",
    FixEase.Medium),
  row("td-headers-attr",
    "A table cell points to a header that is not in the table.",
    "A screen reader user cannot tell which column the cell belongs to.",
    "Ask your developer to point each cell at the right header in the table.",
    FixEase.Hard),
  row("th-has-data-cells",
    "A table header has no cells under it.",
    "A screen reader user hears a header with nothing to describe.",
    "In your page editor, check the table rows and remove the empty column.",
    FixEase.Medium),

  // Crawler findings: not WCAG rules, but a person still needs the words.
  row("foreign-host",
    "A page address on another website was left out of the check.",
    "Nobody checked this page, so problems on it are not in this report.",
    "Ask your developer if that page belongs on this site.",
    FixEase.Hard),
  row("page.failed",
    "A page could not be opened.",
    "No one could read this page, so visitors cannot either.",
    "Ask your developer to fix the address or the server.",
    FixEase.Hard),
  row("page.not-html",
    "A file that is not a web page was left out of the check.",
    "Problems inside that file are not in this report.",
    "Open the file yourself and check it, for example a PDF.",
    FixEase.Medium),
  row("page.truncated",
    "A page was too long to read in full.",
    "Problems past the cut are not in this report.",
    "Ask your developer to split the page or raise the page size limit.",
    FixEase.Hard),
  row("robots.disallowed",
    "The robot rule file of the site keeps this page out of the check.",
    "Nobody checked this page, so problems on it are not in this report.",
    "Ask your developer to allow the check in the robot rule file.",
    FixEase.Hard),
  row("robots.unavailable",
    "The robot rule file could not be read, so no page was checked.",
    "The whole site is unchecked in this report.",
    "Ask your developer to fix or remove the robot rule file.",
    FixEase.Hard),

  // The ids the native rules report, which differ from the axe-core ids above.
  row("bypass-blocks",
    "The page has no way to skip the menu.",
    "A keyboard user must tab through every menu link to reach the content.",
    "Ask your developer to add a \"Skip to content\" link at the top of the page.",
    FixEase.Hard),
  row("form-control-label",
    "A form field has no label.",
    "A person using a screen reader cannot tell what to type in this field.",
    "In your page editor, open the form field and add a label that says what to enter.",
    FixEase.Easy),
  row("html-lang",
    "The page does not say which language it is in.",
    "A person using a screen reader may hear the page in the wrong accent.",
    "Ask your developer to set the page language in the site template.",
    FixEase.Hard),
  row("landmark-main",
    "The page has no main area, or more than one.",
    "A screen reader user cannot jump straight to the page content.",
    "Ask your developer to wrap the page content in one main area.",
    FixEase.Hard),
  row("page-title",
    "The page has no title.",
    "A browser tab stays blank, and a screen reader has no page name.",
    "In your page editor, open the page settings and fill in the page title.",
    FixEase.Easy),
  row("svg-name",
    "A drawing on the page has no name.",
    "A person using a screen reader hears nothing where the drawing sits.",
    "Ask your developer to give the drawing a title and a label.",
    FixEase.Hard),
  row("table-header-scope",
    "A table header does not say which cells it covers.",
    "A screen reader user cannot tell which column or row a cell belongs to.",
    "In your page editor, set the header row or column on the table.",
    FixEase.Medium),
];

/** The rows, keyed by rule id. */
const ROWS = new Map(ROW_LIST.map((entry) => [entry.ruleId, entry]));

/**
 * Tells whether a rule id has a row.
 * @param {string} ruleId The rule id to look up.
 * @returns {boolean} True when the table has a row for it.
 */
export function hasPlainText(ruleId) {
  if (typeof ruleId !== "string" || ruleId.trim() === "") {
    throw new TypeError("A plain-language lookup needs a rule id.");
  }
  return ROWS.has(ruleId);
}

/**
 * Reads the plain-language row of a rule, or the fallback row when the table has none.
 * @param {string} ruleId The rule id.
 * @param {string} fallbackWhatIsWrong The finding's own message, used when the table has no row.
 * @returns {{ruleId: string, whatIsWrong: string, whyItMatters: string, howToFix: string, ease: number}} The row.
 */
export function plainText(ruleId, fallbackWhatIsWrong) {
  if (typeof ruleId !== "string" || ruleId.trim() === "") {
    throw new TypeError("A plain-language lookup needs a rule id.");
  }
  if (typeof fallbackWhatIsWrong !== "string" || fallbackWhatIsWrong.trim() === "") {
    throw new TypeError("A plain-language lookup needs the finding message as a fallback.");
  }
  const known = ROWS.get(ruleId);
  if (known !== undefined) {
    return known;
  }
  return Object.freeze({
    ruleId,
    whatIsWrong: fallbackWhatIsWrong,
    whyItMatters: UNKNOWN_WHY_IT_MATTERS,
    howToFix: UNKNOWN_HOW_TO_FIX,
    ease: FixEase.Medium,
  });
}

/**
 * Lists every row in rule id order, so the reading-level test reads the same text the report does.
 * @returns {object[]} The rows, sorted by rule id.
 */
export function allPlainText() {
  return [...ROWS.values()].sort((left, right) => (left.ruleId < right.ruleId ? -1 : left.ruleId > right.ruleId ? 1 : 0));
}
