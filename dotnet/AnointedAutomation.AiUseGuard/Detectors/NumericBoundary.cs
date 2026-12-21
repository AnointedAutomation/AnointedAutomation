// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>Shared boundaries for phone and Social Security number matches.</summary>
    internal static class NumericBoundary
    {
        /// <summary>Rejects adjacent letters, digits or underscores and hyphens connecting the match to more digits.</summary>
        internal static bool IsClean(string text, int start, int length)
        {
            return HasCleanStart(text, start) && HasCleanEnd(text, start + length);
        }

        /// <summary>Checks the character after the match and any digit following a hyphen.</summary>
        private static bool HasCleanEnd(string text, int end)
        {
            if (end < text.Length)
            {
                char after = text[end];
                if (char.IsLetterOrDigit(after) || after == '_')
                {
                    return false;
                }
                if (after == '-' && end + 1 < text.Length && char.IsDigit(text[end + 1]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Checks the character before the match and any digit preceding a hyphen.</summary>
        private static bool HasCleanStart(string text, int start)
        {
            if (start > 0)
            {
                char before = text[start - 1];
                if (char.IsLetterOrDigit(before) || before == '_')
                {
                    return false;
                }
                if (before == '-' && start > 1 && char.IsDigit(text[start - 2]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
