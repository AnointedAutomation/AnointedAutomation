// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

package com.anointedautomation.sso

/**
 * Where the kit reports a failure it handles. The kit runs on the user's device, so it never writes to logcat or any
 * other device log: the app supplies this sink with [AnointedSignIn.setLogger] and sends every line to its own backend.
 *
 * A line carries a fixed description and the type of the exception, never the exception message, a stack trace or a
 * callback URL, because those can hold the sign-in state and code.
 */
fun interface AnointedLogger {
    /**
     * Receives one handled failure.
     * @param id The call that failed, for example "AnointedSignInRequest.parseCallback".
     * @param message A fixed description of what failed.
     * @param exceptionType The class name of the exception that was caught.
     */
    fun warning(id: String, message: String, exceptionType: String)
}

/** The sink of the app, shared by every request and sign-in in the process. */
internal object AnointedLog {
    @Volatile private var sink: AnointedLogger? = null

    /** Sets the sink. */
    fun set(logger: AnointedLogger) { sink = logger }

    /** Removes the sink, so the kit refuses to run until [set] is called again. */
    fun reset() { sink = null }

    /** Fails fast when the app has not set a sink, so no failure can go unrecorded. */
    fun assertSet() {
        requireSink()
    }

    private fun requireSink(): AnointedLogger =
        sink ?: throw AnointedSignInException(
            AnointedSignInException.CONFIG,
            "call AnointedSignIn.setLogger(sink) with a sink that sends to your backend before using the kit",
        )

    /**
     * Reports a failure the kit handles, before it rethrows or recovers.
     * @param id The call that failed.
     * @param message A fixed description with no input values in it.
     * @param cause The caught exception; only its type is handed to the sink.
     */
    fun logWarning(id: String, message: String, cause: Throwable) {
        requireSink().warning(id, message, cause.javaClass.name)
    }
}
