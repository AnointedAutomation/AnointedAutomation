// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The dependency-free HTML parser of the kit: one forward pass over the string. It mirrors the .NET parser of
 * AnointedAutomation.A11yAudit, so both stacks read the same page into the same tree. The supported subset is in the
 * package README.
 */

const VOID_TAGS = new Set([
  "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr",
]);

const BLOCK_TAGS = new Set([
  "address", "article", "aside", "blockquote", "div", "dl", "fieldset", "footer", "form", "h1", "h2", "h3",
  "h4", "h5", "h6", "header", "hr", "main", "nav", "ol", "p", "pre", "section", "table", "ul",
]);

const SIBLING_GROUPS = new Map([
  ["li", "li"],
  ["option", "option"],
  ["tr", "tr"],
  ["td", "cell"],
  ["th", "cell"],
  ["dt", "term"],
  ["dd", "term"],
]);

const HEAD_TAGS = new Set(["base", "link", "meta", "style", "title"]);

const NAMED_ENTITIES = new Map([
  ["amp", "&"],
  ["lt", "<"],
  ["gt", ">"],
  ["quot", "\""],
  ["apos", "'"],
  ["nbsp", "\u00A0"],
  ["copy", "\u00A9"],
]);

/** One element of a parsed page: tag, attributes, children, decoded text and source position. */
export class HtmlElement {
  /**
   * @param {string} tagName The lower-case tag name.
   * @param {HtmlElement | null} parent The parent, or null for the document root.
   * @param {number} line The 1-based line of the start tag.
   * @param {number} column The 1-based column of the start tag.
   * @param {number} sourceIndex The 0-based index of the start tag's "<".
   * @param {string} startTagSource The raw source of the start tag, or "" for a synthesized element.
   */
  constructor(tagName, parent, line, column, sourceIndex, startTagSource) {
    this.tagName = tagName;
    this.parent = parent;
    this.children = [];
    this.attributes = [];
    this.ownText = "";
    this.line = line;
    this.column = column;
    this.sourceIndex = sourceIndex;
    this.startTagSource = startTagSource;
  }

  /**
   * Reads one attribute value, ignoring case, as the .NET GetAttribute does.
   * @param {string} name The attribute name.
   * @returns {string | null} The decoded value, or null when absent.
   */
  getAttribute(name) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("An attribute lookup needs a name.");
    }
    const wanted = name.toLowerCase();
    for (const attribute of this.attributes) {
      if (attribute.name.toLowerCase() === wanted) {
        return attribute.value;
      }
    }
    return null;
  }

  /**
   * @param {string} name The attribute name.
   * @returns {boolean} True when the attribute is present, whatever its value.
   */
  hasAttribute(name) {
    return this.getAttribute(name) !== null;
  }

  /**
   * The decoded text of the whole subtree, whitespace runs collapsed to one space and the ends trimmed.
   * @returns {string} The readable text.
   */
  textContent() {
    let text = "";
    let pendingSpace = false;
    const stack = [this];
    while (stack.length > 0) {
      const element = stack.pop();
      if (element.ownText.length > 0) {
        const collapsed = collapse(element.ownText, text, pendingSpace);
        text = collapsed.text;
        pendingSpace = collapsed.pendingSpace;
      }
      for (let i = element.children.length - 1; i >= 0; i--) {
        stack.push(element.children[i]);
      }
    }
    return text;
  }

  /**
   * The selector path of the element: tag names from html down, each with #id and 1-based :nth-of-type(n), joined by
   * " > ", the same path the .NET parser reports.
   * @returns {string} The path.
   */
  get path() {
    const segments = [];
    let element = this;
    while (element !== null) {
      segments.push(element.#segment());
      element = element.parent;
    }
    return segments.reverse().join(" > ");
  }

  /**
   * Renders one path segment.
   * @returns {string} For example "img#logo:nth-of-type(2)".
   */
  #segment() {
    const id = this.getAttribute("id");
    const idPart = id === null ? "" : `#${id}`;
    return `${this.tagName}${idPart}:nth-of-type(${this.#nthOfType()})`;
  }

  /**
   * @returns {number} The 1-based index among same-tag siblings.
   */
  #nthOfType() {
    if (this.parent === null) {
      return 1;
    }
    let index = 0;
    for (const child of this.parent.children) {
      if (child.tagName === this.tagName) {
        index++;
      }
      if (child === this) {
        return index;
      }
    }
    return index;
  }
}

