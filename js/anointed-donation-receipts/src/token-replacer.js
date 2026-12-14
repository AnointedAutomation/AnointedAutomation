// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Replaces `{name}` tokens in a statement text with the values the caller supplies, the way the .NET
 * `TokenReplacer` does: every occurrence of every token is replaced, and a token no value names is left as it is, so a
 * funder's own placeholder never disappears from a sentence unnoticed.
 */
export class TokenReplacer {
  /**
   * @param {Record<string, string>} tokens The token names, without braces, and their values. At least one.
   * @throws {TypeError} The map is missing or not a plain object, a name is blank, or a value is not a string.
   */
  constructor(tokens) {
    if (tokens === null || typeof tokens !== "object" || Array.isArray(tokens)) {
      throw new TypeError("TokenReplacer needs an object of token values.");
    }

    const names = Object.keys(tokens);
    if (names.length === 0) {
      throw new TypeError("TokenReplacer needs at least one token.");
    }
    for (const name of names) {
      if (name.trim() === "") {
        throw new TypeError("A token name must not be blank.");
      }
      if (typeof tokens[name] !== "string") {
        throw new TypeError(`The token {${name}} needs a text value.`);
      }
    }

    this.tokens = Object.freeze({ ...tokens });
    Object.freeze(this);
  }

  /**
   * Replaces every occurrence of every token in the text, in the order the tokens were given.
   *
   * @param {string} text The statement text. Not empty.
   * @returns {string} The text with the known tokens replaced.
   * @throws {TypeError} The text is not a string.
   */
  replace(text) {
    if (typeof text !== "string") {
      throw new TypeError("TokenReplacer.replace needs text.");
    }

    let replaced = text;
    for (const [name, value] of Object.entries(this.tokens)) {
      replaced = replaced.replaceAll(`{${name}}`, value);
    }
    return replaced;
  }
}
