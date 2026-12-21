// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation
{
    /// <summary>Logs a timed-out operation without recording the scanned input or treating it as a negative match.</summary>
    internal static class RegexExecution
    {
        internal static bool CheckedIsMatch(this Regex pattern, string input, [CallerMemberName] string operation = "")
        {
            return Run(() => pattern.IsMatch(input), operation);
        }

        internal static Match CheckedMatch(this Regex pattern, string input, [CallerMemberName] string operation = "")
        {
            return Run(() => pattern.Match(input), operation);
        }

        internal static IEnumerable<Match> ReadMatches(this Regex pattern, string input, [CallerMemberName] string operation = "")
        {
            Match match = Run(() => pattern.Match(input), operation);
            while (match.Success)
            {
                yield return match;
                match = Run(match.NextMatch, operation);
            }
        }

        internal static T Run<T>(Func<T> evaluate, [CallerMemberName] string operation = "")
        {
            try
            {
                return evaluate();
            }
            catch (RegexMatchTimeoutException exception)
            {
                LogMessage.Warning("Regex match timed out in " + operation + ".", exception);
                throw;
            }
        }
    }
}
