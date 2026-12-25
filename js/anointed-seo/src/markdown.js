// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

const CHROME_TAGS = ["script", "style", "nav", "header", "footer", "aside", "form", "noscript", "template", "svg"];

/** Markdown content type, matching MarkdownNegotiation.MarkdownContentType. */
export const MARKDOWN_CONTENT_TYPE = "text/markdown; charset=utf-8";

/** HTML content type, matching MarkdownNegotiation.HtmlContentType. */
export const HTML_CONTENT_TYPE = "text/html; charset=utf-8";

/**
 * Converts HTML to clean Markdown for agents: headings, paragraphs, links, lists, tables, emphasis, code and JSON-LD
 * facts are kept; nav, header, footer, aside, form, script, style and svg chrome is dropped. The scanner is tolerant
 * and uses no external parser.
 *
 * @param {string} html
 * @returns {string}
 */
export function htmlToMarkdown(html) {
  if (typeof html !== "string" || html.trim() === "") {
    return "";
  }
  const jsonLd = extractJsonLd(html);
  let body = removeComments(html);
  for (const tag of CHROME_TAGS) {
    body = removeElement(body, tag);
  }
  const renderer = new Renderer();
  renderer.render(body);
  let markdown = normalize(renderer.result);
  if (jsonLd.length > 0) {
    const facts = ["## Structured data", ...jsonLd.map((block) => "```json\n" + block + "\n```")].join("\n\n");
    markdown = markdown ? `${markdown}\n\n${facts}` : facts;
  }
  return markdown;
}

/**
 * True when the Accept header prefers Markdown over HTML. A bare wildcard does not.
 *
 * @param {string} [acceptHeader]
 * @returns {boolean}
 */
export function acceptsMarkdown(acceptHeader) {
  if (typeof acceptHeader !== "string" || acceptHeader.trim() === "") {
    return false;
  }
  let markdown = 0;
  let html = 0;
  for (const range of acceptHeader.split(",")) {
    const parts = range.split(";");
    let media = parts[0].trim().toLowerCase();
    let quality = 1;
    for (const parameter of parts.slice(1)) {
      const trimmed = parameter.trim();
      if (trimmed.toLowerCase().startsWith("q=")) {
        const parsed = Number.parseFloat(trimmed.slice(2));
        if (!Number.isNaN(parsed)) {
          quality = parsed;
        }
      }
    }
    if (media === "text/markdown" || media === "text/x-markdown") {
      markdown = Math.max(markdown, quality);
    } else if (media === "text/html") {
      html = Math.max(html, quality);
    } else if (media === "text/*" || media === "*/*") {
      markdown = Math.max(markdown, quality);
      html = Math.max(html, quality);
    }
  }
  return markdown > 0 && markdown > html;
}

/** Strips a query string and fragment and makes sure the path starts with a slash. */
export function normalizePath(path) {
  if (typeof path !== "string" || path.trim() === "") {
    return "/";
  }
  let value = path.trim();
  const query = value.indexOf("?");
  if (query >= 0) {
    value = value.slice(0, query);
  }
  const fragment = value.indexOf("#");
  if (fragment >= 0) {
    value = value.slice(0, fragment);
  }
  if (value === "") {
    return "/";
  }
  return value.startsWith("/") ? value : `/${value}`;
}

/** The outcome of {@link handleMarkdown}. */
export class MarkdownResponse {
  constructor(statusCode, body, contentType, handled) {
    this.statusCode = statusCode;
    this.body = body;
    this.contentType = contentType;
    this.handled = handled;
  }

  /** Content negotiated on Accept, so it is always the header name. */
  get vary() {
    return "Accept";
  }
}

function requestMethod(request) {
  return (request.method || "GET").toUpperCase();
}

function isHandledMethod(method) {
  return method === "GET" || method === "HEAD";
}

function isMarkdownPath(path) {
  return path.length > 3 && path.toLowerCase().endsWith(".md");
}

function ensureLeadingSlash(target) {
  return target.startsWith("/") ? target : `/${target}`;
}

/**
 * Handles one request, returning either the Markdown response or a pass-through result.
 *
 * @param {{ method?: string, path?: string, accept?: string, htmlFor: (path: string) => string | null | undefined }} request
 * @returns {MarkdownResponse}
 */
