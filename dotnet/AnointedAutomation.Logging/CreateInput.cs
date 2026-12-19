// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// The arguments of <see cref="LogMessage.Create(CreateInput)"/>, bundled so the method stays within the
    /// parameter limit.
    /// </summary>
    internal sealed record CreateInput(
        MessageType MessageType,
        string? Message,
        Exception? Exception,
        string? Category,
        (string Key, object? Value)[] CallProperties,
        string CallerMemberName,
        string CallerFilePath,
        int CallerLineNumber);
}
