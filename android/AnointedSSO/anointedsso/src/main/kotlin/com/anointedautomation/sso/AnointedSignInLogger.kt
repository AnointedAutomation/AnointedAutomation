// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

package com.anointedautomation.sso

/**
 * Where [AnointedSignIn] sends a warning about a failure it handled or rethrew. The host app supplies it: only the
 * app knows its backend log, so forward every call there (and never to Logcat in a release build, where a line is
 * lost and the failure is never recorded). The kit calls this before it clears, returns or throws, with the error
 * [code], a message and the [error] to record.
 *
 * No secret and no raw personal data is passed: a callback URL carries `aa_state` and the authorization code, so the
 * kit never hands a URL over, only the parse error.
 */
fun interface AnointedSignInLogger {
    /** Records one handled failure: its [code] (an [AnointedSignInException] code), a [message], and the [error]. */
    fun warning(code: String, message: String, error: Throwable)
}
