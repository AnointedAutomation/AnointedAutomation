// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Whether one parsed JSON-LD block is an object with a context and type, or an array of typed objects sharing a
 * context. A top-level array is valid JSON-LD and is common on landing pages.
 *
 * @param {unknown} root
 * @returns {boolean}
 */
export function isJsonLdBlock(root) {
  if (Array.isArray(root)) {
    if (root.length === 0) {
      return false;
    }
    let context = false;
    for (const item of root) {
      if (item === null || typeof item !== "object" || Array.isArray(item)) {
        return false;
      }
      if (!("@type" in item) && !("@graph" in item)) {
        return false;
      }
      if ("@context" in item || "@graph" in item) {
        context = true;
      }
    }
    return context;
  }
  return (
    root !== null
    && typeof root === "object"
    && ("@context" in root || "@graph" in root)
    && ("@type" in root || "@graph" in root)
  );
}
