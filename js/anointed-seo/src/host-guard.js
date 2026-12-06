// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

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

/** True for loopback, private, link-local, multicast and other addresses a scan must not reach. */
export function isBlockedAddress(value) {
  const bytes = ipBytes(value);
  if (!bytes) {
    return false;
  }
  if (bytes.length === 4) {
    const [a, b, c] = bytes;
    return (
      a === 0 ||
      a === 10 ||
      a === 127 ||
      (a === 100 && (b & 0xc0) === 64) ||
      (a === 169 && b === 254) ||
      (a === 172 && (b & 0xf0) === 16) ||
      (a === 192 && b === 168) ||
      (a === 192 && b === 0 && (c === 0 || c === 2)) ||
      (a === 198 && (b & 0xfe) === 18) ||
      (a === 198 && b === 51 && c === 100) ||
      (a === 203 && b === 0 && c === 113) ||
      a >= 224
    );
  }
  if (bytes.every((byte) => byte === 0)) {
    return true;
  }
  if (bytes.slice(0, 15).every((byte) => byte === 0) && bytes[15] === 1) {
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
  if (bytes.slice(0, 10).every((byte) => byte === 0) && bytes[10] === 0xff && bytes[11] === 0xff) {
    return isBlockedAddress(bytes.slice(12).join("."));
  }
  if (bytes[0] === 0 && bytes[1] === 0x64 && bytes[2] === 0xff && bytes[3] === 0x9b && bytes.slice(4, 12).every((byte) => byte === 0)) {
    return isBlockedAddress(bytes.slice(12).join("."));
  }
  if (bytes[0] === 0x20 && bytes[1] === 0x02) {
    return isBlockedAddress(bytes.slice(2, 6).join("."));
  }
  if (bytes.slice(0, 12).every((byte) => byte === 0)) {
    return true;
  }
  return false;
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
