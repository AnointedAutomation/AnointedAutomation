// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Wraps a resolver so an audit never sends the same query twice. Two SPF includes of one domain, or a DKIM alias read
 * by two checks, cost one lookup; the answer, including a failure status, is reused for the rest of the call.
 *
 * @param {import("./dns.js").DnsResolver} resolver The resolver that does the real lookups.
 * @returns {import("./dns.js").DnsResolver} A resolver that answers each name and type once.
 * @throws {TypeError} The resolver is missing.
 */
export function createCachingResolver(resolver) {
  if (typeof resolver !== "object" || resolver === null) {
    throw new TypeError("A resolver is required.");
  }

  const answers = new Map();

  return {
    queryTxt: (name) => once("TXT", name, () => resolver.queryTxt(name)),
    queryA: (name) => once("A", name, () => resolver.queryA(name)),
    queryAaaa: (name) => once("AAAA", name, () => resolver.queryAaaa(name)),
    queryMx: (name) => once("MX", name, () => resolver.queryMx(name)),
    queryPtr: (ipAddress) => once("PTR", ipAddress, () => resolver.queryPtr(ipAddress)),
    queryCname: (name) => once("CNAME", name, () => resolver.queryCname(name)),
  };

  function once(type, name, run) {
    const key = `${type}|${name.toLowerCase().replace(/\.$/, "")}`;
    const cached = answers.get(key);
    if (typeof cached !== "undefined") {
      return cached;
    }
    const answer = run();
    answers.set(key, answer);
    return answer;
  }
}
