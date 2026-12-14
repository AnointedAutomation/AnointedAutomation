// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * A renderer that hands an already rendered HTML document to the caller as UTF-8 bytes, so a service that writes a
 * file or an HTTP body does not re-encode the text and cannot change a byte. It is the port of the .NET
 * `PassThroughHtmlRenderer`: the document is the template's output, unchanged.
 */
export class PassThroughHtmlRenderer {
  /**
   * Encodes the HTML document as UTF-8.
   *
   * @param {string} html The rendered document. Not empty.
   * @returns {Uint8Array} The UTF-8 bytes of the document, with no byte order mark and no newline added.
   * @throws {TypeError} The text is not a string, or is empty.
   */
  render(html) {
    if (typeof html !== "string") {
      throw new TypeError("PassThroughHtmlRenderer.render needs HTML text.");
    }
    if (html.length === 0) {
      throw new TypeError("PassThroughHtmlRenderer.render needs HTML text, not an empty string.");
    }
    return new TextEncoder().encode(html);
  }
}
