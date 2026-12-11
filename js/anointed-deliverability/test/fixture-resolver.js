// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DnsResult, DnsStatus } from "../src/dns.js";
import { FakeDnsResolver } from "./fake-resolver.js";

/**
 * Builds a fake resolver from a shared fixture's `records` array. A record without a status answers `ok`; a name with
 * no entry stays `nxdomain`. The records are inserted in reverse when `reverse` is true, which the shuffle test uses to
 * prove the insertion order does not change the findings.
 *
 * @param {{ records: { type: string, name: string, status?: string, records?: string[] }[] }} fixture The fixture.
 * @param {boolean} [reverse] Insert the records in reverse order.
 * @returns {FakeDnsResolver} The resolver.
 */
export function resolverFromFixture(fixture, reverse = false) {
  const resolver = new FakeDnsResolver();
  const records = reverse ? [...fixture.records].reverse() : fixture.records;
  for (const record of records) {
    resolver.set(record.type, record.name, answer(record));
  }
  return resolver;
}

function answer(record) {
  const status = record.status === undefined ? "ok" : record.status;
  const records = record.records === undefined ? [] : record.records;
  if (!Object.hasOwn(DnsStatus, status)) {
    throw new TypeError(`Unknown DNS status ${status}.`);
  }
  return new DnsResult(DnsStatus[status], records);
}
