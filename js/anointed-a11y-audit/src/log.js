// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The log line of a handled failure. Every catch in the kit writes one at Warning or higher, with the id of the call and
 * the URL or the text that failed, before it returns, rethrows or stops, so no failure goes unrecorded. An app routes
 * the lines elsewhere with setLogger, as the .NET kit does with LogMessage.LogAdded.
 */

/** The prefix of every log line the kit writes. */
export const LOG_PREFIX = "anointed-a11y-audit";

import { createLogger } from "@anointedautomation/anointed-seo/log";

const { setLogger, resetLogger, logWarning, logError } = createLogger(LOG_PREFIX);

export { setLogger, resetLogger, logWarning, logError };

/**
 * Describes the wait a crawl used between two page reads, in the words the .NET run log uses.
 * @param {number} delayMs The milliseconds the crawl waited between two page reads. Zero for no wait.
 * @returns {string} The pacing, for example "250 ms delay between pages" or "no delay between requests".
 */
export function pacingSuffix(delayMs) {
  return delayMs === 0 ? "no delay between requests" : `${delayMs} ms delay between pages`;
}
