// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Fixed: isBlockedAddress cyclomatic 46-><=10, cognitive 26-><=15 (split into isBlockedIpv4*/isBlockedIpv6* helpers).

import { logError, logWarning } from "./log.js";
import { PACKAGE_VERSION } from "./version.js";

const BLOCKED_HOST_NAMES = new Set(["localhost", "localhost.localdomain", "ip6-localhost", "ip6-loopback", "metadata"]);
const BLOCKED_HOST_SUFFIXES = [".localhost", ".local", ".localdomain", ".internal", ".home.arpa", ".lan"];

function ipv4Bytes(value) {
  const parts = value.split(".");
  if (parts.length !== 4) {
    return null;
  }
  const bytes = [];
  for (const part of parts) {
    if (!/^\d{1,3}$/.test(part)) {
      return null;
    }
    const octet = Number(part);
    if (octet > 255) {
      return null;
    }
    bytes.push(octet);
  }
  return bytes;
}

function ipv6Groups(value) {
  const halves = value.split("::");
  if (halves.length > 2) {
    return null;
  }
  const parseSide = (side) => {
    if (!side) {
      return [];
    }
    const groups = [];
    for (const part of side.split(":")) {
      if (part.includes(".")) {
        const v4 = ipv4Bytes(part);
        if (!v4) {
          return null;
        }
        groups.push(((v4[0] << 8) | v4[1]).toString(16), ((v4[2] << 8) | v4[3]).toString(16));
      } else {
        groups.push(part);
      }
    }
    return groups;
  };
  const head = parseSide(halves[0]);
  const tail = halves.length === 2 ? parseSide(halves[1]) : [];
  if (!head || !tail) {
    return null;
  }
  const groups = [...head, ...tail];
  if (groups.some((group) => !/^[0-9a-f]{1,4}$/.test(group))) {
    return null;
  }
  if (halves.length === 2) {
    const missing = 8 - groups.length;
    if (missing < 1) {
      return null;
    }
    return [...head, ...Array(missing).fill("0"), ...tail];
  }
  return groups.length === 8 ? groups : null;
}

/** The address as bytes, or null when the value is not an IPv4 or IPv6 literal. */
export function ipBytes(value) {
  const host = String(value).trim().toLowerCase().replace(/^\[|\]$/g, "").split("%")[0];
  if (!host) {
    return null;
  }
  const v4 = ipv4Bytes(host);
  if (v4) {
    return v4;
  }
  if (!host.includes(":")) {
    return null;
  }
  const groups = ipv6Groups(host);
  if (!groups) {
    return null;
  }
  const bytes = [];
  for (const group of groups) {
    const half = parseInt(group, 16);
    bytes.push((half >> 8) & 0xff, half & 0xff);
  }
  return bytes;
}

function isBlockedIpv4LowA([a, b]) {
  if (a === 0 || a === 10 || a === 127 || a >= 224) {
    return true;
  }
  if (a === 100 && (b & 0xc0) === 64) {
    return true;
  }
  return false;
}

function isBlockedIpv4LowB([a, b]) {
  if (a === 169 && b === 254) {
    return true;
  }
  if (a === 172 && (b & 0xf0) === 16) {
    return true;
  }
  if (a === 192 && b === 168) {
    return true;
  }
  return false;
}

function isBlockedIpv4SpecialA([a, b, c]) {
  if (a === 192 && b === 0 && (c === 0 || c === 2)) {
    return true;
  }
  if (a === 198 && (b & 0xfe) === 18) {
    return true;
  }
  return false;
}

function isBlockedIpv4SpecialB([a, b, c]) {
  if (a === 198 && b === 51 && c === 100) {
    return true;
  }
  return a === 203 && b === 0 && c === 113;
}

function isBlockedIpv4(bytes) {
  return (
    isBlockedIpv4LowA(bytes) ||
    isBlockedIpv4LowB(bytes) ||
    isBlockedIpv4SpecialA(bytes) ||
    isBlockedIpv4SpecialB(bytes)
  );
}

