// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.Extensions.Logging;

namespace AnointedAutomation.Logging
{
    /// <summary>
    /// <see cref="ILoggerProvider"/> creating <see cref="LogMessageLogger"/>s, for SDKs that take an ILoggerFactory:
    /// <c>new LoggerFactory(new[] { new LogMessageLoggerProvider(LogLevel.Warning) })</c>.
    /// </summary>
    public sealed class LogMessageLoggerProvider : ILoggerProvider
    {
        private readonly LogLevel _minimumLevel;

        /// <summary>
        /// Creates the provider.
        /// </summary>
        /// <param name="minimumLevel">Lowest level its loggers write.</param>
        public LogMessageLoggerProvider(LogLevel minimumLevel)
        {
            _minimumLevel = minimumLevel;
        }

        /// <inheritdoc />
        public ILogger CreateLogger(string categoryName)
        {
            return new LogMessageLogger(categoryName, _minimumLevel);
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}

// Jesus is King ✝️