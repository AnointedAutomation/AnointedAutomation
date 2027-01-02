// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace AnointedAutomation.Deliverability.Spf
{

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
}
