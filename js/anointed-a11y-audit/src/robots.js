// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The part of robots.txt a crawl obeys, read by RFC 9309: the group of the most specific user-agent product token that
 * matches ours, or the * group when none is named; the longest matching path wins and an Allow wins a tie; * and $ are
 * the only wildcards. The .NET RobotsRules follows the same rules, so both stacks keep out the same pages.
 */

/** The product token the kit names itself with when the user agent does not say otherwise. */
export const DEFAULT_AGENT_TOKEN = "anointed-a11y-audit";

/** The rules of a site that allows every path. */
export function allowAllRobots() {
  return { disallowAll: false, isAllowed: () => true };
}

/** The rules of a site whose robots.txt could not be read, which RFC 9309 treats as a full disallow. */
export function disallowAllRobots() {
  return { disallowAll: true, isAllowed: () => false };
}

/**
 * Parses robots.txt for one user agent.
 * @param {string} text The file text.
 * @param {string} [agentToken] The product token the crawler names itself with.
 * @returns {{disallowAll: boolean, isAllowed: (pathAndQuery: string) => boolean}} The rules of the most specific matching group.
 * @throws {TypeError} The text is not a string or the token is blank.
 */
export function parseRobots(text, agentToken = DEFAULT_AGENT_TOKEN) {
  if (typeof text !== "string") {
    throw new TypeError("Robots rules need the file text.");
  }
  if (typeof agentToken !== "string" || agentToken.trim() === "") {
    throw new TypeError("Robots rules need the product token of the crawler.");
  }

  const token = agentToken.trim().toLowerCase();
  const groups = readGroups(text);

  let bestSpecificity = 0;
  let starFound = false;
  const rules = [];
  for (const group of groups) {
    const specificity = specificityOf(group, token);
    if (specificity === 0) {
      starFound = true;
      continue;
    }
    if (specificity > bestSpecificity) {
      bestSpecificity = specificity;
      rules.length = 0;
    }
    if (specificity === bestSpecificity) {
      rules.push(...group.rules);
    }
  }

  if (bestSpecificity === 0 && starFound) {
    for (const group of groups) {
      if (specificityOf(group, token) === 0) {
        rules.push(...group.rules);
      }
    }
  }

  return {
    disallowAll: false,
    isAllowed: (pathAndQuery) => isAllowed(rules, pathAndQuery),
  };
}

/**
 * Tells whether the crawl may read a path.
 * @param {{allow: boolean, path: string}[]} rules The rules of the chosen group.
 * @param {string} pathAndQuery The path and query, for example /about?x=1.
 * @returns {boolean} True when no rule, or a longer Allow rule, covers the path.
 */
function isAllowed(rules, pathAndQuery) {
  if (typeof pathAndQuery !== "string") {
    throw new TypeError("A robots lookup needs the path and query of a URL.");
  }

  let bestLength = -1;
  let allowed = true;
  for (const rule of rules) {
    const length = matchLength(rule.path, pathAndQuery);
    if (length < 0) {
      continue;
    }
    if (length > bestLength) {
      bestLength = length;
      allowed = rule.allow;
      continue;
    }
    if (length === bestLength && rule.allow) {
      allowed = true;
    }
  }

  return allowed;
}

/**
 * Measures how specifically a path pattern matches a path, or -1 when it does not match.
 * @param {string} pattern The rule path, as the file gives it.
 * @param {string} path The path and query of the URL.
 * @returns {number} The length of the pattern, or -1.
 */
function matchLength(pattern, path) {
  const anchored = pattern.endsWith("$");
  const body = anchored ? pattern.slice(0, -1) : pattern;
  const parts = body.split("*");
  let position = 0;

  for (let index = 0; index < parts.length; index += 1) {
    const part = parts[index];
    if (part.length === 0) {
      continue;
    }

    if (index === 0) {
      if (!path.startsWith(part)) {
        return -1;
      }
      position = part.length;
      continue;
    }

    const found = path.indexOf(part, position);
    if (found < 0) {
      return -1;
    }
    position = found + part.length;
  }

  if (anchored && position !== path.length) {
    return -1;
  }

  return body.length;
}

/**
 * Reads the groups of a robots.txt file, in the order it names them.
 * @param {string} text The file text.
 * @returns {{agents: string[], rules: {allow: boolean, path: string}[]}[]} The groups.
 */
function readGroups(text) {
  const groups = [];
  let current = null;
  let lastLineWasAgent = false;

  for (const raw of text.replaceAll("\r\n", "\n").replaceAll("\r", "\n").split("\n")) {
    const line = (raw.split("#")[0] ?? "").trim();
    if (line === "") {
      continue;
    }

    const colon = line.indexOf(":");
    if (colon <= 0) {
      continue;
    }

    const key = line.slice(0, colon).trim().toLowerCase();
    const value = line.slice(colon + 1).trim();

    if (key === "user-agent") {
      if (!lastLineWasAgent || current === null) {
        current = { agents: [], rules: [] };
        groups.push(current);
      }
      current.agents.push(value.toLowerCase());
      lastLineWasAgent = true;
      continue;
    }

    lastLineWasAgent = false;
    if (current === null || value === "") {
      // "Disallow:" with no path allows everything and is not a rule.
      continue;
    }
    if (key === "disallow") {
      current.rules.push({ allow: false, path: value });
    } else if (key === "allow") {
      current.rules.push({ allow: true, path: value });
    }
  }

  return groups;
}

/**
 * How specifically a group names our crawler: 0 for *, otherwise the length of the matching product token.
 * @param {{agents: string[]}} group The group to read.
 * @param {string} token Our product token, lower case.
 * @returns {number} The specificity, or -1 when the group does not name us.
 */
function specificityOf(group, token) {
  let best = -1;
  for (const agent of group.agents) {
    if (agent === "*") {
      if (best < 0) {
        best = 0;
      }
      continue;
    }
    if (agent !== "" && (agent === token || token.startsWith(agent))) {
      best = Math.max(best, agent.length);
    }
  }

  return best;
}
