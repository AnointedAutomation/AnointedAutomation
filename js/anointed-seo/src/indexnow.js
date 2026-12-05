// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { randomFillSync } from "node:crypto";

/**
 * Typed answers of one IndexNow submission, matching AnointedAutomation.SEO.IndexNow.IndexNowStatus. "none" is the
 * undetermined value and is never produced by a submission.
 */
export const IndexNowStatus = Object.freeze({
  None: "none",
  Ok: "ok",
  Accepted: "accepted",
  BadRequest: "bad_request",
  Forbidden: "forbidden",
  Unprocessable: "unprocessable",
  TooManyRequests: "too_many_requests",
  Failed: "failed",
  NetworkError: "network_error",
});

const ACCEPTED = new Set([IndexNowStatus.Ok, IndexNowStatus.Accepted]);

/** The public endpoint every search engine behind IndexNow shares. */
export const DEFAULT_ENDPOINT = "https://api.indexnow.org/indexnow";

/** The protocol maximum of URLs in one submission. */
export const MAX_URLS_PER_CALL = 10000;

/** Settings for IndexNowClient. */
export class IndexNowOptions {
  /**
   * @param {object} options
   * @param {string} options.key The key (8 to 128 letters, digits or dashes). Required.
   * @param {string} [options.keyLocation] Full URL of the key file, when it is not at the host root.
   * @param {string} [options.endpoint] Submission endpoint; defaults to DEFAULT_ENDPOINT.
   * @param {string} [options.host] Bare host the URLs belong to; defaults to the host of the first URL.
   */
  constructor(options) {
    if (!options || typeof options !== "object") {
      throw new TypeError("IndexNow options are required.");
    }
    this.key = options.key;
    this.keyLocation = options.keyLocation;
    this.endpoint = options.endpoint;
    this.host = options.host;
  }

  /** Throws when the configuration cannot work, so a bad host config fails at startup. */
  validate() {
    if (!isValidKey(this.key)) {
      throw new TypeError("An IndexNow key is 8 to 128 letters, digits or dashes.");
    }
    if (this.keyLocation && !isHttpUrl(this.keyLocation)) {
      throw new TypeError("The key location must be an absolute http or https URL.");
    }
    if (this.host && this.host.includes("/")) {
      throw new TypeError("The host is a bare host name, without a scheme or path.");
    }
    if (this.endpoint && !isHttpUrl(this.endpoint)) {
      throw new TypeError("The endpoint must be an absolute http or https URL.");
    }
    return this;
  }

  /** The endpoint to submit to (the default when unset). */
  resolveEndpoint() {
    return this.endpoint || DEFAULT_ENDPOINT;
  }
}

/** The answer to one batch of at most MAX_URLS_PER_CALL URLs. */
export class IndexNowBatchResult {
  /**
   * @param {string} statusCode One of IndexNowStatus.
   * @param {number} httpStatusCode The HTTP status, 0 when the request never reached the endpoint.
   * @param {number} count How many URLs the batch held.
   * @param {string} [message] The endpoint body or the transport error.
   */
  constructor(statusCode, httpStatusCode, count, message) {
    this.statusCode = statusCode;
    this.httpStatusCode = httpStatusCode;
    this.count = count;
    this.message = message;
  }

  get accepted() {
    return ACCEPTED.has(this.statusCode);
  }
}

/** The answers to a whole submission, with one batch result per submitted batch. */
export class IndexNowResult {
  /** @param {IndexNowBatchResult[]} [batches] */
  constructor(batches) {
    this.batches = batches ? Array.from(batches) : [];
  }

  /** How many URLs were submitted in total. */
  get urlCount() {
    return this.batches.reduce((total, batch) => total + batch.count, 0);
  }

  /**
   * The overall answer: the first failing batch, else "accepted" when any batch was accepted and "ok" when every
   * batch was.
   */
  get statusCode() {
    let status = IndexNowStatus.None;
    for (const batch of this.batches) {
      if (!batch.accepted) {
        return batch.statusCode;
      }
      status = batch.statusCode === IndexNowStatus.Accepted ? IndexNowStatus.Accepted : IndexNowStatus.Ok;
    }
    return status;
  }

  /** True when every batch was accepted. */
  get accepted() {
    return this.batches.length > 0 && this.batches.every((batch) => batch.accepted);
  }

  /** The first message that is set, when there is one. */
  get message() {
    const batch = this.batches.find((candidate) => candidate.message);
    return batch ? batch.message : undefined;
  }

  toString() {
    const lines = [`${this.accepted ? "accepted" : "not accepted"} (${this.urlCount} URL(s) in ${this.batches.length} batch(es))`];
    this.batches.forEach((batch, index) => {
      lines.push(`  batch ${index + 1}: ${batch.statusCode} (${batch.httpStatusCode})`);
    });
    return lines.join("\n");
  }
}

/**
 * Submits changed URLs to the IndexNow endpoint (api.indexnow.org by default, or a host override for Bing or Yandex).
 * A non-2xx answer, an unreachable endpoint or a timeout becomes a typed IndexNowResult: submit() never throws for
 * those.
 */
