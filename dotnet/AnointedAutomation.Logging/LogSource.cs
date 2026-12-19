// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// A logger bound to one category, from <see cref="LogMessage.For{T}"/> or <see cref="LogMessage.For(string)"/>.
    /// Hold it in a static field; each call creates and raises one <see cref="LogMessage"/> with the exact caller file:line.
    /// </summary>
    public sealed class LogSource
    {
        internal LogSource(string category)
        {
            Category = category;
        }

        /// <summary>
        /// The category stamped on every message from this logger.
        /// </summary>
        public string Category { get; }

        /// <summary>
        /// Creates a MessageType.Critical message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Critical(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Critical, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Critical message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Critical(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Critical, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Debug message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Debug(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Debug, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Debug message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Debug(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Debug, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Error message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Error(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Error, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Error message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Error(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Error, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Informational message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Info(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Informational, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Informational message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Info(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Informational, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Success message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Success(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Success, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Success message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Success(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Success, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Trace message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Trace(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Trace, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Trace message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Trace(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Trace, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Warning message in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Warning(string? message, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Warning, message, null, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }

        /// <summary>
        /// Creates a MessageType.Warning message with the full exception in this category and raises <see cref="LogMessage.LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="exception">The exception; its full text (type, inner exceptions, stack) is appended. Null logs the message alone.</param>
        /// <param name="properties">Structured properties such as <c>("orderId", orderId)</c>.</param>
        /// <returns>The message.</returns>
        public LogMessage Warning(string? message, Exception? exception, params (string Key, object? Value)[] properties)
        {
            return LogMessage.Create(MessageType.Warning, message, exception, Category, LogMessage.Pack(properties), LogMessage.CaptureCaller());
        }
    }
}
