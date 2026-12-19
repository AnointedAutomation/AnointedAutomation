// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace AnointedAutomation.Deliverability.Spf
{
    /// <summary>
    /// One directive or modifier of an SPF record, parsed from one space-separated token (RFC 7208 section 12). The
    /// name is lower case whatever the record says, so callers compare it with <c>string.Equals</c> and never re-case
    /// it.
    /// </summary>
    internal sealed class SpfTerm
    {
        /// <summary>Creates a term.</summary>
        /// <param name="qualifier">The qualifier: <c>+</c>, <c>-</c>, <c>~</c> or <c>?</c>.</param>
        /// <param name="name">The lower-case mechanism or modifier name.</param>
        /// <param name="domain">The domain the term names, or null when it uses the record's own domain.</param>
        /// <param name="address">The network an <c>ip4</c> or <c>ip6</c> term names, or null.</param>
        /// <param name="prefixLength">The network prefix length for an <c>ip4</c> or <c>ip6</c> term.</param>
        /// <param name="hasMacro">True when the term uses a macro, so it is not followed.</param>
        /// <param name="raw">The token exactly as the record wrote it, for evidence.</param>
        internal SpfTerm(char qualifier, string name, string? domain, IPAddress? address, int prefixLength, bool hasMacro, string raw)
        {
            Qualifier = qualifier;
            Name = name;
            Domain = domain;
            Address = address;
            PrefixLength = prefixLength;
            HasMacro = hasMacro;
            Raw = raw;
        }

        /// <summary>The network an <c>ip4</c> or <c>ip6</c> term names, or null.</summary>
        internal IPAddress? Address { get; }

        /// <summary>The domain the term names, or null when it uses the record's own domain.</summary>
        internal string? Domain { get; }

        /// <summary>True when the term uses a macro, so it is not followed.</summary>
        internal bool HasMacro { get; }

        /// <summary>The lower-case mechanism or modifier name.</summary>
        internal string Name { get; }

        /// <summary>The network prefix length for an <c>ip4</c> or <c>ip6</c> term.</summary>
        internal int PrefixLength { get; }

        /// <summary>The qualifier: <c>+</c>, <c>-</c>, <c>~</c> or <c>?</c>.</summary>
        internal char Qualifier { get; }

        /// <summary>The token exactly as the record wrote it, for evidence.</summary>
        internal string Raw { get; }
    }

    /// <summary>
    /// One parsed SPF record: the terms in record order, the tokens that are not valid SPF, the <c>redirect</c> target
    /// and whether any macro appears. Parsing never throws for a bad token; the token is reported instead, so one
    /// mistake does not hide the rest of the record.
    /// </summary>
    internal sealed class SpfParsed
    {
        private readonly List<string> _syntaxErrors;
        private readonly List<SpfTerm> _terms;

        /// <summary>Creates a parsed record.</summary>
        /// <param name="terms">The terms in record order.</param>
        /// <param name="syntaxErrors">The tokens that are not valid SPF.</param>
        /// <param name="redirect">The <c>redirect</c> target, or null.</param>
        /// <param name="hasMacro">True when any term or the redirect uses a macro.</param>
        internal SpfParsed(List<SpfTerm> terms, List<string> syntaxErrors, string? redirect, bool hasMacro)
        {
            _terms = terms;
            _syntaxErrors = syntaxErrors;
            Redirect = redirect;
            HasMacro = hasMacro;
        }

        /// <summary>True when any term or the redirect uses a macro.</summary>
        internal bool HasMacro { get; }

        /// <summary>The <c>redirect</c> target, or null.</summary>
        internal string? Redirect { get; }

        /// <summary>The tokens that are not valid SPF, as written.</summary>
        internal IReadOnlyList<string> SyntaxErrors { get { return _syntaxErrors; } }

        /// <summary>The terms in record order.</summary>
        internal IReadOnlyList<SpfTerm> Terms { get { return _terms; } }
    }

    /// <summary>
    /// Parses one SPF record into its directives and modifiers, following the grammar of RFC 7208 section 12. Names are
    /// case-insensitive, an unknown mechanism is a syntax error that names the token, an unknown modifier is ignored
    /// (section 6), and every macro is checked against the grammar of section 7.1 without being expanded.
    /// </summary>
    internal static class SpfRecordParser
    {
        private const string TransformerDelimiters = ".-+,/_=rR";
        private const string Version = "v=spf1";

        /// <summary>Tells whether the text is an SPF record, by its version at the start.</summary>
        /// <param name="record">The record text.</param>
        /// <returns>True when the text starts with <c>v=spf1</c> and then a space or the end.</returns>
        internal static bool IsVersion(string record)
        {
            if (record.Length < Version.Length)
            {
                return false;
            }
            if (!record.StartsWith(Version, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return record.Length == Version.Length || record[Version.Length] == ' ';
        }

        /// <summary>Parses one SPF record.</summary>
        /// <param name="record">The record text, starting with <c>v=spf1</c>.</param>
        /// <returns>The terms, the syntax errors, the redirect target and whether a macro is present.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        /// <exception cref="ArgumentException">The record is not an SPF record.</exception>
        internal static SpfParsed Parse(string record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            string trimmed = record.Trim();
            if (!IsVersion(trimmed))
            {
                throw new ArgumentException("An SPF record starts with v=spf1.", nameof(record));
            }

            List<SpfTerm> terms = new List<SpfTerm>();
            List<string> syntaxErrors = new List<string>();
            string? redirect = null;
            bool hasMacro = false;

            string[] tokens = trimmed.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (token.IndexOf('=') >= 0)
                {
                    ParseModifier(token, ref redirect, ref hasMacro, syntaxErrors);
                    continue;
                }
                ParseDirective(token, terms, syntaxErrors, ref hasMacro);
            }

            return new SpfParsed(terms, syntaxErrors, redirect, hasMacro);
        }

        /// <summary>Checks the CIDR part an <c>a</c> or <c>mx</c> mechanism may carry (RFC 7208 section 5.3).</summary>
        /// <param name="text">The part after the first slash, for example <c>24</c>, <c>24//64</c> or <c>/64</c>.</param>
        /// <returns>True when the text is one IPv4 length, one IPv6 length or a dual length.</returns>
        private static bool CidrValid(string text)
        {
            if (text.Length == 0)
            {
                return false;
            }
            if (text.StartsWith("/", StringComparison.Ordinal))
            {
                return LengthValid(text.Substring(1), 128);
            }
            int dual = text.IndexOf("//", StringComparison.Ordinal);
            if (dual >= 0)
            {
                return LengthValid(text.Substring(0, dual), 32) && LengthValid(text.Substring(dual + 2), 128);
            }
            return LengthValid(text, 32);
        }

        /// <summary>Tells whether the text contains a macro.</summary>
        /// <param name="text">The text.</param>
        /// <returns>True when a percent sign appears.</returns>
        private static bool ContainsMacro(string text)
        {
            return text.IndexOf('%') >= 0;
        }

        /// <summary>Tells whether the character is a macro letter (RFC 7208 section 7.1).</summary>
        /// <param name="c">The character.</param>
        /// <returns>True for s, l, o, d, i, p, v, h, c, r or t, in either case.</returns>
        private static bool IsMacroLetter(char c)
        {
            return "slodipvhcrt".IndexOf(char.ToLowerInvariant(c)) >= 0;
        }

        private static bool IsTransformerChar(char c)
        {
            if (c >= '0' && c <= '9')
            {
                return true;
            }
            return TransformerDelimiters.IndexOf(c) >= 0 || IsMacroLetter(c);
        }

        /// <summary>Checks a decimal prefix length.</summary>
        /// <param name="text">The text, which must be digits only.</param>
        /// <param name="maximum">The largest accepted value.</param>
        /// <returns>True when the text is a number from 0 to the maximum.</returns>
        private static bool LengthValid(string text, int maximum)
        {
            if (text.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                {
                    return false;
                }
            }
            int length;
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out length))
            {
                return false;
            }
            return length >= 0 && length <= maximum;
        }

        /// <summary>Validates a macro-string against the grammar of RFC 7208 section 7.1 without expanding it.</summary>
        /// <param name="text">The text that may contain macros.</param>
        /// <returns>What is wrong with the syntax, or null when it is valid.</returns>
        private static string? MacroProblem(string text)
        {
            int i = 0;
            while (i < text.Length)
            {
                if (text[i] != '%')
                {
                    i++;
                    continue;
                }

                i++;
                if (i >= text.Length)
                {
                    return "a macro ends with a bare percent sign";
                }
                string? problem = MacroStep(text, ref i);
                if (problem != null)
                {
                    return problem;
                }
            }
            return null;
        }

        private static string? MacroStep(string text, ref int i)
        {
            char next = text[i];
            if (next == '%' || next == '_' || next == '-' || IsMacroLetter(next))
            {
                i++;
                return null;
            }
            if (next == '{')
            {
                return MacroTransformer(text, ref i);
            }
            return "a percent sign is followed by " + next;
        }

        private static string? MacroTransformer(string text, ref int i)
        {
            int close = text.IndexOf('}', i);
            if (close < 0)
            {
                return "a macro has no closing brace";
            }
            string? problem = TransformerProblem(text.Substring(i + 1, close - i - 1));
            if (problem != null)
            {
                return problem;
            }
            i = close + 1;
            return null;
        }

        /// <summary>Parses one mechanism with its qualifier.</summary>
        /// <param name="token">The token, as written.</param>
        /// <param name="parts">The parsed token parts.</param>
        /// <param name="terms">The list a valid term is added to.</param>
        /// <param name="syntaxErrors">The list a bad token is added to.</param>
        /// <param name="hasMacro">Set when the mechanism uses a macro.</param>
        private static void ParseAddressOrMx(string token, TokenParts parts, List<SpfTerm> terms, List<string> syntaxErrors, ref bool hasMacro)
        {
            string? domain = null;
            string? cidr = parts.InlineCidr;
            if (parts.HasValue)
            {
                if (parts.InlineCidr != null)
                {
                    syntaxErrors.Add(token);
                    return;
                }
                string parsedDomain;
                SplitValue(parts.Value, out parsedDomain, out cidr);
                if (parsedDomain.Length == 0 || MacroProblem(parsedDomain) != null)
                {
                    syntaxErrors.Add(token);
                    return;
                }
                domain = parsedDomain;
            }
            if (cidr != null && !CidrValid(cidr))
            {
                syntaxErrors.Add(token);
                return;
            }
            bool macro = domain != null && ContainsMacro(domain);
            if (macro)
            {
                hasMacro = true;
            }
            terms.Add(new SpfTerm(parts.Qualifier, parts.Name, domain, null, 0, macro, token));
        }

        private static void ParseAll(string token, TokenParts parts, List<SpfTerm> terms, List<string> syntaxErrors)
        {
            if (parts.HasValue || parts.InlineCidr != null)
            {
                syntaxErrors.Add(token);
                return;
            }
            terms.Add(new SpfTerm(parts.Qualifier, parts.Name, null, null, 0, false, token));
        }

        private static void ParseDirective(string token, List<SpfTerm> terms, List<string> syntaxErrors, ref bool hasMacro)
        {
            TokenParts? parts = TryReadToken(token);
            if (parts == null)
            {
                syntaxErrors.Add(token);
                return;
            }
            string name = parts.Name;
            if (string.Equals(name, "all", StringComparison.Ordinal))
            {
                ParseAll(token, parts, terms, syntaxErrors);
                return;
            }
            if (string.Equals(name, "ip4", StringComparison.Ordinal) || string.Equals(name, "ip6", StringComparison.Ordinal))
            {
                ParseIp(token, parts, terms, syntaxErrors);
                return;
            }
            if (string.Equals(name, "include", StringComparison.Ordinal) || string.Equals(name, "exists", StringComparison.Ordinal))
            {
                ParseIncludeOrExists(token, parts, terms, syntaxErrors, ref hasMacro);
                return;
            }
            if (string.Equals(name, "a", StringComparison.Ordinal) || string.Equals(name, "mx", StringComparison.Ordinal))
            {
                ParseAddressOrMx(token, parts, terms, syntaxErrors, ref hasMacro);
                return;
            }
            if (string.Equals(name, "ptr", StringComparison.Ordinal))
            {
                ParsePtr(token, parts, terms, syntaxErrors, ref hasMacro);
                return;
            }
            syntaxErrors.Add(token);
        }

        private static void ParseIncludeOrExists(string token, TokenParts parts, List<SpfTerm> terms, List<string> syntaxErrors, ref bool hasMacro)
        {
            if (!parts.HasValue || parts.Value.Length == 0 || parts.InlineCidr != null || MacroProblem(parts.Value) != null)
            {
                syntaxErrors.Add(token);
                return;
            }
            bool macro = ContainsMacro(parts.Value);
            if (macro)
            {
                hasMacro = true;
            }
            terms.Add(new SpfTerm(parts.Qualifier, parts.Name, parts.Value, null, 0, macro, token));
        }

        private static void ParseIp(string token, TokenParts parts, List<SpfTerm> terms, List<string> syntaxErrors)
        {
            bool ipv4 = string.Equals(parts.Name, "ip4", StringComparison.Ordinal);
            IPAddress? address;
            int prefixLength;
            if (!parts.HasValue || parts.InlineCidr != null || !TryParseNetwork(parts.Value, ipv4, out address, out prefixLength))
            {
                syntaxErrors.Add(token);
                return;
            }
            terms.Add(new SpfTerm(parts.Qualifier, parts.Name, null, address, prefixLength, false, token));
        }

        /// <summary>Parses one <c>name=value</c> modifier.</summary>
        /// <param name="token">The token, as written.</param>
        /// <param name="redirect">The redirect target seen so far.</param>
        /// <param name="hasMacro">Set when the modifier uses a macro.</param>
        /// <param name="syntaxErrors">The list a bad token is added to.</param>
        private static void ParseModifier(string token, ref string? redirect, ref bool hasMacro, List<string> syntaxErrors)
        {
            int equals = token.IndexOf('=');
            string name = token.Substring(0, equals).ToLowerInvariant();
            string value = token.Substring(equals + 1);

            if (string.Equals(name, "redirect", StringComparison.Ordinal))
            {
                if (value.Length == 0 || MacroProblem(value) != null || redirect != null)
                {
                    syntaxErrors.Add(token);
                    return;
                }
                if (ContainsMacro(value))
                {
                    hasMacro = true;
                }
                redirect = value;
                return;
            }

            if (string.Equals(name, "exp", StringComparison.Ordinal))
            {
                if (value.Length == 0 || MacroProblem(value) != null)
                {
                    syntaxErrors.Add(token);
                    return;
                }
                if (ContainsMacro(value))
                {
                    hasMacro = true;
                }
            }

            // Every other modifier is ignored (RFC 7208 section 6).
        }

        private static void ParsePtr(string token, TokenParts parts, List<SpfTerm> terms, List<string> syntaxErrors, ref bool hasMacro)
        {
            if (parts.InlineCidr != null)
            {
                syntaxErrors.Add(token);
                return;
            }
            string? domain = null;
            bool macro = false;
            if (parts.HasValue)
            {
                if (parts.Value.Length == 0 || parts.Value.IndexOf('/') >= 0 || MacroProblem(parts.Value) != null)
                {
                    syntaxErrors.Add(token);
                    return;
                }
                domain = parts.Value;
                if (ContainsMacro(parts.Value))
                {
                    macro = true;
                    hasMacro = true;
                }
            }
            terms.Add(new SpfTerm(parts.Qualifier, "ptr", domain, null, 0, macro, token));
        }

        private static void SplitValue(string value, out string domain, out string? cidr)
        {
            int slash = value.IndexOf('/');
            if (slash < 0)
            {
                domain = value;
                cidr = null;
                return;
            }
            domain = value.Substring(0, slash);
            cidr = value.Substring(slash + 1);
        }

        /// <summary>Validates the body of a <c>%{...}</c> transformer.</summary>
        /// <param name="body">The text between the braces.</param>
        /// <returns>What is wrong with the transformer, or null when it is valid.</returns>
        private static string? TransformerProblem(string body)
        {
            if (body.Length == 0)
            {
                return "a macro transformer is empty";
            }
            if (!IsMacroLetter(body[0]))
            {
                return "a macro transformer does not start with a macro letter";
            }
            for (int i = 1; i < body.Length; i++)
            {
                if (!IsTransformerChar(body[i]))
                {
                    return "a macro transformer has the character " + body[i];
                }
            }
            return null;
        }

        /// <summary>Parses an <c>ip4</c> or <c>ip6</c> value into an address and a prefix length.</summary>
        /// <param name="text">The value, with or without <c>/length</c>.</param>
        /// <param name="ipv4">True for IPv4, false for IPv6.</param>
        /// <param name="address">The network address when the value is valid.</param>
        /// <param name="prefixLength">The prefix length when the value is valid.</param>
        /// <returns>True when the value is a network of the requested family.</returns>
        private static bool TryParseNetwork(string text, bool ipv4, out IPAddress? address, out int prefixLength)
        {
            address = null;
            prefixLength = ipv4 ? 32 : 128;
            if (text.Length == 0)
            {
                return false;
            }

            int slash = text.IndexOf('/');
            string addressText = slash < 0 ? text : text.Substring(0, slash);
            IPAddress? parsed;
            if (!IPAddress.TryParse(addressText.Trim(), out parsed) || parsed == null)
            {
                return false;
            }
            if (ipv4 != (parsed.AddressFamily == AddressFamily.InterNetwork))
            {
                return false;
            }

            if (slash >= 0)
            {
                string lengthText = text.Substring(slash + 1);
                if (!LengthValid(lengthText, ipv4 ? 32 : 128))
                {
                    return false;
                }
                prefixLength = int.Parse(lengthText, NumberStyles.None, CultureInfo.InvariantCulture);
            }

            address = parsed;
            return true;
        }

        private static TokenParts? TryReadToken(string token)
        {
            int start = 0;
            char qualifier = '+';
            char first = token[0];
            if (first == '+' || first == '-' || first == '~' || first == '?')
            {
                qualifier = first;
                start = 1;
            }
            if (start >= token.Length)
            {
                return null;
            }

            string body = token.Substring(start);
            int colon = body.IndexOf(':');
            bool hasValue = colon >= 0;
            string namePart = hasValue ? body.Substring(0, colon) : body;
            string value = hasValue ? body.Substring(colon + 1) : string.Empty;
            string mechanismName = namePart;
            string? inlineCidr = null;
            int slash = namePart.IndexOf('/');
            if (slash >= 0)
            {
                mechanismName = namePart.Substring(0, slash);
                inlineCidr = namePart.Substring(slash + 1);
            }
            return new TokenParts(qualifier, mechanismName.ToLowerInvariant(), value, hasValue, inlineCidr);
        }

        private sealed class TokenParts
        {
            internal TokenParts(char qualifier, string name, string value, bool hasValue, string? inlineCidr)
            {
                Qualifier = qualifier;
                Name = name;
                Value = value;
                HasValue = hasValue;
                InlineCidr = inlineCidr;
            }

            internal bool HasValue { get; }

            internal string? InlineCidr { get; }

            internal string Name { get; }

            internal char Qualifier { get; }

            internal string Value { get; }
        }
    }
}
