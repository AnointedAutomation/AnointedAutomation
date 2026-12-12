// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>A range of characters in a text: where a sentence or a clause starts and how long it is.</summary>
    internal readonly struct TextSpan
    {
        internal TextSpan(int start, int length)
        {
            this.start = start;
            this.length = length;
        }

        internal int start { get; }

        internal int length { get; }
    }
}