export function handleMarkdown(request) {
  if (!request || typeof request.htmlFor !== "function") {
    throw new TypeError("handleMarkdown() needs an htmlFor(path) function.");
  }
  const method = requestMethod(request);
  if (!isHandledMethod(method)) {
    return new MarkdownResponse(405, "Method Not Allowed", "text/plain; charset=utf-8", true);
  }

  const path = normalizePath(request.path);
  const markdownPath = isMarkdownPath(path);
  const target = ensureLeadingSlash(markdownPath ? path.slice(0, -3) : path);

  if (!markdownPath && !acceptsMarkdown(request.accept)) {
    return new MarkdownResponse(200, "", HTML_CONTENT_TYPE, false);
  }

  const html = request.htmlFor(target);
  if (html === null || html === undefined) {
    return new MarkdownResponse(404, "Not Found", "text/plain; charset=utf-8", true);
  }
  return new MarkdownResponse(200, htmlToMarkdown(html), MARKDOWN_CONTENT_TYPE, true);
}

/**
 * Express/Connect middleware. Serves the Markdown representation when the client asks for it and calls next()
 * otherwise.
 *
 * @param {{ htmlFor: (path: string) => string | null | undefined }} options
 * @returns {(req: any, res: any, next: () => void) => void}
 */
export function createExpressHandler(options) {
  if (!options || typeof options.htmlFor !== "function") {
    throw new TypeError("createExpressHandler() needs an htmlFor(path) function.");
  }
  return function markdownForAgents(req, res, next) {
    const requestPath = typeof req.path === "string" ? req.path : String(req.url || "/");
    const accept = req.headers ? req.headers.accept : undefined;
    const response = handleMarkdown({
      method: req.method,
      path: requestPath,
      accept,
      htmlFor: options.htmlFor,
    });
    if (!response.handled) {
      next();
      return;
    }
    res.setHeader("Vary", response.vary);
    res.setHeader("Content-Type", response.contentType);
    res.statusCode = response.statusCode;
    res.end(response.body);
  };
}

/**
 * Framework-neutral handler for Next.js App Router and any fetch runtime. Returns a Response when it owns the
 * request, or null so the caller continues with its HTML route.
 *
 * @param {{ htmlFor: (path: string) => string | null | undefined }} options
 * @returns {(request: Request) => Promise<Response | null>}
 */
export function createWebHandler(options) {
  if (!options || typeof options.htmlFor !== "function") {
    throw new TypeError("createWebHandler() needs an htmlFor(path) function.");
  }
  return async function markdownForAgents(request) {
    const url = new URL(request.url);
    const response = handleMarkdown({
      method: request.method,
      path: url.pathname,
      accept: request.headers.get("accept") || undefined,
      htmlFor: options.htmlFor,
    });
    if (!response.handled) {
      return null;
    }
    return new Response(response.body, {
      status: response.statusCode,
      headers: {
        "Content-Type": response.contentType,
        Vary: response.vary,
      },
    });
  };
}

function extractJsonLd(html) {
  const lower = html.toLowerCase();
  const blocks = [];
  let index = 0;
  while (index < html.length) {
    const block = jsonLdBlockAt(lower, html, index);
    if (!block) {
      break;
    }
    if (block.content !== null) {
      blocks.push(block.content);
    }
    index = block.nextIndex;
  }
  return blocks;
}

function jsonLdBlockAt(lower, html, index) {
  const start = lower.indexOf("<script", index);
  if (start < 0) {
    return null;
  }
  const openEnd = html.indexOf(">", start);
  if (openEnd < 0) {
    return null;
  }
  const close = lower.indexOf("</script", openEnd);
  const contentEnd = close < 0 ? html.length : close;
  let nextIndex = html.length;
  if (close >= 0) {
    const closeEnd = html.indexOf(">", close);
    nextIndex = closeEnd < 0 ? html.length : closeEnd + 1;
  }
  const isJsonLd = html.slice(start, openEnd + 1).toLowerCase().includes("application/ld+json");
  let content = null;
  if (isJsonLd) {
    const value = html.slice(openEnd + 1, contentEnd).trim();
    if (value) {
      content = value;
    }
  }
  return { content, nextIndex };
}

