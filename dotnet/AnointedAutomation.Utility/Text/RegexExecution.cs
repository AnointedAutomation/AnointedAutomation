// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AnointedAutomation.Logging;

namespace AnointedAutomation
{
    /// <summary>Logs a timed-out operation without recording the scanned input or treating it as a negative match.</summary>
    public static class RegexExecution
    {
        /// <summary>Tests whether the expression matches, logging and propagating timeouts.</summary>
        public static bool CheckedIsMatch(this Regex pattern, string input, [CallerMemberName] string operation = "")
        {
            return Run(() => pattern.IsMatch(input), operation);
        }

        /// <summary>Returns the first match, logging and propagating timeouts.</summary>
        public static Match CheckedMatch(this Regex pattern, string input, [CallerMemberName] string operation = "")
        {
            return Run(() => pattern.Match(input), operation);
        }

        /// <summary>Enumerates matches while applying timeout logging to each step.</summary>
        public static IEnumerable<Match> ReadMatches(this Regex pattern, string input, [CallerMemberName] string operation = "")
        {
            Match match = Run(() => pattern.Match(input), operation);
            while (match.Success)
            {
                yield return match;
                match = Run(match.NextMatch, operation);
            }
        }

        /// <summary>Runs a regex operation, logging a timeout without disclosing the input and then rethrowing it.</summary>
        public static T Run<T>(Func<T> evaluate, [CallerMemberName] string operation = "")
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
