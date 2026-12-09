// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Why a backup container could not be opened. <see cref="None"/> is the zero value.
    /// </summary>
    public enum BackupOpenError
    {
        /// <summary>No error; the backup opened.</summary>
        None = 0,
        /// <summary>The header or a segment is not well formed.</summary>
        Malformed = 1,
        /// <summary>The format, flags or segment size is not one this library writes.</summary>
        UnsupportedFormat = 2,
        /// <summary>The key or password is wrong, or a segment was changed.</summary>
        AuthFailed = 3,
        /// <summary>The final segment is missing.</summary>
        Truncated = 4,
        /// <summary>There are bytes after the final segment.</summary>
        TrailingData = 5
    }
}