function removeComments(html) {
  let out = "";
  let index = 0;
  while (index < html.length) {
    const start = html.indexOf("<!--", index);
    if (start < 0) {
      out += html.slice(index);
      break;
    }
    out += html.slice(index, start);
    const end = html.indexOf("-->", start + 4);
    index = end < 0 ? html.length : end + 3;
  }
  return out;
}

function removeElement(html, tag) {
  const lower = html.toLowerCase();
  const open = `<${tag}`;
  const close = `</${tag}`;
  let out = "";
  let index = 0;
  while (index < html.length) {
    const start = lower.indexOf(open, index);
    if (start < 0) {
      out += html.slice(index);
      break;
    }
    const after = start + open.length;
    if (after < html.length && !/[>/\s]/.test(html[after])) {
      out += html.slice(index, after);
      index = after;
      continue;
    }
    const openEnd = html.indexOf(">", start);
    if (openEnd > start && html[openEnd - 1] === "/") {
      out += html.slice(index, start);
      index = openEnd + 1;
      continue;
    }

    out += html.slice(index, start);
    index = skipElement(html, lower, open, close, after);
  }
  return out;
}

function skipElement(html, lower, open, close, index) {
  let depth = 1;
  let cursor = index;
  while (depth > 0 && cursor < html.length) {
    const nextOpen = lower.indexOf(open, cursor);
    const nextClose = lower.indexOf(close, cursor);
    if (nextClose < 0) {
      return html.length;
    }
    if (nextOpen >= 0 && nextOpen < nextClose) {
      depth += 1;
      cursor = nextOpen + open.length;
    } else {
      depth -= 1;
      const closeEnd = html.indexOf(">", nextClose);
      cursor = closeEnd < 0 ? html.length : closeEnd + 1;
    }
  }
  return cursor;
}

function parseTag(raw) {
  let tag = raw.trim();
  if (!tag) {
    return null;
  }
  let closing = tag.startsWith("/");
  if (closing) {
    tag = tag.slice(1).trim();
  }
  if (tag.endsWith("/")) {
    tag = tag.slice(0, -1).trim();
  }
  const match = /^[a-zA-Z0-9!-]+/.exec(tag);
  const name = (match ? match[0] : tag).toLowerCase();
  const attributes = match ? tag.slice(match[0].length) : "";
  return { name, attributes, closing };
}

const OPENING_HANDLERS = {
  h1: "openHeading",
  h2: "openHeading",
  h3: "openHeading",
  h4: "openHeading",
  h5: "openHeading",
  h6: "openHeading",
  p: "openBlockContainer",
  div: "openBlockContainer",
  section: "openBlockContainer",
  article: "openBlockContainer",
  main: "openBlockContainer",
  strong: "openStrong",
  b: "openStrong",
  em: "openEm",
  i: "openEm",
  code: "openCode",
  pre: "openPre",
  blockquote: "openBlockquote",
  br: "openBr",
  hr: "openHr",
  img: "openImg",
  ul: "openList",
  ol: "openList",
  li: "openListItem",
  a: "openLink",
  table: "openTable",
  tr: "openTableRow",
  td: "openTableCell",
  th: "openTableCell",
};

const CLOSING_HANDLERS = {
  h1: "closeHeading",
  h2: "closeHeading",
  h3: "closeHeading",
  h4: "closeHeading",
  h5: "closeHeading",
  h6: "closeHeading",
  p: "closeBlockContainer",
  div: "closeBlockContainer",
  section: "closeBlockContainer",
  article: "closeBlockContainer",
  main: "closeBlockContainer",
  strong: "closeStrong",
  b: "closeStrong",
  em: "closeEm",
  i: "closeEm",
  code: "closeCode",
  pre: "closePre",
  blockquote: "closeBlockquote",
  ul: "closeList",
  ol: "closeList",
  li: "closeListItem",
  a: "closeLink",
  table: "closeTable",
  tr: "closeTableRow",
  td: "closeTableCell",
  th: "closeTableCell",
};

function normalize(markdown) {
  const lines = markdown.replace(/\r\n/g, "\n").replace(/\r/g, "\n").split("\n");
  const kept = [];
  let blank = false;
  for (const line of lines) {
    const trimmed = line.trimEnd();
    if (trimmed === "") {
      blank = kept.length > 0;
      continue;
    }
    if (blank) {
      kept.push("");
      blank = false;
    }
    kept.push(trimmed);
  }
  return kept.join("\n");
}

