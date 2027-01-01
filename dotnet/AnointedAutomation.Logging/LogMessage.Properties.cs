// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace AnointedAutomation.Logging
{
    /// <summary>
    /// Structured properties, scopes and categories for <see cref="LogMessage"/>.
    /// </summary>
    public partial class LogMessage
    {
        /// <summary>
        /// The structured property key that <see cref="OperationScope"/> sets. Sinks such as <see cref="ApiLogShipper"/>
        /// send its value as the operation of each message created inside the scope.
        /// </summary>
        public const string OperationPropertyKey = "operation";

        private static readonly AsyncLocal<ScopeFrame?> CurrentScope = new AsyncLocal<ScopeFrame?>();

        /// <summary>
        /// Returns a logger whose messages carry <c>typeof(T).FullName</c> as their <see cref="Category"/> instead of
        /// the caller file name (useful for partial classes, nested types and shared helpers).
        /// <code>private static readonly LogSource Log = LogMessage.For&lt;OrderService&gt;();</code>
        /// </summary>
        /// <typeparam name="T">The type whose full name becomes the category.</typeparam>
        /// <returns>A category-bound logger.</returns>
        public static LogSource For<T>()
        {
            string? fullName = typeof(T).FullName;
            if (fullName == null)
            {
                throw new InvalidOperationException("The type " + typeof(T) + " has no full name, so it cannot name a log category. Use LogMessage.For(string) with an explicit category.");
            }
            return new LogSource(fullName);
        }

        /// <summary>
        /// Returns a logger whose messages carry <paramref name="category"/> as their <see cref="Category"/>.
        /// </summary>
        /// <param name="category">The category; must not be null or empty.</param>
        /// <returns>A category-bound logger.</returns>
        public static LogSource For(string category)
        {
            if (string.IsNullOrEmpty(category))
            {
                throw new ArgumentException("A log category must not be null or empty.", nameof(category));
            }
            return new LogSource(category);
        }

        /// <summary>
        /// Opens an operation scope for the current async flow: every message created inside it carries the structured
        /// property <see cref="OperationPropertyKey"/> with this name (an inner operation scope wins). Use it for the
        /// unit of work a message belongs to, such as a job, a task run or a request.
        /// <code>using IDisposable operation = LogMessage.OperationScope("nightly-sync");</code>
        /// </summary>
        /// <param name="operation">The operation name; must not be null or empty.</param>
        /// <returns>The scope; dispose it to restore the enclosing one.</returns>
        public static IDisposable OperationScope(string operation)
        {
            if (string.IsNullOrEmpty(operation))
            {
                throw new ArgumentException("An operation name must not be null or empty.", nameof(operation));
            }
            return Scope((OperationPropertyKey, operation));
        }

        /// <summary>
        /// Opens a property scope for the current async flow: every message created inside it (including in awaited
        /// calls and tasks started inside it) carries these properties. Dispose it to close the scope; nest freely.
        /// <code>using IDisposable scope = LogMessage.Scope(("orderId", orderId), ("store", storeSlug));</code>
        /// </summary>
        /// <param name="properties">Key/value pairs; a null or empty key is ignored.</param>
        /// <returns>The scope; dispose it to restore the enclosing one.</returns>
        public static IDisposable Scope(params (string Key, object? Value)[] properties)
        {
            if (properties == null)
            {
                throw new ArgumentNullException(nameof(properties));
            }
            ScopeFrame frame = new ScopeFrame(CurrentScope.Value, (ValueTuple<string, object?>[])properties.Clone());
            CurrentScope.Value = frame;
            return frame;
        }

        /// <summary>
        /// Merges the active scopes (outermost first) and the call-site properties (last, so they win) into
        /// <see cref="StructuredProperties"/> and <see cref="Properties"/>. Leaves both null when there are none.
        /// </summary>
        /// <param name="log">The message to fill.</param>
        /// <param name="callProperties">The properties given at the call site, or null.</param>
        internal static void ApplyProperties(LogMessage log, (string Key, object? Value)[]? callProperties)
        {
            ScopeFrame? scope = CurrentScope.Value;
            bool hasCall = callProperties != null && callProperties.Length > 0;
            if (scope == null && !hasCall)
            {
                return;
            }
            Stack<ScopeFrame> frames = new Stack<ScopeFrame>();
            for (ScopeFrame? frame = scope; frame != null; frame = frame.Parent)
            {
                frames.Push(frame);
            }
            Dictionary<string, object?> merged = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (ScopeFrame frame in frames)
            {
                Add(merged, frame.Properties);
            }
            if (callProperties != null)
            {
                Add(merged, callProperties);
            }
            if (merged.Count == 0)
            {
                return;
            }
            log.StructuredProperties = merged;
            log.Properties = ToJson(merged);
        }

        /// <summary>
        /// Creates and raises a factory message with an explicit category (used by <see cref="LogSource"/>).
        /// </summary>
        /// <param name="messageType">The level.</param>
        /// <param name="message">The message text.</param>
        /// <param name="exception">The exception to append, or null.</param>
        /// <param name="category">The category, or null to derive it from the caller file.</param>
        /// <param name="callProperties">The properties given at the call site.</param>
        /// <param name="caller">The compiler-supplied member, file and line.</param>
        /// <returns>The raised message.</returns>
        internal static LogMessage Create(MessageType messageType, string? message, Exception? exception, string? category, (string Key, object? Value)[] callProperties, (string Member, string File, int Line) caller)
        {
            return new LogMessage(0, messageType, message, exception, category, callProperties, caller.Member, caller.File, caller.Line);
        }

        /// <summary>
        /// Creates and raises a message from a bridge (for example <see cref="LogMessageLogger"/>) that has no compiler
        /// caller information: the operation name is supplied instead of walked from the stack.
        /// </summary>
        /// <param name="messageType">The level.</param>
        /// <param name="message">The message text.</param>
        /// <param name="exception">The exception to append, or null.</param>
        /// <param name="category">The category.</param>
        /// <param name="operationName">The operation name to record.</param>
        /// <param name="callProperties">The properties of this entry.</param>
        /// <returns>The raised message.</returns>
        internal static LogMessage Emit(MessageType messageType, string? message, Exception? exception, string category, string operationName, (string Key, object? Value)[] callProperties)
        {
            LogMessage log = new LogMessage
            {
                timeStamp = DateTime.UtcNow,
                MessageSource = MessageSourceSetter,
                LocalOperationName = operationName,
                messageType = messageType,
                Category = category,
            };
            if (exception == null)
            {
                log.Message = message;
            }
            else
            {
                log.Message = message + Environment.NewLine + exception.ToString();
                log.ExceptionType = exception.GetType().FullName;
            }
            ApplyProperties(log, callProperties);
            RaiseLogAdded(log);
            return log;
        }

        /// <summary>
        /// Packs the inline call-site properties of a factory, skipping unused (null-key) slots.
        /// </summary>
        /// <param name="p1">First property slot.</param>
        /// <param name="p2">Second property slot.</param>
        /// <param name="p3">Third property slot.</param>
        /// <param name="p4">Fourth property slot.</param>
        /// <returns>The used slots, in order.</returns>
        internal static (string Key, object? Value)[] Pack((string Key, object? Value) p1, (string Key, object? Value) p2, (string Key, object? Value) p3, (string Key, object? Value) p4)
        {
            List<(string Key, object? Value)> list = new List<(string Key, object? Value)>(4);
            if (!string.IsNullOrEmpty(p1.Key)) list.Add(p1);
            if (!string.IsNullOrEmpty(p2.Key)) list.Add(p2);
            if (!string.IsNullOrEmpty(p3.Key)) list.Add(p3);
            if (!string.IsNullOrEmpty(p4.Key)) list.Add(p4);
            return list.ToArray();
        }

        /// <summary>
        /// Invariant text of a property value. Its ToString is caller code: if it throws, the failure is
        /// logged at Warning with the full exception and the value's type name is used, so logging never throws. Returns null when the value's ToString returns null.
        /// </summary>
        /// <param name="value">The property value.</param>
        /// <returns>The text, null, or a placeholder naming the type when its ToString threw.</returns>
        internal static string? SafeText(object value)
        {
            try
            {
                return value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                string? typeName = value.GetType().FullName;
                // Logged through LoggingFaults: a Warning with the full exception, and the console only when this runs while
                // another pipeline failure is being logged, so it cannot recurse without end.
                LoggingFaults.LogFailure($"ToString of a {typeName} log property threw; the type name was logged instead", ex);
                return "<" + typeName + " ToString threw " + ex.GetType().Name + ">";
            }
        }

        /// <summary>
        /// Serializes properties as a flat JSON object. Strings, booleans and numbers keep their JSON type; dates use the
        /// round-trip ("O") format; enums use their name; anything else is written as its invariant-culture text, so a
        /// property can never make logging throw.
        /// </summary>
        /// <param name="values">The merged properties.</param>
        /// <returns>The JSON object text.</returns>
        internal static string ToJson(IReadOnlyDictionary<string, object?> values)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream))
                {
                    writer.WriteStartObject();
                    foreach (KeyValuePair<string, object?> pair in values)
                    {
                        writer.WritePropertyName(pair.Key);
                        WriteValue(writer, pair.Value);
                    }
                    writer.WriteEndObject();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Copies properties into the merged set; later values replace earlier ones and empty keys are skipped.</summary>
        /// <param name="merged">The set being built.</param>
        /// <param name="items">The properties to add.</param>
        private static void Add(Dictionary<string, object?> merged, (string Key, object? Value)[] items)
        {
            foreach ((string key, object? value) in items)
            {
                if (!string.IsNullOrEmpty(key))
                {
                    merged[key] = value;
                }
            }
        }

        /// <summary>Writes the value as a JSON number when it is one of the integer types.</summary>
        /// <param name="writer">The JSON writer, positioned after a property name.</param>
        /// <param name="value">The property value.</param>
        /// <returns>True when it was written.</returns>
        private static bool TryWriteInteger(Utf8JsonWriter writer, object value)
        {
            switch (value)
            {
                case int number:
                    writer.WriteNumberValue(number);
                    return true;
                case long number:
                    writer.WriteNumberValue(number);
                    return true;
                case short number:
                    writer.WriteNumberValue(number);
                    return true;
                case byte number:
                    writer.WriteNumberValue(number);
                    return true;
                case uint number:
                    writer.WriteNumberValue(number);
                    return true;
                case ulong number:
                    writer.WriteNumberValue(number);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Writes decimals and finite floating point values as numbers, and everything else as text.</summary>
        /// <param name="writer">The JSON writer.</param>
        /// <param name="value">The property value.</param>
        private static void WriteFractionalOrText(Utf8JsonWriter writer, object value)
        {
            switch (value)
            {
                case decimal number:
                    writer.WriteNumberValue(number);
                    break;
                case double number when !double.IsNaN(number) && !double.IsInfinity(number):
                    writer.WriteNumberValue(number);
                    break;
                case float number when !float.IsNaN(number) && !float.IsInfinity(number):
                    writer.WriteNumberValue(number);
                    break;
                default:
                    writer.WriteStringValue(SafeText(value));
                    break;
            }
        }

        /// <summary>Writes one property value with the closest JSON type.</summary>
        /// <param name="writer">The JSON writer.</param>
        /// <param name="value">The property value, may be null.</param>
        private static void WriteValue(Utf8JsonWriter writer, object? value)
        {
            switch (value)
            {
                case null:
                    writer.WriteNullValue();
                    break;
                case string text:
                    writer.WriteStringValue(text);
                    break;
                case bool flag:
                    writer.WriteBooleanValue(flag);
                    break;
                case Enum enumValue:
                    writer.WriteStringValue(enumValue.ToString());
                    break;
                case DateTime date:
                    writer.WriteStringValue(date.ToString("O", CultureInfo.InvariantCulture));
                    break;
                case DateTimeOffset date:
                    writer.WriteStringValue(date.ToString("O", CultureInfo.InvariantCulture));
                    break;
                default:
                    if (!TryWriteInteger(writer, value))
                    {
                        WriteFractionalOrText(writer, value);
                    }
                    break;
            }
        }

        /// <summary>
        /// One level of <see cref="Scope"/>: an immutable link to its parent, so concurrent flows never share state.
        /// </summary>
        private sealed class ScopeFrame : IDisposable
        {
            /// <summary>Creates a frame on top of the enclosing scope.</summary>
            /// <param name="parent">The enclosing frame, or null for the outermost scope.</param>
            /// <param name="properties">The properties this scope adds.</param>
            internal ScopeFrame(ScopeFrame? parent, (string Key, object? Value)[] properties)
            {
                Parent = parent;
                Properties = properties;
            }

            /// <summary>The enclosing frame, or null.</summary>
            internal ScopeFrame? Parent { get; }

            /// <summary>The properties this scope adds.</summary>
            internal (string Key, object? Value)[] Properties { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                // Restore the enclosing scope only if this one is still current (a double dispose is a no-op).
                if (ReferenceEquals(CurrentScope.Value, this))
                {
                    CurrentScope.Value = Parent;
                }
            }
        }
    }
}
