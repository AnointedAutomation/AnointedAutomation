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
 * The .NET name of a status, so a message that quotes one reads the same in both kits: `Ok`, `NxDomain`, `NoData`,
 * `Timeout` or `ServerFail`.
 *
 * @param {string} status The status.
 * @returns {string} The .NET enum member name.
 */
export function statusLabel(status) {
  if (status === DnsStatus.ok) {
    return "Ok";
  }
  if (status === DnsStatus.nxdomain) {
    return "NxDomain";
  }
  if (status === DnsStatus.nodata) {
    return "NoData";
  }
  if (status === DnsStatus.timeout) {
    return "Timeout";
  }
  return "ServerFail";
}

/**
 * One DNS answer: the status and the records the answer carries as text. An `ok` answer has at least one record;
 * every other status carries none, so a failed lookup can never be mistaken for an empty answer. TXT records are the
 * joined character-strings of one record and MX records are `"<preference> <host>"`. A `servfail` answer keeps the
 * resolver's error code on `error`, so the caller can report what the server said without a log dependency.
 */
export class DnsResult {
  /**
   * @param {"ok"|"nxdomain"|"nodata"|"timeout"|"servfail"} status The outcome.
   * @param {string[]} records The records as text. Required for `ok`, empty otherwise.
   * @param {string|null} [error] The resolver's error code, for a `servfail` answer only.
   * @throws {TypeError} The status is unknown, a record is not a string, an ok answer has no records, a non-ok
   *   answer carries records, or a non-servfail answer carries an error code.
   */
  constructor(status, records, error = null) {
    validateStatus(status);
    validateRecords(status, records);
    validateError(status, error);

    this.status = status;
    this.records = Object.freeze([...records]);
    this.error = error;
    Object.freeze(this);
  }
}

/**
 * Rejects a status that is not one of the five outcomes.
 *
 * @param {string} status The status.
 * @throws {TypeError} The status is unknown.
 */
function validateStatus(status) {
  if (!STATUSES.includes(status)) {
    throw new TypeError("A DNS result needs a DnsStatus.");
  }
}

/**
 * Checks the records list against the status.
 *
 * @param {string} status The status.
 * @param {unknown} records The records value.
 * @throws {TypeError} The list is not an array of strings, or its length does not match the status.
 */
function validateRecords(status, records) {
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
}

/**
 * Checks the error code against the status.
 *
 * @param {string} status The status.
 * @param {string|null} error The error code.
 * @throws {TypeError} The code is not a string, or the status is not servfail.
 */
function validateError(status, error) {
  if (error !== null && typeof error !== "string") {
    throw new TypeError("A DNS error code must be a string.");
  }
  if (error !== null && status !== DnsStatus.servfail) {
    throw new TypeError("Only a servfail DNS result carries an error code.");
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
