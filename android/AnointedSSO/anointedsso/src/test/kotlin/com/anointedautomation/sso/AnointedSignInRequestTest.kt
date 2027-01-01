// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

package com.anointedautomation.sso

import java.net.URI
import java.net.URLDecoder
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Test

/**
 * Covers the request and callback logic of the kit: the start URL it builds, the callback URLs it accepts, and the
 * warning it records (through [AnointedSignInLogger]) in every catch before it throws.
 */
class AnointedSignInRequestTest {
    private val start = "https://api.example.com/auth/anointed/start"
    private val via = "https://api.example.com/auth/anointed/app-done"

    /** A logger that keeps every warning in call order, so a test can assert what was recorded and what was not. */
    private class CapturingLogger : AnointedSignInLogger {
        /** (code, message, error) of every warning the kit recorded. */
        val entries = mutableListOf<Triple<String, String, Throwable>>()

        override fun warning(code: String, message: String, error: Throwable) {
            entries.add(Triple(code, message, error))
        }
    }

    private fun query(url: String): Map<String, String> =
        URI(url).rawQuery.split("&").associate {
            URLDecoder.decode(it.substringBefore("="), "UTF-8") to URLDecoder.decode(it.substringAfter("="), "UTF-8")
        }

    private fun code(block: () -> Unit): String {
        try {
            block()
        } catch (e: AnointedSignInException) {
            return e.code
        }
        fail("expected AnointedSignInException")
        return ""
    }

