// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The outcome of one DNS query, matching `DnsStatus` in the .NET package without the undetermined `None` value: a
 * resolver always reports one of these, and ordinary DNS failures are statuses rather than exceptions.
 */
export const DnsStatus = Object.freeze({
  ok: "ok",
  nxdomain: "nxdomain",
  nodata: "nodata",
  timeout: "timeout",
  servfail: "servfail",
});

const STATUSES = Object.freeze(Object.values(DnsStatus));

/**
 * One DNS answer: the status and the records the answer carries as text. An `ok` answer has at least one record;
 * every other status carries none, so a failed lookup can never be mistaken for an empty answer. TXT records are the
 * joined character-strings of one record and MX records are `"<preference> <host>"`.
 */
export class DnsResult {
  /**
   * @param {"ok"|"nxdomain"|"nodata"|"timeout"|"servfail"} status The outcome.
   * @param {string[]} records The records as text. Required for `ok`, empty otherwise.
   * @throws {TypeError} The status is unknown, a record is not a string, an ok answer has no records, or a non-ok
   *   answer carries records.
   */
  constructor(status, records) {
    if (!STATUSES.includes(status)) {
      throw new TypeError("A DNS result needs a DnsStatus.");
    }
    if (!Array.isArray(records)) {
      throw new TypeError("A DNS result needs a records array.");
    }
    for (const record of records) {
      if (typeof record !== "string") {
        throw new TypeError("A DNS record must be a string.");
      }
    }
    if (status === DnsStatus.ok && records.length === 0) {
      throw new TypeError("An ok DNS result needs at least one record.");
    }
    if (status !== DnsStatus.ok && records.length > 0) {
      throw new TypeError("Only an ok DNS result carries records.");
    }

    this.status = status;
    this.records = Object.freeze([...records]);
    Object.freeze(this);
  }
}

/**
 * The one abstraction every network read goes through, so a check never talks to DNS itself. Each method resolves to a
 * `DnsResult` and never rejects for an ordinary DNS outcome.
 *
 * @typedef {object} DnsResolver
 * @property {(name: string) => Promise<DnsResult>} queryTxt One record per TXT record, its character-strings joined.
 * @property {(name: string) => Promise<DnsResult>} queryA One record per IPv4 address.
 * @property {(name: string) => Promise<DnsResult>} queryAaaa One record per IPv6 address.
 * @property {(name: string) => Promise<DnsResult>} queryMx One record per MX record as "<preference> <host>".
 * @property {(ipAddress: string) => Promise<DnsResult>} queryPtr One record per PTR name.
 * @property {(name: string) => Promise<DnsResult>} queryCname The target name when the name is an alias.
 */