class Renderer {
  constructor() {
    this.out = "";
    this.cell = "";
    this.cells = [];
    this.lists = [];
    this.links = [];
    this.inCell = false;
    this.inPre = false;
    this.tableRows = 0;
  }

  get result() {
    return this.out;
  }

  render(html) {
    let index = 0;
    while (index < html.length) {
      const lt = html.indexOf("<", index);
      if (lt < 0) {
        this.appendText(html.slice(index));
        break;
      }
      if (lt > index) {
        this.appendText(html.slice(index, lt));
      }
      const gt = html.indexOf(">", lt + 1);
      if (gt < 0) {
        break;
      }
      this.handleTag(html.slice(lt + 1, gt));
      index = gt + 1;
    }
  }

  handleTag(raw) {
    const parsed = parseTag(raw);
    if (!parsed) {
      return;
    }
    if (parsed.closing) {
      this.handleCloseTag(parsed.name);
      return;
    }
    this.handleOpenTag(parsed.name, parsed.attributes);
  }

  handleOpenTag(name, attributes) {
    const method = OPENING_HANDLERS[name];
    if (method) {
      this[method](name, attributes);
    }
  }

  handleCloseTag(name) {
    const method = CLOSING_HANDLERS[name];
    if (method) {
      this[method](name);
    }
  }

  openHeading(name) {
    this.ensureBreak(2);
    this.appendInline(`${"#".repeat(Number(name[1]))} `);
  }

  openBlockContainer() {
    this.ensureBreak(2);
  }

  openStrong() {
    this.appendInline("**");
  }

  openEm() {
    this.appendInline("*");
  }

  openCode() {
    if (!this.inPre) {
      this.appendInline("`");
    }
  }

  openBr() {
    this.appendInline("\n");
  }

  openHr() {
    this.ensureBreak(2);
    this.appendLine("---");
    this.ensureBreak(2);
  }

  openImg(name, attributes) {
    const alt = attribute(attributes, "alt") || "";
    const src = attribute(attributes, "src");
    if (src) {
      this.appendInline(`![${alt}](${src})`);
    }
  }

  openPre() {
    this.ensureBreak(2);
    this.appendLine("```");
    this.inPre = true;
  }

  openBlockquote() {
    this.ensureBreak(2);
    this.appendInline("> ");
  }

  openList(name) {
    this.ensureBreak(this.lists.length === 0 ? 2 : 1);
    this.lists.push({ ordered: name === "ol", counter: 0 });
  }

  openListItem() {
    this.ensureBreak(this.lists.length === 0 ? 2 : 1);
    const list = this.lists[this.lists.length - 1];
    const indent = " ".repeat(Math.max(0, this.lists.length - 1) * 2);
    let marker = "- ";
    if (list && list.ordered) {
      list.counter += 1;
      marker = `${list.counter}. `;
    }
    this.appendInline(indent + marker);
  }

  openLink(name, attributes) {
    this.links.push(attribute(attributes, "href") || "");
    this.appendInline("[");
  }

  openTable() {
    this.tableRows = 0;
    this.ensureBreak(2);
  }

  openTableRow() {
    this.cells = [];
  }

  openTableCell() {
    this.cell = "";
    this.inCell = true;
  }

  closeHeading() {
    this.ensureBreak(2);
  }

  closeBlockContainer() {
    this.ensureBreak(2);
  }

  closeStrong() {
    this.appendInline("**");
  }

  closeEm() {
    this.appendInline("*");
  }

  closeCode() {
    if (!this.inPre) {
      this.appendInline("`");
    }
  }

  closePre() {
    this.ensureBreak(1);
    this.appendLine("```");
    this.ensureBreak(2);
    this.inPre = false;
  }

  closeBlockquote() {
    this.ensureBreak(2);
  }

  closeList() {
    if (this.lists.length > 0) {
      this.lists.pop();
    }
    this.ensureBreak(2);
  }

  closeListItem() {
    this.ensureBreak(1);
  }

  closeLink() {
    const href = this.links.length > 0 ? this.links.pop() : "";
    this.appendInline(href ? `](${href})` : "]");
  }

