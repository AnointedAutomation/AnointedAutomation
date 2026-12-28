// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.GrantKit.Trimming;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Bank
{
    internal static class AnswerTags
    {
        internal static bool HasTag(Answer answer, string tag)
        {
            for (int i = 0; i < answer.Tags.Count; i++)
            {
                if (string.Equals(answer.Tags[i], tag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