    @Test fun httpsCallbackBuildsReturnToWithState() {
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "/anointed/done"), CapturingLogger(), "abc")
        assertEquals("https://app.example.com/anointed/done", r.callbackUrl)
        assertEquals("https://app.example.com/anointed/done?aa_state=abc", r.returnTo)
        assertEquals("https://app.example.com/anointed/done?aa_state=abc", query(r.startUrl)["returnTo"])
    }

    @Test fun httpsPathWithoutLeadingSlashIsFixed() {
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "done"), CapturingLogger(), "abc")
        assertEquals("https://app.example.com/done", r.callbackUrl)
    }

    @Test fun schemeCallbackGoesThroughVia() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals("myapp://anointed-sign-in", r.callbackUrl)
        assertEquals("$via?aa_state=abc", r.returnTo)
    }

    @Test fun refusesNonHttpsVia() {
        val c = code { AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", "http://api.example.com/x"), CapturingLogger(), "abc") }
        assertEquals(AnointedSignInException.CONFIG, c)
    }

    @Test fun replacesAnExistingReturnTo() {
        val s = "https://api.example.com/start?returnTo=/evil&x=1"
        val r = AnointedSignInRequest(s, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        val pairs = URI(r.startUrl).rawQuery.split("&")
        assertEquals(1, pairs.count { it.startsWith("returnTo=") })
        assertEquals("1", query(r.startUrl)["x"])
    }

    @Test fun refusesHttpStart() {
        val c = code { AnointedSignInRequest("http://api.example.com/start", AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc") }
        assertEquals(AnointedSignInException.CONFIG, c)
    }

    @Test fun refusesBadScheme() {
        for (bad in listOf("https", "http", "1bad", "")) {
            val c = code { AnointedSignInRequest(start, AnointedCallback.Scheme(bad, via), CapturingLogger(), "abc") }
            assertEquals(AnointedSignInException.CONFIG, c)
        }
    }

    @Test fun refusesEmptyState() {
        val c = code { AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "") }
        assertEquals(AnointedSignInException.CONFIG, c)
    }

    @Test fun parseCallbackReturnsParamsWithoutState() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals(mapOf("code" to "xyz"), r.parseCallback("myapp://anointed-sign-in?aa_state=abc&code=xyz"))
    }

    @Test fun parseCallbackWorksForHttps() {
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "/anointed/done"), CapturingLogger(), "abc")
        assertEquals(mapOf("code" to "a b"), r.parseCallback("https://app.example.com/anointed/done?aa_state=abc&code=a%20b"))
    }

    @Test fun parseCallbackWorksForHttpsPathWithoutLeadingSlash() {
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "done"), CapturingLogger(), "abc")
        assertEquals(mapOf("code" to "xyz"), r.parseCallback("https://app.example.com/done?aa_state=abc&code=xyz"))
    }

    @Test fun parseCallbackRejectsWrongState() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.STATE_MISMATCH, code { r.parseCallback("myapp://anointed-sign-in?aa_state=nope&code=xyz") })
    }

    @Test fun parseCallbackRejectsMissingState() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.MISSING_STATE, code { r.parseCallback("myapp://anointed-sign-in?code=xyz") })
    }

    @Test fun parseCallbackSurfacesProviderError() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        try {
            r.parseCallback("myapp://anointed-sign-in?aa_state=abc&error=access_denied")
            fail("expected exception")
        } catch (e: AnointedSignInException) {
            assertEquals(AnointedSignInException.PROVIDER_ERROR, e.code)
            assertEquals("access_denied", e.message)
        }
    }

    @Test fun parseCallbackRejectsMalformedPercentEncoding() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.INVALID_CALLBACK, code { r.parseCallback("myapp://anointed-sign-in?aa_state=abc&code=%zz") })
    }

    @Test fun errorWithWrongStateIsAStateMismatch() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.STATE_MISMATCH, code { r.parseCallback("myapp://anointed-sign-in?aa_state=bad&error=x") })
    }

    /** Proves an Https callback with the wrong host is rejected as INVALID_CALLBACK. */
    @Test fun parseCallbackRejectsHttpsHostMismatch() {
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "/anointed/done"), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.INVALID_CALLBACK, code { r.parseCallback("https://evil.example.com/anointed/done?aa_state=abc") })
    }

    /** Proves an Https callback with the wrong path is rejected as INVALID_CALLBACK. */
    @Test fun parseCallbackRejectsHttpsPathMismatch() {
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "/anointed/done"), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.INVALID_CALLBACK, code { r.parseCallback("https://app.example.com/other?aa_state=abc") })
    }

    /** Proves a Scheme callback whose host is not anointed-sign-in is rejected as INVALID_CALLBACK. */
    @Test fun parseCallbackRejectsSchemeHostMismatch() {
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), CapturingLogger(), "abc")
        assertEquals(AnointedSignInException.INVALID_CALLBACK, code { r.parseCallback("myapp://other-host?aa_state=abc") })
    }

    @Test fun constantTimeEquals() {
        assertTrue(AnointedSignInRequest.constantTimeEquals("abc", "abc"))
        assertFalse(AnointedSignInRequest.constantTimeEquals("abc", "abd"))
        assertFalse(AnointedSignInRequest.constantTimeEquals("abc", "abcd"))
    }

    @Test fun randomStateIsUrlSafeAndUnique() {
        val a = AnointedSignInRequest.randomState()
        val b = AnointedSignInRequest.randomState()
        assertNotEquals(a, b)
        assertEquals(43, a.length)
        assertFalse(a.contains("+") || a.contains("/") || a.contains("="))
    }

    /**
     * Proves a callback that is not a valid URL still fails as INVALID_CALLBACK and that the catch records exactly one
     * warning for that code, whose logged error holds the parse error and never the callback URL or its aa_state.
     */
    @Test fun parseCallback_malformedUrl_logsInvalidCallbackWarning() {
        val logger = CapturingLogger()
        val r = AnointedSignInRequest(start, AnointedCallback.Https("app.example.com", "/anointed/done"), logger, "abc")
        val callbackUrl = "https://app.example.com/anointed/done?aa_state=%zz"

        assertEquals(AnointedSignInException.INVALID_CALLBACK, code { r.parseCallback(callbackUrl) })

        assertEquals(1, logger.entries.size)
        val (loggedCode, _, loggedError) = logger.entries[0]
        assertEquals(AnointedSignInException.INVALID_CALLBACK, loggedCode)
        assertFalse(loggedError.message.orEmpty().contains("aa_state"))
        assertFalse(loggedError.message.orEmpty().contains(callbackUrl))
    }

    /**
     * Proves a constructor that cannot parse its start URL still fails as CONFIG and that parseUri records one warning
     * for that code with an IllegalArgumentException that has no cause and no start URL in it.
     */
    @Test fun constructor_malformedStartUrl_logsConfigWarning() {
        val logger = CapturingLogger()

        val c = code { AnointedSignInRequest("https://api.example.com/sta rt", AnointedCallback.Scheme("myapp", via), logger, "abc") }

        assertEquals(AnointedSignInException.CONFIG, c)
        assertEquals(1, logger.entries.size)
        val (loggedCode, _, loggedError) = logger.entries[0]
        assertEquals(AnointedSignInException.CONFIG, loggedCode)
        assertTrue(loggedError is IllegalArgumentException)
        assertEquals(null, loggedError.cause)
        assertFalse(loggedError.message.orEmpty().contains("sta rt"))
    }

    /** Proves a callback that parses records nothing: the kit only writes a warning when it catches a failure. */
    @Test fun parseCallback_validUrl_logsNothing() {
        val logger = CapturingLogger()
        val r = AnointedSignInRequest(start, AnointedCallback.Scheme("myapp", via), logger, "abc")

        assertEquals(mapOf("code" to "xyz"), r.parseCallback("myapp://anointed-sign-in?aa_state=abc&code=xyz"))

        assertTrue(logger.entries.isEmpty())
    }
}
