// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when every catch block in the product source writes the caught exception to the log before it handles,
    /// returns or rethrows it. A catch that does not log is reported as Partial, an empty catch fails outright, and a catch
    /// that only takes shutdown cancellation is the quiet case, counted as neither. Test projects are harnesses rather than
    /// product behaviour, so a test that asserts a throw never has to write the product log.
    /// </summary>
    internal sealed class Soc2ExceptionLoggingCollector : Soc2Collector
    {
        /// <summary>
        /// The catch keyword.
        /// </summary>
        private const string CatchKeyword = "catch";

        /// <summary>
        /// The C# exception filter keyword that may follow a catch clause.
        /// </summary>
        private const string WhenKeyword = "when";

        /// <summary>
        /// Matches the start of a member access that is not <c>ToString()</c>: <c>.Message</c>, <c>?.StackTrace</c>.
        /// </summary>
        private static readonly Regex OtherMemberAccessPattern = new Regex(
            @"^\s*\??\.(?!\s*ToString\s*\(\s*\))",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The exception types that report shutdown cancellation, the one case that is expected to be quiet: a service
        /// stopping is not a failure to record, and a debug line written only to satisfy an audit would ship for nothing.
        /// </summary>
        private static readonly string[] QuietCatchTypes =
        {
            "OperationCanceledException", "TaskCanceledException", "CancellationException"
        };

        /// <summary>
        /// Matches a typed catch clause: a C# or Java type with an optional variable (<c>Type name</c>) or a Kotlin name
        /// and type (<c>name: Type</c>). A promise handler carries no declared type, so it never matches.
        /// </summary>
        private static readonly Regex TypedCatchClausePattern = new Regex(
            @"^\s*(?:[A-Za-z_][\w.]*(?:<[^<>]*>)?(?:\s+[A-Za-z_]\w*)?|[A-Za-z_]\w*\s*:\s*[A-Za-z_][\w.]*\??)\s*$",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2ExceptionLoggingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes when every catch writes the caught exception to the log, reports Partial when some do not, fails on an
        /// empty catch and is not applicable when the product source catches nothing but shutdown cancellation.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int emptyCatches = 0;
            int unrecordedCatches = 0;
            ScannedFile? firstCatch = null;
            int firstCatchLine = 0;

            foreach ((ScannedFile file, int line, string? clause, string body) in CatchBlocks())
            {
                if (firstCatch == null)
                {
                    firstCatch = file;
                    firstCatchLine = line;
                }

                // The control asks for a log line in the catch itself: rethrowing the exception or handing it to a
                // handler is better than losing it, but nothing records the failure where it happened, so it is Partial.
                if (LoggingMarkers.LogCallPattern.CheckedIsMatch(body) || LogsCaughtException(body, CaughtVariable(clause)))
                {
                    continue;
                }

                bool empty = IsEmpty(body);
                if (empty)
                {
                    emptyCatches++;
                }
                else
                {
                    unrecordedCatches++;
                }

                AddUnloggedFinding(result, file, line, empty);
            }

            // An empty catch loses the failure outright. A catch that rethrows, hands the exception on or returns a fallback
            // still decided something, so it is reported as Partial: handled, but never written to the log.
            if (emptyCatches > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            if (unrecordedCatches > 0)
            {
                result.status = ControlStatus.Partial;
                return;
            }

            if (firstCatch == null)
            {
                NotApplicable(result, "The product source catches no exception, so there is no unlogged failure to find.");
                return;
            }

            Pass(
                result,
                "Every catch block writes the caught exception to the log.",
                firstCatch.Path,
                firstCatchLine);
        }

        /// <summary>
        /// Reads the name a catch clause gives the caught exception: <c>ex</c> in <c>(Exception ex)</c>, <c>e</c> in
        /// <c>(e: Exception)</c> and <c>err</c> in <c>.catch(err =&gt; ...)</c>. A clause that names only a type has no name,
        /// because nothing holds the exception to pass on.
        /// </summary>
        /// <param name="clause">The catch clause without its parentheses, or null.</param>
        /// <returns>The variable name, or null when the clause declares none.</returns>
        internal static string? CaughtVariable(string? clause)
        {
            if (clause == null)
            {
                return null;
            }

            string declared = CatchDeclaration(clause);

            string[] parts = declared.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return null;
            }

            string name = parts[parts.Length - 1].TrimEnd('?');
            if (name.Length == 0 || !char.IsLetter(name[0]))
            {
                return null;
            }

            // A clause that names only a type, as catch (Exception) does, holds no variable to pass on.
            if (parts.Length == 1 && !char.IsLower(name[0]))
            {
                return null;
            }

            return name;
        }

        private void AddUnloggedFinding(ControlResult result, ScannedFile file, int line, bool empty)
        {
            if (result.Findings.Count < MaxFindings)
            {
                result.Findings.Add(InFile(
                    file.Path,
                    line,
                    FindingSeverity.Medium,
                    empty
                        ? "An empty catch block does not log the caught exception, so the failure is lost."
                        : "A catch block does not write the caught exception to the log before it handles, returns or rethrows it, so no log line records the failure."));
            }
        }

        private IEnumerable<(ScannedFile File, int Line, string? Clause, string Body)> CatchBlocks()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string text = file.Text;
                string[] lines = text.Split('\n');
                int lineStart = 0;
                for (int i = 0; i < lines.Length; lineStart += lines[i].Length + 1, i++)
                {
                    int keyword = CatchKeywordIndex(lines[i]);
                    if (keyword < 0)
                    {
                        continue;
                    }

                    string? clause = CatchClause(text, lineStart + keyword + CatchKeyword.Length);
                    if (IsQuietCancellation(clause))
                    {
                        // Shutdown cancellation is the documented quiet case: stopping is not a failure to record, and a
                        // debug line written only to please an audit would ship for nothing.
                        continue;
                    }

                    string? body = CatchBody(text, lineStart + keyword + CatchKeyword.Length);
                    if (body == null)
                    {
                        continue;
                    }
                    yield return (file, i + 1, clause, body);
                }
            }
        }

        /// <summary>
        /// Reads the body of the catch block whose keyword ends at a position: the text between the block braces, or the
        /// handler of a promise style <c>.catch(handler)</c>. The catch clause itself (the caught type and variable name)
        /// is never part of the body, so a name such as <c>error</c> cannot pass as logging.
        /// </summary>
        /// <param name="text">The whole file text.</param>
        /// <param name="position">The position just after the catch keyword.</param>
        /// <returns>The body, or null when the keyword does not open a catch block (for example a word in a string).</returns>
        private static string? CatchBody(string text, int position)
        {
            int cursor = SkipSpaces(text, position);
            string? clause = null;
            if (cursor < text.Length && text[cursor] == '(')
            {
                int close = MatchingClose(text, cursor, '(', ')');
                if (close < 0)
                {
                    return null;
                }

                clause = text.Substring(cursor + 1, close - cursor - 1);
                cursor = SkipSpaces(text, close + 1);
                cursor = SkipExceptionFilter(text, cursor);
                if (cursor < 0)
                {
                    return null;
                }
            }

            if (cursor < text.Length && text[cursor] == '{')
            {
                int close = MatchingClose(text, cursor, '{', '}');
                if (close < 0)
                {
                    return null;
                }

                return text.Substring(cursor + 1, close - cursor - 1);
            }

            // A promise style handler written with an arrow, .catch(err => ...) or .catch((err) => ...), so the body is
            // what follows the arrow rather than the parameter that names the caught exception.
            if (clause != null)
            {
                int arrow = clause.IndexOf("=>", StringComparison.Ordinal);
                if (arrow >= 0)
                {
                    return clause.Substring(arrow + 2);
                }
            }

            return clause;
        }

        /// <summary>
        /// Reads the text inside a catch clause's parentheses, so the caught type can be read without its variable.
        /// </summary>
        /// <param name="text">The whole file text.</param>
        /// <param name="position">The position just after the catch keyword.</param>
        /// <returns>The clause, or null when the keyword does not open one.</returns>
        private static string? CatchClause(string text, int position)
        {
            int cursor = SkipSpaces(text, position);
            if (cursor >= text.Length || text[cursor] != '(')
            {
                return null;
            }

            int close = MatchingClose(text, cursor, '(', ')');
            if (close < 0)
            {
                return null;
            }

            return text.Substring(cursor + 1, close - cursor - 1);
        }

        private static string CatchDeclaration(string clause)
        {
            string declared = clause;
            int arrow = declared.IndexOf("=>", StringComparison.Ordinal);
            if (arrow >= 0)
            {
                declared = declared.Substring(0, arrow);
            }

            declared = declared.Trim();
            if (declared.StartsWith("(", StringComparison.Ordinal))
            {
                int close = MatchingClose(declared, 0, '(', ')');
                declared = close > 0 ? declared.Substring(1, close - 1) : declared.Substring(1);
            }

            int colon = declared.IndexOf(':', StringComparison.Ordinal);
            if (colon >= 0)
            {
                declared = declared.Substring(0, colon);
            }
            return declared;
        }

        /// <summary>
        /// Finds the catch keyword on a line, ignoring comment lines.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <returns>The index of the keyword as a whole word, or -1 when the line carries none.</returns>
        private static int CatchKeywordIndex(string line)
        {
            int indent = line.Length - line.TrimStart().Length;
            string trimmed = line.Trim();
            if (trimmed.Length == 0
                || trimmed.StartsWith("//", StringComparison.Ordinal)
                || trimmed.StartsWith("*", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                return -1;
            }

            int index = trimmed.IndexOf(CatchKeyword, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return -1;
            }

            bool before = index == 0 || !IsNameCharacter(trimmed[index - 1]);
            int after = index + CatchKeyword.Length;
            bool afterOk = after >= trimmed.Length || !IsNameCharacter(trimmed[after]);
            if (!before || !afterOk)
            {
                return -1;
            }

            return indent + index;
        }

        /// <summary>
        /// Tells whether a catch body holds nothing but white space and comments, which is the shape of a forgotten error
        /// rather than of a decision about it.
        /// </summary>
        /// <param name="body">The catch body.</param>
        /// <returns>True when the body carries no statement.</returns>
        private static bool IsEmpty(string body)
        {
            foreach (string line in body.Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0
                    || trimmed.StartsWith("//", StringComparison.Ordinal)
                    || trimmed.StartsWith("/*", StringComparison.Ordinal)
                    || trimmed.StartsWith("*", StringComparison.Ordinal)
                    || trimmed.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// Tells whether a character can be part of a name.
        /// </summary>
        /// <param name="character">The character.</param>
        /// <returns>True for a letter, digit or underscore.</returns>
        private static bool IsNameCharacter(char character)
        {
            return char.IsLetterOrDigit(character) || character == '_';
        }

        /// <summary>
        /// Tells whether the text after a variable reads one of its members other than <c>ToString()</c>, such as
        /// <c>.Message</c> or <c>?.StackTrace</c>.
        /// </summary>
        /// <param name="text">The code to read.</param>
        /// <param name="after">The index just past the variable.</param>
        /// <returns>True when a member other than <c>ToString()</c> is read.</returns>
        private static bool IsOtherMemberAccess(string text, int after)
        {
            return OtherMemberAccessPattern.CheckedIsMatch(text.Substring(after));
        }

        /// <summary>
        /// Tells whether a catch clause only takes shutdown cancellation, the documented quiet case, which is neither a
        /// failure to record nor evidence that the codebase logs what it catches. Only a typed clause is exempt: a promise
        /// handler, <c>.catch(error =&gt; { ... })</c>, carries its whole body in the parentheses, so a cancellation type it
        /// merely mentions inside the handler is not the caught type and must not excuse a swallowed failure.
        /// </summary>
        /// <param name="clause">The catch clause without its parentheses, or null.</param>
        /// <returns>True when the clause declares a cancellation type.</returns>
        private static bool IsQuietCancellation(string? clause)
        {
            if (clause == null || !TypedCatchClausePattern.CheckedIsMatch(clause))
            {
                return false;
            }

            return QuietCatchTypes.Any(type => RegexExecution.Run(() => Regex.IsMatch(clause, "\\b" + type + "\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2))));
        }

        /// <summary>
        /// Tells whether a catch body hands the caught exception to a project log helper, so a wrapper that persists the
        /// exception through the logging library counts as a log line where the failure happened.
        /// </summary>
        /// <param name="body">The catch body.</param>
        /// <param name="variable">The name the catch clause gives the caught exception, or null when it names none.</param>
        /// <returns>True when a log helper is called with the caught exception.</returns>
        private static bool LogsCaughtException(string body, string? variable)
        {
            if (variable == null)
            {
                return false;
            }

            foreach (Match match in LoggingMarkers.LogHelperCallPattern.ReadMatches(body))
            {
                int open = match.Index + match.Length - 1;
                int close = MatchingClose(body, open, '(', ')');
                string arguments = close < 0
                    ? body.Substring(open + 1)
                    : body.Substring(open + 1, close - open - 1);
                if (NamesVariable(arguments, variable))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds the bracket that closes the one at a position, counting nested pairs.
        /// </summary>
        /// <param name="text">The whole file text.</param>
        /// <param name="open">The position of the opening bracket.</param>
        /// <param name="opening">The opening bracket.</param>
        /// <param name="closing">The closing bracket.</param>
        /// <returns>The position of the closing bracket, or -1 when it never closes.</returns>
        private static int MatchingClose(string text, int open, char opening, char closing)
        {
            int depth = 0;
            for (int i = open; i < text.Length; i++)
            {
                if (text[i] == opening)
                {
                    depth++;
                }
                else if (text[i] == closing)
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// Tells whether a piece of code hands a variable on as a whole word, so <c>ex</c> is found in
        /// <c>LogFailure(why, ex)</c> and <c>LogFailure(why, ex.ToString())</c> and not in <c>Expected</c>, <c>ex.Message</c>
        /// or <c>other.ex</c>: the message alone drops the type and the stack, so it does not record the exception.
        /// </summary>
        /// <param name="text">The code to read.</param>
        /// <param name="name">The variable name.</param>
        /// <returns>True when the variable, or its <c>ToString()</c>, appears as a whole word.</returns>
        private static bool NamesVariable(string text, string name)
        {
            int index = text.IndexOf(name, StringComparison.Ordinal);
            while (index >= 0)
            {
                bool before = index == 0 || (!IsNameCharacter(text[index - 1]) && text[index - 1] != '.');
                int after = index + name.Length;
                bool afterOk = after >= text.Length || !IsNameCharacter(text[after]);
                if (before && afterOk && !IsOtherMemberAccess(text, after))
                {
                    return true;
                }

                index = text.IndexOf(name, index + 1, StringComparison.Ordinal);
            }

            return false;
        }

        /// <summary>
        /// Skips a C# exception filter (<c>when (condition)</c>) after a catch clause.
        /// </summary>
        /// <param name="text">The whole file text.</param>
        /// <param name="position">The position after the catch clause.</param>
        /// <returns>The position after the filter (unchanged when there is none), or -1 when the filter never closes.</returns>
        private static int SkipExceptionFilter(string text, int position)
        {
            int after = position + WhenKeyword.Length;
            if (after > text.Length
                || string.CompareOrdinal(text, position, WhenKeyword, 0, WhenKeyword.Length) != 0
                || (after < text.Length && IsNameCharacter(text[after])))
            {
                return position;
            }

            int open = SkipSpaces(text, after);
            if (open >= text.Length || text[open] != '(')
            {
                return position;
            }

            int close = MatchingClose(text, open, '(', ')');
            if (close < 0)
            {
                return -1;
            }

            return SkipSpaces(text, close + 1);
        }
    }
}