function isAllZero(bytes) {
  return bytes.every((byte) => byte === 0);
}

function isMappedIpv4(bytes, prefixLength) {
  const prefix = bytes.slice(0, prefixLength);
  const suffix = bytes.slice(prefixLength);
  return isAllZero(prefix) && suffix[0] === 0xff && suffix[1] === 0xff;
}

function mappedIpv4(bytes, offset) {
  return bytes.slice(offset, offset + 4).join(".");
}

function isEmbeddedIpv4(bytes) {
  if (isMappedIpv4(bytes, 10)) {
    return isBlockedAddress(mappedIpv4(bytes, 12));
  }
  if (bytes[0] === 0 && bytes[1] === 0x64 && bytes[2] === 0xff && bytes[3] === 0x9b && isAllZero(bytes.slice(4, 12))) {
    return isBlockedAddress(mappedIpv4(bytes, 12));
  }
  if (bytes[0] === 0x20 && bytes[1] === 0x02) {
    return isBlockedAddress(mappedIpv4(bytes, 2));
  }
  return null;
}

function isBlockedIpv6Prefix(bytes) {
  if (isAllZero(bytes)) {
    return true;
  }
  if (isAllZero(bytes.slice(0, 15)) && bytes[15] === 1) {
    return true;
  }
  if ((bytes[0] & 0xfe) === 0xfc) {
    return true;
  }
  if (bytes[0] === 0xfe && (bytes[1] & 0xc0) === 0x80) {
    return true;
  }
  if (bytes[0] === 0xfe && (bytes[1] & 0xc0) === 0xc0) {
    return true;
  }
  if (bytes[0] === 0xff) {
    return true;
  }
  return false;
}

function isBlockedIpv6(bytes) {
  if (isBlockedIpv6Prefix(bytes)) {
    return true;
  }
  const embedded = isEmbeddedIpv4(bytes);
  if (embedded !== null) {
    return embedded;
  }
  return isAllZero(bytes.slice(0, 12));
}

/** True for loopback, private, link-local, multicast and other addresses a scan must not reach. */
export function isBlockedAddress(value) {
  const bytes = ipBytes(value);
  if (!bytes) {
    return false;
  }
  if (bytes.length === 4) {
    return isBlockedIpv4(bytes);
  }
  return isBlockedIpv6(bytes);
}

/** True for names that never identify a public site. */
export function isBlockedHostName(host) {
  const name = host.toLowerCase().replace(/\.$/, "");
  if (!name) {
    return true;
  }
  return (
    BLOCKED_HOST_NAMES.has(name) || BLOCKED_HOST_SUFFIXES.some((suffix) => name.endsWith(suffix))
  );
}

/** The IP family of an address string. */
export function addressFamily(address) {
  return address.includes(":") ? 6 : 4;
}

/** The project address the default User-Agent points at. */
const PROJECT_URL = "https://github.com/AnointedAutomation/AnointedAutomation";

/**
 * The User-Agent every request sends unless the caller chooses one: this kit's own name and version, never a
 * browser string. Some WAFs answer a request that carries no User-Agent with 403, which would fail the whole audit.
 */
export const DEFAULT_USER_AGENT = `anointed-seo/${PACKAGE_VERSION} (+${PROJECT_URL})`;

/**
 * Returns the request headers with a User-Agent: the caller's own when it sent one (matched case-insensitively),
 * otherwise userAgent. A header the caller set is never rewritten.
 */
export function withUserAgent(headers, userAgent = DEFAULT_USER_AGENT) {
  const merged = {};
  if (headers instanceof Headers) {
    for (const [name, value] of headers) {
      merged[name] = value;
    }
  } else if (Array.isArray(headers)) {
    for (const [name, value] of headers) {
      merged[name] = value;
    }
  } else if (headers) {
    Object.assign(merged, headers);
  }
  if (!Object.keys(merged).some((name) => name.toLowerCase() === "user-agent")) {
    merged["user-agent"] = userAgent;
  }
  return merged;
}

