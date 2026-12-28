// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared back-channel logout verification for the Web and Express adapters.

import { AnointedSsoError } from "../errors.js";
import { describeError, levelOf } from "./options.js";

/**
 * @summary    Verify a back-channel logout token, logging a failure and mapping it to its HTTP status.
 * @param {{ verifyLogoutToken: (token: string) => Promise<unknown> }} client
 * @param {string} logoutToken
 * @param {(level: "warn" | "error", message: string, details: Record<string, unknown>) => void} logger
 * @returns {Promise<{ verified: unknown } | { status: number }>} The verified token, or the status to answer.
 */
export async function verifyLogoutTokenOrLog(client, logoutToken, logger) {
  try {
    return { verified: await client.verifyLogoutToken(logoutToken) };
  } catch (err) {
    const status = err instanceof AnointedSsoError && err.code === "logout_token_invalid" ? 400 : 500;
    logger(levelOf(err), "anointed-sso back-channel logout verify failed", { ...describeError(err), answered: status });
    return { status };
  }
}
