// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// The arguments of the private <see cref="LogMessage"/> factory constructor, bundled so the constructor stays
    /// within the parameter limit.
    /// </summary>
    internal sealed record LogMessageInput(
        long Id,
        MessageType MessageType,
        string? Message,
        Exception? Exception,
        string? Category,
        (string Key, object? Value)[]? CallProperties,
        string CallerMemberName,
        string CallerFilePath,
        int CallerLineNumber);
}