/**
 * Builds a fetch that resolves through the guarded resolver in the socket's own lookup, so the address that was
 * validated is the address that is connected to. A second resolution after a pre-check cannot rebind it: the
 * lookup refuses any answer that holds a non-public address, whatever an earlier lookup returned.
 */
export function createPinnedFetch({ https, http, Readable }, resolveHost) {
  return async function pinnedFetch(url, init = {}) {
    const parsed = new URL(url);
    const transport = parsed.protocol === "http:" ? http : https;
    const lookup = (hostname, options, callback) => {
      resolveHost(hostname)
        .then((addresses) => {
          if (!Array.isArray(addresses) || addresses.length === 0) {
            callback(new Error(`No public address was found for ${hostname}.`));
            return;
          }
          if (addresses.some((address) => isBlockedAddress(address))) {
            callback(new Error(`Refusing to connect to a non-public address for ${hostname}.`));
            return;
          }
          if (options && options.all) {
            callback(null, addresses.map((address) => ({ address, family: addressFamily(address) })));
            return;
          }
          callback(null, addresses[0], addressFamily(addresses[0]));
        })
        .catch((error) => {
          logError("host-guard.createPinnedFetch", `The host lookup for ${hostname} failed, so the connection is refused.`, error);
          callback(error);
        });
    };
    const signal = init.signal ? init.signal : AbortSignal.timeout(30000);
    const incoming = await new Promise((resolve, reject) => {
      const request = transport.request(
        url,
        { method: "GET", headers: withUserAgent(init.headers), lookup, signal },
        resolve,
      );
      request.on("error", reject);
      request.end();
    });
    const headers = new Headers();
    for (const [name, value] of Object.entries(incoming.headers)) {
      if (value !== undefined) {
        headers.set(name, Array.isArray(value) ? value.join(", ") : value);
      }
    }
    const nullBody = incoming.statusCode === 204 || incoming.statusCode === 205 || incoming.statusCode === 304;
    return new Response(nullBody ? null : Readable.toWeb(incoming), {
      status: incoming.statusCode,
      statusText: incoming.statusMessage,
      headers,
    });
  };
}

/**
 * The default transport. Node gets a fetch whose connect lookup is the guarded resolver; a runtime without the
 * Node modules uses the platform fetch (a browser or edge runtime already refuses private network requests), and
 * allowPrivateHosts opts out for a local target.
 */
export async function createGuardedFetch(resolveHost, allowPrivateHosts) {
  if (allowPrivateHosts || typeof globalThis.fetch !== "function") {
    return globalThis.fetch;
  }
  let modules;
  try {
    const [https, http, stream] = await Promise.all([
      import("node:https"),
      import("node:http"),
      import("node:stream"),
    ]);
    modules = { https, http, Readable: stream.Readable };
  } catch (error) {
    logWarning("host-guard.createGuardedFetch", "The node:http, node:https or node:stream module could not be loaded, so the platform fetch is used.", error);
    return globalThis.fetch;
  }
  return createPinnedFetch(modules, resolveHost);
}

/**
 * The message for a host name that could not be resolved: "DNS lookup failed for example.invalid (ENOTFOUND)".
 * The resolver's error code is named when it has one, so a temporary failure (EAI_AGAIN) reads differently from a
 * name that does not exist.
 */
export function resolutionFailure(host, error) {
  const code = error && typeof error.code === "string" && error.code !== "" ? error.code : null;
  const detail = code ?? (error && error.message ? error.message : String(error));
  return `DNS lookup failed for ${host} (${detail})`;
}

/**
 * Resolves a host through the system resolver. A runtime without `node:dns` (a browser) or a failed lookup throws,
 * and the caller records the message and refuses the target.
 */
export async function resolveWithDns(host) {
  const specifier = `node:${"dns/promises"}`;
  const { lookup } = await import(specifier);
  const answers = await lookup(host, { all: true });
  return answers.map((answer) => answer.address);
}