/** A parsed page: the root html element and every element in document order. */
export class HtmlDocument {
  /**
   * @param {HtmlElement} root The root html element.
   * @param {HtmlElement[]} allElements Every element in document order, root first.
   */
  constructor(root, allElements) {
    this.root = root;
    this.allElements = allElements;
  }

  /**
   * Finds the first element in document order with an id.
   * @param {string} id The id to match exactly.
   * @returns {HtmlElement | null} The element, or null.
   */
  getElementById(id) {
    if (typeof id !== "string" || id.trim() === "") {
      throw new TypeError("An id lookup needs an id.");
    }
    for (const element of this.allElements) {
      if (element.getAttribute("id") === id) {
        return element;
      }
    }
    return null;
  }
}

/**
 * Parses HTML into a tree. Any string parses, because the parser tolerates invalid markup.
 * @param {string} html The page HTML.
 * @returns {HtmlDocument} The parsed page.
 */
export function parseHtml(html) {
  if (typeof html !== "string") {
    throw new TypeError("parseHtml() takes the page HTML as a string.");
  }
  return new TreeBuilder().build(new Tokenizer(html));
}

/** Appends text with every whitespace run turned into one space and no leading space. */
function collapse(value, text, pendingSpace) {
  let result = text;
  let space = pendingSpace;
  for (const c of value) {
    if (c === " " || c === "\t" || c === "\r" || c === "\n" || c === "\f") {
      if (result.length > 0) {
        space = true;
      }
      continue;
    }
    if (space) {
      result += " ";
      space = false;
    }
    result += c;
  }
  return { text: result, pendingSpace: space };
}

/** Tells whether a character is HTML whitespace. */
function isSpace(c) {
  return c === " " || c === "\t" || c === "\f" || c === "\r" || c === "\n";
}

/** Tells whether a character can start a tag or attribute name. */
function isNameStart(c) {
  const code = c.charCodeAt(0);
  return (code >= 65 && code <= 90) || (code >= 97 && code <= 122);
}

/** Decodes the five XML entities, nbsp, copy and the numeric references; any other name stays literal. */
function decodeEntities(text) {
  if (!text.includes("&")) {
    return text;
  }
  let decoded = "";
  let position = 0;
  while (position < text.length) {
    const c = text[position];
    if (c !== "&") {
      decoded += c;
      position++;
      continue;
    }
    const semicolon = text.indexOf(";", position + 1);
    if (semicolon < 0 || semicolon - position > 32) {
      decoded += "&";
      position++;
      continue;
    }
    const name = text.slice(position + 1, semicolon);
    const value = decodeEntity(name);
    decoded += value === null ? text.slice(position, semicolon + 1) : value;
    position = semicolon + 1;
  }
  return decoded;
}

/** Decodes one entity name, without its "&" and ";". */
function decodeEntity(name) {
  if (NAMED_ENTITIES.has(name)) {
    return NAMED_ENTITIES.get(name);
  }
  if (name.length < 2 || name[0] !== "#") {
    return null;
  }
  let code;
  if (name.length > 2 && (name[1] === "x" || name[1] === "X")) {
    code = Number.parseInt(name.slice(2), 16);
  } else {
    code = Number.parseInt(name.slice(1), 10);
  }
  if (Number.isNaN(code) || code <= 0 || code > 0x10ffff) {
    return null;
  }
  return String.fromCodePoint(code);
}

/** One forward pass over the HTML: tags, attributes, text, entities, comments and raw script and style text. */
class Tokenizer {
  /** @param {string} html The page HTML. */
  constructor(html) {
    this.html = html;
    this.lower = html.toLowerCase();
    this.index = 0;
    this.line = 1;
    this.lineCursor = 0;
    this.lastNewline = -1;
    this.rawTextTag = null;
  }

  /** @returns {object} The next token, or { kind: "eof" } at the end. */
  next() {
    for (;;) {
      const token = this.#nextToken();
      if (token !== null) {
        return token;
      }
    }
  }