export class IndexNowClient {
  /**
   * @param {IndexNowOptions} options Endpoint, key and optional key location/host. Validated here.
   * @param {Function} [fetchImpl] Transport to use, so a test needs no network; defaults to globalThis.fetch.
   */
  constructor(options, fetchImpl) {
    if (!(options instanceof IndexNowOptions)) {
      throw new TypeError("IndexNowClient takes IndexNowOptions.");
    }
    options.validate();
    const transport = fetchImpl || globalThis.fetch;
    if (typeof transport !== "function") {
      throw new TypeError("IndexNowClient needs a fetch implementation.");
    }
    this.options = options;
    this.fetch = transport;
  }

  /** The key, for the key file this client expects at the host root. */
  get key() {
    return this.options.key;
  }

  /**
   * The body of one submission, so a host can log or sign off on exactly what is sent.
   *
   * @param {string[]} urls The URLs of this batch.
   * @returns {string}
   */
  createPayload(urls) {
    if (!Array.isArray(urls) || urls.length === 0) {
      throw new TypeError("An IndexNow submission needs at least one URL.");
    }

    const host = this.options.host || resolveHost(urls[0]);
    const payload = { host, key: this.options.key };
    if (this.options.keyLocation) {
      payload.keyLocation = this.options.keyLocation;
    }
    payload.urlList = urls.map((url) => {
      if (!isHttpUrl(url)) {
        throw new TypeError("Every submitted URL must be an absolute http or https URL.");
      }
      return url;
    });
    return JSON.stringify(payload);
  }

  /**
   * Submits the URLs, splitting them into batches of at most MAX_URLS_PER_CALL. A non-2xx answer never throws.
   *
   * @param {Iterable<string>} urls The changed URLs. Empty submits nothing and answers an empty result.
   * @returns {Promise<IndexNowResult>}
   */
  async submit(urls) {
    if (urls == null) {
      throw new TypeError("submit() takes URLs.");
    }
    const pending = Array.from(urls);
    if (pending.length === 0) {
      return new IndexNowResult();
    }

    const batches = [];
    for (let offset = 0; offset < pending.length; offset += MAX_URLS_PER_CALL) {
      batches.push(pending.slice(offset, offset + MAX_URLS_PER_CALL));
    }

    const results = [];
    for (const batch of batches) {
      results.push(await this.submitBatch(batch));
    }
    return new IndexNowResult(results);
  }

  async submitBatch(urls) {
    let payload;
    try {
      payload = this.createPayload(urls);
    } catch (error) {
      return new IndexNowBatchResult(IndexNowStatus.BadRequest, 0, urls.length, error.message);
    }

    let response;
    try {
      response = await this.fetch(this.options.resolveEndpoint(), {
        method: "POST",
        headers: { "Content-Type": "application/json; charset=utf-8" },
        body: payload,
      });
    } catch (error) {
      return new IndexNowBatchResult(IndexNowStatus.NetworkError, 0, urls.length, error && error.message ? error.message : String(error));
    }

    let body = "";
    try {
      body = typeof response.text === "function" ? await response.text() : "";
    } catch {
      body = "";
    }

    const message = body && body.trim() !== "" ? body.trim() : response.statusText || "";
    return new IndexNowBatchResult(mapStatus(response.status), response.status, urls.length, message.slice(0, 500));
  }
}

/** True when a string is a usable IndexNow key: 8 to 128 letters, digits or dashes. */
export function isValidKey(key) {
  return typeof key === "string" && /^[A-Za-z0-9-]{8,128}$/.test(key);
}

/**
 * The content of the key file, published at https://{host}/{key}.txt: the key itself.
 *
 * @param {string} key A valid key.
 * @returns {string}
 */
export function keyFileContent(key) {
  if (!isValidKey(key)) {
    throw new TypeError("An IndexNow key is 8 to 128 letters, digits or dashes.");
  }
  return `${key}\n`;
}

/** Creates a random lowercase hex key, ready to publish and submit. */
export function createKey(length = 32) {
  if (!Number.isInteger(length) || length < 8 || length > 128) {
    throw new RangeError("An IndexNow key is 8 to 128 characters.");
  }
  const bytes = randomFillSync(new Uint8Array(Math.ceil(length / 2)));
  return Buffer.from(bytes).toString("hex").slice(0, length);
}

/** Maps an HTTP status to the typed answer. */
export function mapStatus(statusCode) {
  switch (statusCode) {
    case 200:
      return IndexNowStatus.Ok;
    case 202:
      return IndexNowStatus.Accepted;
    case 400:
      return IndexNowStatus.BadRequest;
    case 403:
      return IndexNowStatus.Forbidden;
    case 422:
      return IndexNowStatus.Unprocessable;
    case 429:
      return IndexNowStatus.TooManyRequests;
    default:
      return IndexNowStatus.Failed;
  }
}

/** Returns the host of an absolute URL, without the scheme or path. */
export function resolveHost(url) {
  if (!isHttpUrl(url)) {
    throw new TypeError("A submitted URL must be an absolute http or https URL.");
  }
  return new URL(url).host.toLowerCase();
}

function isHttpUrl(value) {
  if (typeof value !== "string") {
    return false;
  }
  try {
    const url = new URL(value);
    return url.protocol === "http:" || url.protocol === "https:";
  } catch {
    return false;
  }
}
