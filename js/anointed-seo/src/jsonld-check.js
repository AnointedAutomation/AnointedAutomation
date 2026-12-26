// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Fixed: isJsonLdBlock cyclomatic 16-><=10, cognitive 17-><=15.

function isPlainObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function hasJsonLdType(item) {
  return "@type" in item || "@graph" in item;
}

function hasJsonLdContext(item) {
  return "@context" in item || "@graph" in item;
}

function isJsonLdArrayItem(item) {
  if (!isPlainObject(item)) {
    return { valid: false, hasContext: false };
  }
  if (!hasJsonLdType(item)) {
    return { valid: false, hasContext: false };
  }
  return { valid: true, hasContext: hasJsonLdContext(item) };
}

function isJsonLdArray(root) {
  if (root.length === 0) {
    return false;
  }
  let context = false;
  for (const item of root) {
    const result = isJsonLdArrayItem(item);
    if (!result.valid) {
      return false;
    }
    if (result.hasContext) {
      context = true;
    }
  }
  return context;
}

function isJsonLdObject(root) {
  return isPlainObject(root) && hasJsonLdContext(root) && hasJsonLdType(root);
}

/**
 * Whether one parsed JSON-LD block is an object with a context and type, or an array of typed objects sharing a
 * context. A top-level array is valid JSON-LD and is common on landing pages.
 *
 * @param {unknown} root
 * @returns {boolean}
 */
export function isJsonLdBlock(root) {
  if (Array.isArray(root)) {
    return isJsonLdArray(root);
  }
  return isJsonLdObject(root);
}