  /** @returns {object|null} The next token, or null when the loop should continue. */
  #nextToken() {
    if (this.#atEof()) {
      return { kind: "eof" };
    }
    const tagStart = this.html.indexOf("<", this.index);
    if (tagStart < 0) {
      return this.#restAsText();
    }
    if (tagStart > this.index) {
      return this.#textUntil(tagStart);
    }
    const token = this.#tokenAtLessThan(tagStart);
    return token;
  }

  #atEof() {
    if (this.rawTextTag !== null && !this.#skipRawText()) {
      return true;
    }
    return this.index >= this.html.length;
  }

  #restAsText() {
    const rest = decodeEntities(this.html.slice(this.index));
    this.index = this.html.length;
    return { kind: "text", text: rest };
  }

  #textUntil(tagStart) {
    const run = decodeEntities(this.html.slice(this.index, tagStart));
    this.index = tagStart;
    return { kind: "text", text: run };
  }

  #tokenAtLessThan(tagStart) {
    if (this.lower.startsWith("<!--", tagStart)) {
      this.#skipComment(tagStart);
      return null;
    }
    if (this.lower.startsWith("<!", tagStart) || this.lower.startsWith("<?", tagStart)) {
      this.#skipDeclaration(tagStart);
      return null;
    }
    if (tagStart + 1 < this.html.length && this.html[tagStart + 1] === "/") {
      return this.#readEndTag(tagStart);
    }
    if (tagStart + 1 < this.html.length && isNameStart(this.html[tagStart + 1])) {
      return this.#readStartTag(tagStart);
    }
    this.index = tagStart + 1;
    return { kind: "text", text: "<" };
  }

  #skipComment(tagStart) {
    const commentEnd = this.html.indexOf("-->", tagStart + 4);
    this.index = commentEnd < 0 ? this.html.length : commentEnd + 3;
  }

  #skipDeclaration(tagStart) {
    const declarationEnd = this.html.indexOf(">", tagStart + 2);
    this.index = declarationEnd < 0 ? this.html.length : declarationEnd + 1;
  }

  /** Reads one tag name from position, advancing past its last character. */
  #readTagName(position) {
    const nameStart = position.value;
    while (
      position.value < this.html.length
      && !isSpace(this.html[position.value])
      && this.html[position.value] !== "/"
      && this.html[position.value] !== ">"
    ) {
      position.value++;
    }
    return this.html.slice(nameStart, position.value).toLowerCase();
  }

  #readEndTag(tagStart) {
    const position = { value: tagStart + 2 };
    const token = {
      kind: "endTag",
      name: "",
      line: 0,
      column: 0,
      sourceIndex: tagStart,
    };
    this.#locate(tagStart, token);
    token.name = this.#readTagName(position);
    const end = this.html.indexOf(">", position.value);
    this.index = end < 0 ? this.html.length : end + 1;
    return token;
  }

  #readStartTag(tagStart) {
    const position = { value: tagStart + 1 };
    const token = {
      kind: "startTag",
      name: "",
      attributes: [],
      selfClosing: false,
      line: 0,
      column: 0,
      sourceIndex: tagStart,
      startTagSource: "",
    };
    this.#locate(tagStart, token);

    token.name = this.#readTagName(position);
    this.#readAttributes(position, token);

    const tagEnd = position.value > tagStart ? position.value : tagStart + 1;
    token.startTagSource = this.html.slice(tagStart, tagEnd);
    this.index = tagEnd;

    if (token.name === "script" || token.name === "style") {
      this.rawTextTag = token.name;
    }
    return token;
  }

  /** Reads the attributes of one start tag, advancing position past its closing ">" or "/>". */
  #readAttributes(position, token) {
    while (position.value < this.html.length) {
      const c = this.html[position.value];
      if (isSpace(c)) {
        position.value++;
        continue;
      }
      if (c === ">") {
        position.value++;
        return;
      }
      if (c === "/") {
        if (position.value + 1 < this.html.length && this.html[position.value + 1] === ">") {
          token.selfClosing = true;
          position.value += 2;
          return;
        }
        position.value++;
        continue;
      }

      const attribute = this.#readAttribute(position);
      if (attribute !== null) {
        token.attributes.push(attribute);
      }
    }
  }

  /** Reads one attribute at position, advancing past it; returns null when there is no attribute name. */
  #readAttribute(position) {
    const attributeName = this.#readAttributeName(position);
    if (attributeName.length === 0) {
      return null;
    }

    const afterName = position.value;
    while (position.value < this.html.length && isSpace(this.html[position.value])) {
      position.value++;
    }
    let attributeValue = "";
    if (position.value < this.html.length && this.html[position.value] === "=") {
      position.value++;
      while (position.value < this.html.length && isSpace(this.html[position.value])) {
        position.value++;
      }
      attributeValue = this.#readAttributeValue(position);
    } else {
      position.value = afterName;
    }
    return { name: attributeName, value: attributeValue };
  }

  /** Reads one attribute name from position, advancing past its last character. */
  #readAttributeName(position) {
    const attributeStart = position.value;
    while (
      position.value < this.html.length
      && !isSpace(this.html[position.value])
      && this.html[position.value] !== "="
      && this.html[position.value] !== ">"
      && this.html[position.value] !== "/"
    ) {
      position.value++;
    }
    return this.html.slice(attributeStart, position.value);
  }

  #readAttributeValue(position) {
    if (position.value >= this.html.length) {
      return "";
    }
    const quote = this.html[position.value];
    if (quote === "\"" || quote === "'") {
      position.value++;
      const valueStart = position.value;
      while (position.value < this.html.length && this.html[position.value] !== quote) {
        position.value++;
      }
      const quoted = this.html.slice(valueStart, position.value);
      if (position.value < this.html.length) {
        position.value++;
      }
      return decodeEntities(quoted);
    }

    const start = position.value;
    while (
      position.value < this.html.length
      && !isSpace(this.html[position.value])
      && this.html[position.value] !== ">"
    ) {
      position.value++;
    }
    return decodeEntities(this.html.slice(start, position.value));
  }

  #skipRawText() {
    const marker = `</${this.rawTextTag}`;
    const found = this.lower.indexOf(marker, this.index);
    if (found < 0) {
      this.index = this.html.length;
      return false;
    }
    this.index = found;
    this.rawTextTag = null;
    return true;
  }

  #locate(position, token) {
    while (this.lineCursor < position && this.lineCursor < this.html.length) {
      if (this.html[this.lineCursor] === "\n") {
        this.line++;
        this.lastNewline = this.lineCursor;
      }
      this.lineCursor++;
    }
    token.line = this.line;
    token.column = position - this.lastNewline;
  }
}

