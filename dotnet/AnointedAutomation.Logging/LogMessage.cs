// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
// Edited 2026-10-28: UTC timestamps, caller file:line, exception overloads, isolated LogAdded subscribers, long ids.
// Edited 2026-11-12: Debug/Trace, structured properties, scopes, categories, LogStoreCapture, pre-subscription buffer.
//Stewarded by Alexander Fields
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// Log Message Object for easier logging. Its members are PascalCase for reference types and camelCase for value types
    /// (the Anointed hybrid rule), and serializers write those names as they are or through the hybrid convention
    /// (<c>Message</c>, <c>MessageSource</c>, <c>messageType</c> and so on): nothing pins other names.
    /// </summary>
    public partial class LogMessage
    {

/// <summary>
        /// Most messages kept for the first <see cref="LogAdded"/> subscriber while none exists (startup ordering).
        /// When more arrive the oldest are dropped and the first subscriber receives one Warning with the dropped count.
        /// </summary>
        public const int PreSubscriptionBufferCapacity = 1000;

/// <summary>
        /// Value of <see cref="MessageSourceSetter"/> until the host names itself.
        /// </summary>
        public const string UnsetMessageSource = "You didn't set the name of your program!";

/// <summary>
        /// The process-wide subscriber list and startup buffer behind <see cref="LogAdded"/>.
        /// </summary>
        internal static readonly LogDispatcher Dispatcher = new LogDispatcher(PreSubscriptionBufferCapacity);

/// <summary>
        /// Default constructor for object initializers and deserializers.
        /// IMPORTANT: this constructor does NOT stamp a time, source or operation and does NOT raise
        /// <see cref="LogAdded"/>, so a message built this way never reaches any subscriber (log store, alerting).
        /// Use a factory (<see cref="Error(string, string, string, int)"/> and friends) or a typed constructor to emit a log.
        /// </summary>
        public LogMessage()
        {
        }

/// <summary>
        /// Factory constructor with an explicit category (null derives it from the caller file) and call-site properties
        /// (merged over the active <see cref="Scope"/> properties).
        /// </summary>
        private LogMessage(FactoryMessageRequest request)
        {
            string resolvedMemberName = request.CallerMemberName;
            string resolvedFilePath = request.CallerFilePath;
            int resolvedLineNumber = request.CallerLineNumber;
            if (string.IsNullOrEmpty(resolvedFilePath))
            {
                (resolvedMemberName, resolvedFilePath, resolvedLineNumber) = ResolveCallerFromStack();
            }
            this.id = request.Id;
            string? category = request.Category;
            if (category == null)
            {
                category = FileStem(resolvedFilePath);
            }
            this.Category = category;
            ApplyProperties(this, request.CallProperties);
            timeStamp = DateTime.UtcNow;
            MessageSource = MessageSourceSetter;
            this.CallerMemberName = string.IsNullOrEmpty(resolvedMemberName) ? null : resolvedMemberName;
            this.CallerFilePath = string.IsNullOrEmpty(resolvedFilePath) ? null : resolvedFilePath;
            this.callerLineNumber = resolvedLineNumber;
            LocalOperationName = FormatOperationName(resolvedMemberName, resolvedFilePath, resolvedLineNumber);
            if (LocalOperationName == null)
            {
                LocalOperationName = GetMethodNameFromStackTrace(new StackTrace());
            }
            this.messageType = request.MessageType;
            if (request.Exception == null)
            {
                this.Message = request.Message;
            }
            else
            {
                // The full ToString keeps the type, inner exceptions and the stack with file:line, so the message alone is complete.
                this.Message = request.Message + Environment.NewLine + request.Exception.ToString();
                ExceptionType = request.Exception.GetType().FullName;
            }
            RaiseLogAdded(this);
        }

/// <summary>
        /// Initializes a new instance of the <see cref="LogMessage"/> class with a message type and content,
        /// resolves the calling method from the stack and raises <see cref="LogAdded"/>.
        /// Prefer the static factories: they record the exact caller file and line at no runtime cost.
        /// </summary>
        /// <param name="messageType">The type of log message.</param>
        /// <param name="message">The log message content.</param>
        public LogMessage(MessageType messageType, string? message)
        {
            timeStamp = DateTime.UtcNow;
            MessageSource = MessageSourceSetter;
            LocalOperationName = GetMethodNameFromStackTrace(new StackTrace());
            this.messageType = messageType;
            this.Message = message;
            RaiseLogAdded(this);
        }

/// <summary>
        /// Initializes a new instance of the <see cref="LogMessage"/> class with an ID, message type and content,
        /// resolves the calling method from the stack and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">The identifier for the log message.</param>
        /// <param name="messageType">The type of log message.</param>
        /// <param name="message">The log message content.</param>
        public LogMessage(long id, MessageType messageType, string? message)
        {
            this.id = id;
            timeStamp = DateTime.UtcNow;
            MessageSource = MessageSourceSetter;
            LocalOperationName = GetMethodNameFromStackTrace(new StackTrace());
            this.messageType = messageType;
            this.Message = message;
            RaiseLogAdded(this);
        }

/// <summary>
        /// Factory constructor: uses the compiler-supplied caller information instead of a stack walk.
        /// </summary>
        private LogMessage(long id, MessageType messageType, string? message, Exception? exception, string callerMemberName, string callerFilePath, int callerLineNumber)
            : this(new FactoryMessageRequest
            {
                Id = id,
                MessageType = messageType,
                Message = message,
                Exception = exception,
                CallerMemberName = callerMemberName,
                CallerFilePath = callerFilePath,
                CallerLineNumber = callerLineNumber
            })
        {
        }

/// <summary>
        /// Gets or sets the calling source file supplied by the compiler (factories only), or null.
        /// </summary>
        public string? CallerFilePath { get; set; }

/// <summary>
        /// Gets or sets the calling source line supplied by the compiler (factories only), or 0.
        /// </summary>
        public int callerLineNumber { get; set; }

/// <summary>
        /// Gets or sets the calling member supplied by the compiler (factories only), or null.
        /// </summary>
        public string? CallerMemberName { get; set; }

/// <summary>
        /// Gets or sets an optional logger category (for bridges such as an ILogger provider), or null.
        /// </summary>
        public string? Category { get; set; }

/// <summary>
        /// Gets or sets the full type name of the exception passed to an exception overload, or null.
        /// </summary>
        public string? ExceptionType { get; set; }

/// <summary>
        /// Gets or sets the unique identifier for the log message.
        /// </summary>
        public long id { get; set; }

/// <summary>
        /// Gets or sets the name of the operation that generated the log. From a factory it is "File.Member:line"
        /// (exact call site); from a typed constructor it is "Namespace.Class.Method" resolved from the stack.
        /// </summary>
        public string? LocalOperationName { get; set; }

/// <summary>
        /// Gets or sets the log message content. Exception overloads append the full exception text (type, message,
        /// inner exceptions and stack trace).
        /// </summary>
        public string? Message { get; set; }

/// <summary>
        /// Gets or sets the source of the log message (typically the program name).
        /// </summary>
        public string? MessageSource { get; set; }

/// <summary>
        /// Gets or sets the default message source for all log messages.
        /// Default value indicates that the program name hasn't been set.
        /// </summary>
        public static string MessageSourceSetter { get; set; } = UnsetMessageSource;

/// <summary>
        /// Gets or sets the type of the log message (e.g., Error, Warning, Info).
        /// </summary>
        public MessageType messageType { get; set; }

/// <summary>
        /// Gets or sets optional structured properties as a JSON object, or null. The factories fill it from the
        /// <see cref="Scope"/> and call-site properties (see <see cref="StructuredProperties"/>).
        /// </summary>
        public string? Properties { get; set; }

/// <summary>
        /// Gets or sets an optional tenant or store identifier the log belongs to, or null.
        /// </summary>
        public string? StoreSlug { get; set; }

/// <summary>
        /// Gets or sets the structured properties (active scopes first, call-site values win on a repeated key), or null
        /// when there are none. <see cref="Properties"/> holds the same values as JSON, and is the field to persist: this one
        /// is in-memory only (internal setter, ignored by System.Text.Json; Newtonsoft.Json and the Mongo driver do write it), so persist <see cref="Properties"/> instead.
        /// Stored names of LogMessage changed in 3.0.0 with the PascalCase rename.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyDictionary<string, object?>? StructuredProperties { get; internal set; }

/// <summary>
        /// Gets or sets the UTC timestamp when the log message was created.
        /// </summary>
        public DateTime timeStamp { get; set; }

/// <summary>
        /// Event triggered when a new log message is added. Handlers run synchronously on the logging thread, so they
        /// must be fast and must not block (queue the work). Each subscriber is invoked in isolation: an exception in
        /// one subscriber is logged at Warning with the full exception (on <see cref="Console.Error"/> only when it happens while another such failure is being logged) and does not reach the logging caller or other subscribers.
        /// After <see cref="BufferUntilFirstSubscriber"/>, messages raised before the FIRST subscriber ever attaches are
        /// buffered (up to <see cref="PreSubscriptionBufferCapacity"/>) and delivered to that subscriber when it attaches.
        /// </summary>
        public static event LogAddedEventHandler LogAdded
        {
            add { Dispatcher.Subscribe(value); }
            remove { Dispatcher.Unsubscribe(value); }
        }

/// <summary>
        /// Opt-in for hosts: buffers messages raised before the first <see cref="LogAdded"/> subscriber attaches (up to
        /// <see cref="PreSubscriptionBufferCapacity"/>) and delivers them to it, so startup logs are not lost. Call it first
        /// thing in Main, before anything logs. Off by default, so libraries and test processes never hold or replay stale
        /// messages. Has no effect (returns false) once a subscriber has attached.
        /// </summary>
        /// <returns>True when buffering is on; false when a subscriber already attached.</returns>
        public static bool BufferUntilFirstSubscriber()
        {
            return Dispatcher.EnableBuffering();
        }

/// <summary>
        /// Creates a celebrate log message (MessageType.Celebrate) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Celebrate.</returns>
        public static LogMessage Celebrate(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Celebrate, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a celebrate log message (MessageType.Celebrate) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Celebrate.</returns>
        public static LogMessage Celebrate(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Celebrate, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a critical log message (MessageType.Critical) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Critical.</returns>
        public static LogMessage Critical(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Critical, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a critical log message (MessageType.Critical) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Critical.</returns>
        public static LogMessage Critical(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Critical, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a critical log message (MessageType.Critical) that carries the full exception (type, message, inner
        /// exceptions and stack trace with file:line) appended to <paramref name="message"/>, and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">What failed and the ids needed to act on it.</param>
        /// <param name="exception">The exception; null logs the message alone.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Critical.</returns>
        public static LogMessage Critical(string? message, Exception? exception, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Critical, message, exception, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an error log message (MessageType.Error) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Error.</returns>
        public static LogMessage Error(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Error, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an error log message (MessageType.Error) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Error.</returns>
        public static LogMessage Error(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Error, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an error log message (MessageType.Error) that carries the full exception (type, message, inner
        /// exceptions and stack trace with file:line) appended to <paramref name="message"/>, and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">What failed and the ids needed to act on it.</param>
        /// <param name="exception">The exception; null logs the message alone.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Error.</returns>
        public static LogMessage Error(string? message, Exception? exception, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Error, message, exception, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a message log message (MessageType.Message) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Message.</returns>
        public static LogMessage General(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Message, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a message log message (MessageType.Message) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Message.</returns>
        public static LogMessage General(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Message, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an informational log message (MessageType.Informational) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Informational.</returns>
        public static LogMessage Info(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Informational, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an informational log message (MessageType.Informational) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Informational.</returns>
        public static LogMessage Info(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Informational, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an informational log message (MessageType.Informational) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Informational.</returns>
        public static LogMessage Informational(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Informational, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates an informational log message (MessageType.Informational) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Informational.</returns>
        public static LogMessage Informational(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Informational, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a success log message (MessageType.Success) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Success.</returns>
        public static LogMessage Success(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Success, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a success log message (MessageType.Success) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Success.</returns>
        public static LogMessage Success(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Success, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a warning log message (MessageType.Warning) and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Warning.</returns>
        public static LogMessage Warning(string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Warning, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a warning log message (MessageType.Warning) with an id and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="id">ID of the log message.</param>
        /// <param name="message">The message.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Warning.</returns>
        public static LogMessage Warning(long id, string? message, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(id, MessageType.Warning, message, null, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Creates a warning log message (MessageType.Warning) that carries the full exception (type, message, inner
        /// exceptions and stack trace with file:line) appended to <paramref name="message"/>, and raises <see cref="LogAdded"/>.
        /// </summary>
        /// <param name="message">What failed and the ids needed to act on it.</param>
        /// <param name="exception">The exception; null logs the message alone.</param>
        /// <param name="callerMemberName">Supplied by the compiler; do not pass.</param>
        /// <param name="callerFilePath">Supplied by the compiler; do not pass.</param>
        /// <param name="callerLineNumber">Supplied by the compiler; do not pass.</param>
        /// <returns>A LogMessage instance with MessageType.Warning.</returns>
        public static LogMessage Warning(string? message, Exception? exception, [CallerMemberName] string callerMemberName = "", [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
        {
            return new LogMessage(0, MessageType.Warning, message, exception, callerMemberName, callerFilePath, callerLineNumber);
        }

/// <summary>
        /// Names where a method lives: its declaring type, or for methods with no declaring type (dynamic methods,
        /// module-level methods) the module name, so a log never loses its source.
        /// </summary>
        /// <param name="method">The method to describe.</param>
        /// <returns>The declaring type's full name, or the module name when there is no declaring type.</returns>
        internal static string DescribeDeclaringType(System.Reflection.MethodBase method)
        {
            if (method.DeclaringType != null && method.DeclaringType.FullName != null)
            {
                return method.DeclaringType.FullName;
            }
            return method.Module.Name;
        }

/// <summary>
        /// The file name without directory or extension ("C:\src\OrderService.cs" gives "OrderService"), used as the
        /// default category. Null or empty input gives null.
        /// </summary>
        /// <param name="file">A source file path.</param>
        /// <returns>The file stem, or null.</returns>
        internal static string? FileStem(string? file)
        {
            // An explicit null check (not IsNullOrEmpty) so net472, which has no NotNullWhen on it, sees file as non-null below.
            if (file == null || file.Length == 0)
            {
                return null;
            }
            int slash = Math.Max(file.LastIndexOf('/'), file.LastIndexOf('\\'));
            string fileName = slash >= 0 ? file.Substring(slash + 1) : file;
            int dot = fileName.LastIndexOf('.');
            return dot > 0 ? fileName.Substring(0, dot) : fileName;
        }

/// <summary>
        /// Builds "File.Member:line" from caller information, or null when the compiler supplied none.
        /// </summary>
        /// <param name="member">The calling member.</param>
        /// <param name="file">The calling source file.</param>
        /// <param name="line">The calling line.</param>
        /// <returns>The operation name, or null.</returns>
        internal static string? FormatOperationName(string? member, string? file, int line)
        {
            if (string.IsNullOrEmpty(member) || string.IsNullOrEmpty(file))
            {
                return null;
            }
            string? stem = FileStem(file);
            return line > 0 ? $"{stem}.{member}:{line}" : $"{stem}.{member}";
        }

private static string? FormatAsyncStateMachineName(string declaringTypeName)
        {
            int typeEnd = declaringTypeName.IndexOf("+<", StringComparison.Ordinal);
            if (typeEnd < 0) return null;
            int startIndex = typeEnd + 2;
            int endIndex = declaringTypeName.IndexOf(">d", startIndex, StringComparison.Ordinal);
            if (endIndex <= startIndex) return null;
            string actualMethodName = declaringTypeName.Substring(startIndex, endIndex - startIndex);
            return declaringTypeName.Substring(0, typeEnd) + "." + actualMethodName;
        }

private static string? FormatFallbackFrame(StackTrace stackTrace)
        {
            StackFrame? fallbackFrame = stackTrace.GetFrame(1);
            if (fallbackFrame == null)
            {
                return null;
            }
            System.Reflection.MethodBase? method = fallbackFrame.GetMethod();
            return method == null ? null : $"{DescribeDeclaringType(method)}.{method.Name}";
        }

private static string? FormatFrameMethod(System.Reflection.MethodBase method)
        {
            string declaringTypeName = DescribeDeclaringType(method);
            string methodName = method.Name;
            if (string.Equals(methodName, "MoveNext", StringComparison.Ordinal) && declaringTypeName.Contains("+<") && declaringTypeName.Contains(">d"))
            {
                return FormatAsyncStateMachineName(declaringTypeName);
            }
            if (methodName.Contains("<") && methodName.Contains(">"))
            {
                return null;
            }
            return $"{declaringTypeName}.{methodName}";
        }

private static string? GetCallerMemberName(System.Reflection.MethodBase method)
        {
            string declaringTypeName = DescribeDeclaringType(method);
            string methodName = method.Name;
            if (string.Equals(methodName, "MoveNext", StringComparison.Ordinal) && declaringTypeName.Contains("+<") && declaringTypeName.Contains(">d"))
            {
                string? asyncName = FormatAsyncStateMachineName(declaringTypeName);
                if (asyncName == null) return null;
                int dot = asyncName.LastIndexOf('.');
                return dot >= 0 ? asyncName.Substring(dot + 1) : asyncName;
            }
            if (methodName.Contains("<") && methodName.Contains(">"))
            {
                return null;
            }
            return methodName;
        }

/// <summary>
        /// Extracts the actual method name from async state machine types.
        /// </summary>
        /// <param name="stackTrace">The stack trace to analyze.</param>
        /// <returns>The formatted method name.</returns>
        private static string GetMethodNameFromStackTrace(StackTrace stackTrace)
        {
            for (int i = 1; i < stackTrace.FrameCount; i++)
            {
                StackFrame? frame = stackTrace.GetFrame(i);
                if (frame == null) continue;
                System.Reflection.MethodBase? method = frame.GetMethod();
                if (method == null || IsLogMessageType(method)) continue;
                string? name = FormatFrameMethod(method);
                if (name != null)
                {
                    return name;
                }
            }

            string? fallback = FormatFallbackFrame(stackTrace);
            if (fallback != null)
            {
                return fallback;
            }
            return $"unresolved caller (stack frames: {stackTrace.FrameCount})";
        }

private static bool IsLoggingWrapperType(System.Reflection.MethodBase method)
        {
            Type? declaringType = method.DeclaringType;
            if (declaringType == null) return false;
            return string.Equals(declaringType.Name, "LogMessage", StringComparison.Ordinal)
                || string.Equals(declaringType.Name, "LogSource", StringComparison.Ordinal)
                || string.Equals(declaringType.Name, "LoggingFaults", StringComparison.Ordinal)
                || string.Equals(declaringType.Name, "LogDispatcher", StringComparison.Ordinal);
        }

private static bool IsLogMessageType(System.Reflection.MethodBase method)
        {
            return method.DeclaringType != null && string.Equals(method.DeclaringType.Name, "LogMessage", StringComparison.Ordinal);
        }

/// <summary>
        /// Records the message in every active <see cref="LogStoreCapture"/> of this async flow, then hands it to the
        /// <see cref="LogAdded"/> subscribers (or to the pre-subscription buffer when none has subscribed yet).
        /// </summary>
        /// <param name="log">The new message.</param>
        private static void RaiseLogAdded(LogMessage log)
        {
            LogStoreCapture.Record(log);
            Dispatcher.Raise(log);
        }

private static (string MemberName, string FilePath, int LineNumber) ResolveCallerFromStack()
        {
            StackTrace stackTrace = new StackTrace(true);
            for (int i = 1; i < stackTrace.FrameCount; i++)
            {
                StackFrame? frame = stackTrace.GetFrame(i);
                if (frame == null) continue;
                System.Reflection.MethodBase? method = frame.GetMethod();
                if (method == null || IsLoggingWrapperType(method)) continue;
                string? memberName = GetCallerMemberName(method);
                if (memberName == null) continue;
                string? filePath = frame.GetFileName();
                if (filePath == null)
                {
                    filePath = string.Empty;
                }
                return (memberName, filePath, frame.GetFileLineNumber());
            }
            return (string.Empty, string.Empty, 0);
        }

// Define the delegate and event
        /// <summary>
        /// Delegate for handling log message events.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The log message event arguments.</param>
        public delegate void LogAddedEventHandler(object sender, LogMessageEventArgs e);
}

    /// <summary>
    /// Event arguments for log message events.
    /// </summary>
    public partial class LogMessage
    {
        private sealed class FactoryMessageRequest
        {
            internal string CallerFilePath { get; set; } = string.Empty;

            internal int CallerLineNumber { get; set; }

            internal string CallerMemberName { get; set; } = string.Empty;

            internal (string Key, object? Value)[]? CallProperties { get; set; }

            internal string? Category { get; set; }

            internal Exception? Exception { get; set; }

            internal long Id { get; set; }

            internal string? Message { get; set; }

            internal MessageType MessageType { get; set; }
        }
    }

    /// <summary>
    /// Event arguments for log message events.
    /// </summary>
    public class LogMessageEventArgs : System.EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LogMessageEventArgs"/> class.
        /// </summary>
        /// <param name="logMessage">The log message associated with this event; must not be null.</param>
        public LogMessageEventArgs(LogMessage logMessage)
        {
            if (logMessage == null)
            {
                throw new ArgumentNullException(nameof(logMessage));
            }
            Log = logMessage;
        }

        /// <summary>
        /// Gets the log message associated with this event.
        /// </summary>
        public LogMessage Log { get; }
    }
}
