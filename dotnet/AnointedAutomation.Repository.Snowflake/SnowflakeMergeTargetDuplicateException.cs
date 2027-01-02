// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Thrown when the target already contains duplicate keys.</summary>
public sealed class SnowflakeMergeTargetDuplicateException : InvalidOperationException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">Message describing the target duplicates.</param>
    public SnowflakeMergeTargetDuplicateException(string message)
        : base(message)
    {
    }
}