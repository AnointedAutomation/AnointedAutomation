// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>The rule that counts the words of a text.
    /// <see cref="None"/> is the undetermined value and the trimmer refuses it.</summary>
    public enum WordCounting
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A word is a run of non-whitespace characters.</summary>
        Whitespace = 1,

        /// <summary>A word is a run of non-whitespace Unicode text elements.</summary>
        Unicode = 2
    }
}