  closeTable() {
    this.ensureBreak(2);
  }

  closeTableRow() {
    this.endRow();
  }

  closeTableCell() {
    this.cells.push(this.cell.trim());
    this.cell = "";
    this.inCell = false;
  }

  endRow() {
    if (this.cells.length === 0) {
      return;
    }
    this.ensureBreak(1);
    this.appendLine(`| ${this.cells.map((cell) => cell.replace(/\|/g, "/")).join(" | ")} |`);
    if (this.tableRows === 0) {
      this.appendLine(`|${" --- |".repeat(this.cells.length)}`);
    }
    this.tableRows += 1;
    this.cells = [];
  }

  appendText(raw) {
    let text = decode(raw);
    if (!this.inPre) {
      text = text.replace(/\s+/g, " ");
    }
    if (!text) {
      return;
    }
    if (!this.inPre && !this.inCell && this.out.length > 0) {
      const last = this.out[this.out.length - 1];
      if (last === "\n" || last === " ") {
        text = text.replace(/^ +/, "");
      }
    }
    if (this.inCell) {
      this.cell += text;
    } else {
      this.out += text;
    }
  }

  appendInline(text) {
    if (this.inCell) {
      this.cell += text;
    } else {
      this.out += text;
    }
  }

  appendLine(text) {
    this.appendInline(text);
    this.appendInline("\n");
  }

  ensureBreak(count) {
    if (this.inCell || this.out.length === 0) {
      return;
    }
    let end = this.out.length;
    while (end > 0 && (this.out[end - 1] === "\n" || this.out[end - 1] === " ")) {
      end -= 1;
    }
    if (end === 0) {
      this.out = "";
      return;
    }
    this.out = this.out.slice(0, end) + "\n".repeat(count);
  }
}

function attribute(attributes, name) {
  const lower = attributes.toLowerCase();
  let index = 0;
  while (index < attributes.length) {
    const found = lower.indexOf(name, index);
    if (found < 0) {
      return null;
    }
    const after = found + name.length;
    if (after < attributes.length && !/[=\s]/.test(attributes[after])) {
      index = after;
      continue;
    }
    const equals = attributes.indexOf("=", after);
    if (equals < 0) {
      return null;
    }
    const valueStart = skipWhitespace(attributes, equals + 1);
    if (valueStart >= attributes.length) {
      return null;
    }
    const quote = attributes[valueStart];
    if (quote === '"' || quote === "'") {
      return readQuotedValue(attributes, valueStart);
    }
    return readUnquotedValue(attributes, valueStart);
  }
  return null;
}

function skipWhitespace(attributes, index) {
  while (index < attributes.length && /\s/.test(attributes[index])) {
    index += 1;
  }
  return index;
}

function readQuotedValue(attributes, valueStart) {
  const quote = attributes[valueStart];
  const end = attributes.indexOf(quote, valueStart + 1);
  if (end < 0) {
    return null;
  }
  return attributes.slice(valueStart + 1, end);
}

function readUnquotedValue(attributes, valueStart) {
  let valueEnd = valueStart;
  while (valueEnd < attributes.length && !/[\s>]/.test(attributes[valueEnd])) {
    valueEnd += 1;
  }
  return attributes.slice(valueStart, valueEnd);
}

function decode(text) {
  if (!text.includes("&")) {
    return text;
  }
  return text.replace(/&(#x?[0-9a-fA-F]+|[a-zA-Z]+);/g, (whole, entity) => {
    const named = {
      amp: "&",
      lt: "<",
      gt: ">",
      quot: '"',
      apos: "'",
      nbsp: " ",
      mdash: "\u2014",
      ndash: "\u2013",
      hellip: "\u2026",
    };
    if (Object.prototype.hasOwnProperty.call(named, entity)) {
      return named[entity];
    }
    if (entity.startsWith("#")) {
      const hex = entity[1] === "x" || entity[1] === "X";
      const code = Number.parseInt(hex ? entity.slice(2) : entity.slice(1), hex ? 16 : 10);
      if (Number.isFinite(code) && code > 0 && code <= 0x10ffff) {
        return String.fromCodePoint(code);
      }
    }
    return whole;
  });
}
