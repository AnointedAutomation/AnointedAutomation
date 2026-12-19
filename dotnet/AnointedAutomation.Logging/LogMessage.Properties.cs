// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// Structured properties, scopes and categories for <see cref="LogMessage"/>.
    /// </summary>
    public partial class LogMessage
    {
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
        /// Captures the first non-logging stack frame as caller information for factories that take structured properties.
        /// </summary>
        /// <returns>The calling member, source file and line.</returns>
        internal static (string Member, string File, int Line) CaptureCaller()
        {
            StackTrace trace = new StackTrace(true);
            for (int index = 0; index < trace.FrameCount; index++)
            {
                StackFrame? frame = trace.GetFrame(index);
                System.Reflection.MethodBase? method = frame == null ? null : frame.GetMethod();
                if (frame == null || method == null)
                {
                    continue;
                }

                Type? declaringType = method.DeclaringType;
                if (declaringType != null
                    && (string.Equals(declaringType.Name, "LogMessage", StringComparison.Ordinal)
                        || string.Equals(declaringType.Name, "LogSource", StringComparison.Ordinal)))
                {
                    continue;
                }

                string? fileName = frame.GetFileName();
                if (fileName == null)
                {
                    return (CallerMemberNameFromMethod(method), string.Empty, 0);
                }
                return (CallerMemberNameFromMethod(method), fileName, frame.GetFileLineNumber());
            }

            return (string.Empty, string.Empty, 0);
        }

        /// <summary>
        /// Creates and raises a factory message with an explicit category (used by <see cref="LogSource"/>).
        /// </summary>
        internal static LogMessage Create(MessageType messageType, string? message, Exception? exception, string? category, (string Key, object? Value)[] callProperties, (string Member, string File, int Line) caller)
        {
            return new LogMessage(0, messageType, message, exception, category, callProperties, caller);
        }

        /// <summary>
        /// Creates and raises a message from a bridge (for example <see cref="LogMessageLogger"/>) that has no compiler
        /// caller information: the operation name is supplied instead of walked from the stack.
        /// </summary>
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
        /// Packs the call-site properties of a factory, skipping pairs with a null or empty key.
        /// </summary>
        /// <param name="properties">The call-site property pairs.</param>
        /// <returns>The non-empty property pairs in their original order.</returns>
        internal static (string Key, object? Value)[] Pack(params (string Key, object? Value)[] properties)
        {
            return properties.Where(property => !string.IsNullOrEmpty(property.Key)).ToArray();
        }

        /// <summary>
        /// Invariant text of a property value. Its ToString is caller code: if it throws, the failure is
        /// logged at Warning with the full exception and the value's type name is used, so logging never throws. Returns null when the value's ToString returns null.
        /// </summary>
        internal static string? SafeText(object value)
        {
            try
            {
                return value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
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

        /// <summary>
        /// Gets the source member name a compiler would pass through [CallerMemberName], unwrapping generated async,
        /// lambda and local-function method names.
        /// </summary>
        /// <param name="method">The stack frame method.</param>
        /// <returns>The source member name.</returns>
        private static string CallerMemberNameFromMethod(System.Reflection.MethodBase method)
        {
            string methodName = method.Name;
            if (string.Equals(methodName, "MoveNext", StringComparison.Ordinal))
            {
                string declaringTypeName = DescribeDeclaringType(method);
                int marker = declaringTypeName.IndexOf("+<", StringComparison.Ordinal);
                int end = marker < 0 ? -1 : declaringTypeName.IndexOf(">d", marker + 2, StringComparison.Ordinal);
                if (marker >= 0 && end > marker + 2)
                {
                    return UnwrapGeneratedName(declaringTypeName.Substring(marker + 2, end - marker - 2));
                }
            }
            return UnwrapGeneratedName(methodName);
        }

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

        /// <summary>
        /// Reduces a compiler-generated name such as &lt;Method&gt;b__0_0 or &lt;Type&gt;g__Local|0_0 to its source name.
        /// </summary>
        /// <param name="name">The generated or plain name.</param>
        /// <returns>The source name.</returns>
        private static string UnwrapGeneratedName(string name)
        {
            if (name.Length == 0 || name[0] != '<')
            {
                return name;
            }
            int local = name.IndexOf("g__", StringComparison.Ordinal);
            if (local >= 0)
            {
                int end = name.IndexOf('|', local + 3);
                if (end > local + 3)
                {
                    return name.Substring(local + 3, end - local - 3);
                }
            }
            int close = name.IndexOf('>');
            if (close > 1)
            {
                return name.Substring(1, close - 1);
            }
            return name.Substring(1);
        }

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
            internal ScopeFrame(ScopeFrame? parent, (string Key, object? Value)[] properties)
            {
                Parent = parent;
                Properties = properties;
            }

            internal ScopeFrame? Parent { get; }

            internal (string Key, object? Value)[] Properties { get; }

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