/** Turns tokens into the tree, tolerating invalid HTML exactly as the .NET builder does. */
class TreeBuilder {
  constructor() {
    this.allElements = [];
    this.openElements = [];
    this.root = new HtmlElement("html", null, 1, 1, 0, "");
    this.rootFromSource = false;
    this.templateDepth = 0;
  }

  build(tokenizer) {
    this.allElements.push(this.root);
    this.openElements.push(this.root);

    for (;;) {
      const token = tokenizer.next();
      if (token.kind === "eof") {
        break;
      }
      this.#handle(token);
    }

    this.#synthesizeMissingElements();
    return new HtmlDocument(this.root, this.allElements);
  }

  #handle(token) {
    if (token.kind === "text") {
      if (this.templateDepth === 0) {
        this.#current().ownText += token.text;
      }
      return;
    }

    if (this.templateDepth > 0) {
      if (token.kind === "startTag" && token.name === "template") {
        this.templateDepth++;
      } else if (token.kind === "endTag" && token.name === "template") {
        this.templateDepth--;
      }
      return;
    }

    if (token.kind === "endTag") {
      this.#closeElement(token.name);
      return;
    }

    this.#openElement(token);
  }

  #openElement(token) {
    if (token.name === "template") {
      this.templateDepth = 1;
      return;
    }
    if (token.name === "html") {
      if (!this.rootFromSource) {
        this.#adoptRoot(token);
      }
      return;
    }
    if (token.name === "body") {
      this.#closeOpenElement("head");
    }
    if (BLOCK_TAGS.has(token.name)) {
      this.#closeOpenParagraph();
    }
    if (SIBLING_GROUPS.has(token.name)) {
      this.#closeOpenSibling(SIBLING_GROUPS.get(token.name));
    }

    const element = this.#buildElement(token);
    const parent = this.#current();
    parent.children.push(element);
    this.allElements.push(element);

    if (!VOID_TAGS.has(token.name) && !token.selfClosing) {
      this.openElements.push(element);
    }
  }

  /** Builds one element from a start tag, lowering attribute names unless it is foreign content. */
  #buildElement(token) {
    const foreign = token.name === "svg" || token.name === "math" || this.#insideForeignElement();
    const parent = this.#current();
    const element = new HtmlElement(
      token.name,
      parent,
      token.line,
      token.column,
      token.sourceIndex,
      token.startTagSource,
    );
    for (const attribute of token.attributes) {
      this.#addAttribute(element, foreign ? attribute.name : attribute.name.toLowerCase(), attribute.value);
    }
    return element;
  }

  #addAttribute(element, name, value) {
    for (const attribute of element.attributes) {
      if (attribute.name.toLowerCase() === name.toLowerCase()) {
        return;
      }
    }
    element.attributes.push({ name, value });
  }

  #closeElement(tagName) {
    if (tagName === "html") {
      return;
    }
    this.#closeElementByName(tagName);
  }

  #closeOpenElement(tagName) {
    this.#closeElementByName(tagName);
  }

  #closeElementByName(tagName) {
    for (let i = this.openElements.length - 1; i >= 1; i--) {
      if (this.openElements[i].tagName === tagName) {
        this.openElements.splice(i, this.openElements.length - i);
        return;
      }
    }
  }

  #closeOpenParagraph() {
    for (let i = this.openElements.length - 1; i >= 1; i--) {
      const tag = this.openElements[i].tagName;
      if (tag === "p") {
        this.openElements.splice(i, this.openElements.length - i);
        return;
      }
      if (BLOCK_TAGS.has(tag)) {
        return;
      }
    }
  }

  #closeOpenSibling(group) {
    for (let i = this.openElements.length - 1; i >= 1; i--) {
      const tag = this.openElements[i].tagName;
      if (SIBLING_GROUPS.has(tag) && SIBLING_GROUPS.get(tag) === group) {
        this.openElements.splice(i, this.openElements.length - i);
        return;
      }
      if (BLOCK_TAGS.has(tag)) {
        return;
      }
    }
  }

  #adoptRoot(token) {
    // A doctype and the whitespace around it put nothing but text before <html>, so they do not stop the adoption.
    if (this.allElements.length > 1 || this.root.ownText.trim().length > 0) {
      this.rootFromSource = true;
      return;
    }
    const leadingText = this.root.ownText;
    this.root = new HtmlElement("html", null, token.line, token.column, token.sourceIndex, token.startTagSource);
    for (const attribute of token.attributes) {
      this.#addAttribute(this.root, attribute.name.toLowerCase(), attribute.value);
    }
    this.root.ownText = leadingText;
    this.allElements = [this.root];
    this.openElements = [this.root];
    this.rootFromSource = true;
  }

  #synthesizeMissingElements() {
    let head = this.#findDirectChild(this.root, "head");
    if (head === null) {
      head = new HtmlElement("head", this.root, 1, 1, 0, "");
      this.root.children.push(head);
      this.allElements.splice(1, 0, head);
      this.#adoptTopLevelChildren(head, true);
    }

    const body = this.#findDirectChild(this.root, "body");
    if (body === null) {
      const created = new HtmlElement("body", this.root, 1, 1, 0, "");
      this.root.children.push(created);
      const at = this.allElements.indexOf(head) + 1;
      this.allElements.splice(at, 0, created);
      this.#adoptTopLevelChildren(created, false);
    }
  }

  #adoptTopLevelChildren(target, headOnly) {
    // One pass over the children: removing one at a time would be quadratic on a page with many top-level elements.
    const kept = [];
    const moved = [];
    for (const child of this.root.children) {
      const isHead = HEAD_TAGS.has(child.tagName);
      if (child === target || child.tagName === "head" || (headOnly ? !isHead : isHead)) {
        kept.push(child);
        continue;
      }
      moved.push(child);
    }

    this.root.children.length = 0;
    this.root.children.push(...kept);
    for (const child of moved) {
      child.parent = target;
      target.children.push(child);
    }
  }

  #findDirectChild(parent, tagName) {
    for (const child of parent.children) {
      if (child.tagName === tagName) {
        return child;
      }
    }
    return null;
  }

  #insideForeignElement() {
    for (const element of this.openElements) {
      if (element.tagName === "svg" || element.tagName === "math") {
        return true;
      }
    }
    return false;
  }

  #current() {
    return this.openElements[this.openElements.length - 1];
  }
}
