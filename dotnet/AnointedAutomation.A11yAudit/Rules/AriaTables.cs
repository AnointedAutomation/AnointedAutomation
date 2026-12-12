// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>The value shape WAI-ARIA 1.2 gives a state or property, so a static check knows what a value may be.</summary>
    internal enum AriaValueKind
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary><c>true</c> or <c>false</c>.</summary>
        Boolean = 1,

        /// <summary><c>true</c>, <c>false</c> or <c>mixed</c>.</summary>
        Tristate = 2,

        /// <summary><c>true</c>, <c>false</c> or <c>undefined</c>.</summary>
        BooleanUndefined = 3,

        /// <summary>One id that must be in the page.</summary>
        IdReference = 4,

        /// <summary>A space-separated list of ids, each of which must be in the page.</summary>
        IdReferenceList = 5,

        /// <summary>A whole number.</summary>
        Integer = 6,

        /// <summary>A decimal number.</summary>
        Number = 7,

        /// <summary>Any string.</summary>
        String = 8,

        /// <summary>One token of a fixed list.</summary>
        Token = 9,

        /// <summary>A space-separated list of tokens of a fixed list.</summary>
        TokenList = 10
    }

    /// <summary>
    /// The WAI-ARIA 1.2 and ARIA in HTML data the static ARIA rules read: every state and property with its value shape,
    /// the attributes a role requires, the roles an element may take and the HTML autofill field names. The data is a
    /// copy of the specifications, committed here so the rules are offline and the tables are reviewable.
    /// </summary>
    internal static class AriaTables
    {
        /// <summary>Every <c>aria-*</c> state and property of WAI-ARIA 1.2 section 6.6, deprecated ones included.</summary>
        internal static readonly IReadOnlyList<string> AllAttributes = new string[]
        {
            "aria-activedescendant", "aria-atomic", "aria-autocomplete", "aria-braillelabel",
            "aria-brailleroledescription", "aria-busy", "aria-checked", "aria-colcount", "aria-colindex",
            "aria-colindextext", "aria-colspan", "aria-controls", "aria-current", "aria-describedby",
            "aria-description", "aria-details", "aria-disabled", "aria-dropeffect", "aria-errormessage",
            "aria-expanded", "aria-flowto", "aria-grabbed", "aria-haspopup", "aria-hidden", "aria-invalid",
            "aria-keyshortcuts", "aria-label", "aria-labelledby", "aria-level", "aria-live", "aria-modal",
            "aria-multiline", "aria-multiselectable", "aria-orientation", "aria-owns", "aria-placeholder",
            "aria-posinset", "aria-pressed", "aria-readonly", "aria-relevant", "aria-required",
            "aria-roledescription", "aria-rowcount", "aria-rowindex", "aria-rowindextext", "aria-rowspan",
            "aria-selected", "aria-setsize", "aria-sort", "aria-valuemax", "aria-valuemin", "aria-valuenow",
            "aria-valuetext"
        };

        /// <summary>The value shape of every state and property.</summary>
        private static readonly Dictionary<string, AriaValueKind> Kinds = CreateKinds();

        /// <summary>The allowed tokens of a token-typed state or property.</summary>
        private static readonly Dictionary<string, string[]> Tokens = CreateTokens();

        /// <summary>The attributes a role requires, as WAI-ARIA 1.2 lists them; a role absent here requires none.</summary>
        private static readonly Dictionary<string, string[]> Required = CreateRequired();

        /// <summary>The HTML autofill field names of the HTML Living Standard, so a token sequence can be checked offline.</summary>
        internal static readonly IReadOnlyList<string> AutofillFieldNames = new string[]
        {
            "name", "honorific-prefix", "given-name", "additional-name", "family-name", "honorific-suffix",
            "nickname", "username", "new-password", "current-password", "one-time-code", "organization-title",
            "organization", "street-address", "address-line1", "address-line2", "address-line3", "address-level4",
            "address-level3", "address-level2", "address-level1", "country", "country-name", "postal-code",
            "cc-name", "cc-given-name", "cc-additional-name", "cc-family-name", "cc-number", "cc-exp",
            "cc-exp-month", "cc-exp-year", "cc-csc", "cc-type", "transaction-currency", "transaction-amount",
            "language", "bday", "bday-day", "bday-month", "bday-year", "sex", "url", "photo", "tel",
            "tel-country-code", "tel-national", "tel-area-code", "tel-local", "tel-local-prefix",
            "tel-local-suffix", "tel-extension", "email", "impp", "webauthn"
        };

        /// <summary>The field names a home, work, mobile, fax or pager token may precede: the phone and email family.</summary>
        internal static readonly IReadOnlyList<string> ContactFieldNames = new string[]
        {
            "tel", "tel-country-code", "tel-national", "tel-area-code", "tel-local", "tel-local-prefix",
            "tel-local-suffix", "tel-extension", "email", "impp"
        };

        /// <summary>The role an element may take, from ARIA in HTML, or null when the element accepts any role.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The allowed role names, empty for a role no element may take, or null for any role.</returns>
        internal static IReadOnlyList<string>? AllowedRoles(HtmlElement element)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            string tag = element.TagName;
            if (string.Equals(tag, "a", StringComparison.Ordinal))
            {
                if (!element.HasAttribute("href"))
                {
                    return null;
                }

                return new string[]
                {
                    "link", "button", "checkbox", "menuitem", "menuitemcheckbox", "menuitemradio", "option", "radio",
                    "switch", "tab", "treeitem", "none", "presentation"
                };
            }
            if (string.Equals(tag, "button", StringComparison.Ordinal))
            {
                return new string[]
                {
                    "button", "checkbox", "combobox", "link", "menuitem", "menuitemcheckbox", "menuitemradio",
                    "option", "radio", "slider", "switch", "tab"
                };
            }
            if (string.Equals(tag, "img", StringComparison.Ordinal))
            {
                string? alt = element.GetAttribute("alt");
                if (alt == null || alt.Trim().Length == 0)
                {
                    return new string[] { "img", "none", "presentation" };
                }

                return new string[] { "img" };
            }
            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                return InputRoles(element);
            }
            if (string.Equals(tag, "ul", StringComparison.Ordinal) || string.Equals(tag, "ol", StringComparison.Ordinal))
            {
                return new string[]
                {
                    "list", "group", "listbox", "menu", "menubar", "none", "presentation", "radiogroup", "tablist",
                    "toolbar", "tree"
                };
            }
            if (string.Equals(tag, "li", StringComparison.Ordinal))
            {
                return new string[]
                {
                    "listitem", "menuitem", "menuitemcheckbox", "menuitemradio", "option", "radio", "tab", "treeitem",
                    "none", "presentation"
                };
            }
            if (string.Equals(tag, "nav", StringComparison.Ordinal))
            {
                return new string[] { "navigation", "none", "presentation" };
            }
            if (string.Equals(tag, "main", StringComparison.Ordinal))
            {
                return new string[] { "main" };
            }
            if (string.Equals(tag, "header", StringComparison.Ordinal))
            {
                return new string[] { "banner", "group", "none", "presentation" };
            }
            if (string.Equals(tag, "footer", StringComparison.Ordinal))
            {
                return new string[] { "contentinfo", "group", "none", "presentation" };
            }
            if (string.Equals(tag, "section", StringComparison.Ordinal))
            {
                return new string[] { "region", "none", "presentation" };
            }
            if (string.Equals(tag, "article", StringComparison.Ordinal))
            {
                return new string[] { "article", "feed", "main", "none", "presentation", "region" };
            }
            if (string.Equals(tag, "aside", StringComparison.Ordinal))
            {
                return new string[] { "complementary", "feed", "note", "none", "presentation", "region", "search" };
            }
            if (string.Equals(tag, "table", StringComparison.Ordinal))
            {
                return new string[] { "table", "grid", "treegrid", "none", "presentation" };
            }
            if (string.Equals(tag, "form", StringComparison.Ordinal))
            {
                return new string[] { "form", "none", "presentation", "search" };
            }
            if (element.TagName.Length == 2 && tag[0] == 'h' && tag[1] >= '1' && tag[1] <= '6')
            {
                return new string[] { "heading", "tab", "none", "presentation" };
            }

            return null;
        }

        /// <summary>The value shape of a state or property, or <see cref="AriaValueKind.None"/> when the name is unknown.</summary>
        /// <param name="name">The attribute name.</param>
        /// <returns>The shape.</returns>
        internal static AriaValueKind KindOf(string name)
        {
            AriaValueKind kind;
            if (Kinds.TryGetValue(name, out kind))
            {
                return kind;
            }

            return AriaValueKind.None;
        }

        /// <summary>The tokens a token-typed state or property allows.</summary>
        /// <param name="name">The attribute name.</param>
        /// <returns>The tokens, empty when none are fixed.</returns>
        internal static IReadOnlyList<string> TokensOf(string name)
        {
            string[]? tokens;
            if (Tokens.TryGetValue(name, out tokens) && tokens != null)
            {
                return tokens;
            }

            return Array.Empty<string>();
        }

        /// <summary>The attributes a role requires.</summary>
        /// <param name="role">The role name.</param>
        /// <returns>The required attribute names, empty when the role requires none.</returns>
        internal static IReadOnlyList<string> RequiredOf(string role)
        {
            string[]? required;
            if (Required.TryGetValue(role, out required) && required != null)
            {
                return required;
            }

            return Array.Empty<string>();
        }

        /// <summary>Tells whether a name is a WAI-ARIA 1.2 state or property.</summary>
        /// <param name="name">The attribute name.</param>
        /// <returns>True when the table lists it.</returns>
        internal static bool IsKnownAttribute(string name)
        {
            return Kinds.ContainsKey(name);
        }

        /// <summary>Tells whether a name is a job a native HTML input can still take a role for.</summary>
        /// <param name="element">The input.</param>
        /// <returns>The allowed roles for its type.</returns>
        private static IReadOnlyList<string>? InputRoles(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            string kind = type == null ? "text" : type.Trim().ToLowerInvariant();
            if (string.Equals(kind, "checkbox", StringComparison.Ordinal))
            {
                return new string[] { "checkbox", "menuitemcheckbox", "option", "switch" };
            }
            if (string.Equals(kind, "radio", StringComparison.Ordinal))
            {
                return new string[] { "menuitemradio", "radio" };
            }
            if (string.Equals(kind, "range", StringComparison.Ordinal))
            {
                return new string[] { "slider" };
            }
            if (string.Equals(kind, "number", StringComparison.Ordinal))
            {
                return new string[] { "spinbutton" };
            }
            if (string.Equals(kind, "search", StringComparison.Ordinal))
            {
                return new string[] { "searchbox" };
            }
            if (string.Equals(kind, "email", StringComparison.Ordinal)
                || string.Equals(kind, "tel", StringComparison.Ordinal)
                || string.Equals(kind, "url", StringComparison.Ordinal)
                || string.Equals(kind, "text", StringComparison.Ordinal))
            {
                return new string[] { "combobox", "searchbox", "spinbutton", "textbox" };
            }
            if (string.Equals(kind, "button", StringComparison.Ordinal)
                || string.Equals(kind, "submit", StringComparison.Ordinal)
                || string.Equals(kind, "reset", StringComparison.Ordinal)
                || string.Equals(kind, "image", StringComparison.Ordinal))
            {
                return new string[] { "button" };
            }
            if (string.Equals(kind, "hidden", StringComparison.Ordinal))
            {
                return new string[] { "none", "presentation" };
            }

            return null;
        }

        /// <summary>Builds the value-shape table.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, AriaValueKind> CreateKinds()
        {
            Dictionary<string, AriaValueKind> kinds = new Dictionary<string, AriaValueKind>(StringComparer.Ordinal);
            Add(kinds, AriaValueKind.Boolean,
                "aria-atomic", "aria-busy", "aria-disabled", "aria-modal", "aria-multiline", "aria-multiselectable",
                "aria-readonly", "aria-required");
            Add(kinds, AriaValueKind.Tristate, "aria-checked", "aria-pressed");
            Add(kinds, AriaValueKind.BooleanUndefined, "aria-expanded", "aria-grabbed", "aria-hidden", "aria-selected");
            Add(kinds, AriaValueKind.IdReference, "aria-activedescendant", "aria-details", "aria-errormessage");
            Add(kinds, AriaValueKind.IdReferenceList,
                "aria-controls", "aria-describedby", "aria-flowto", "aria-labelledby", "aria-owns");
            Add(kinds, AriaValueKind.Integer,
                "aria-colcount", "aria-colindex", "aria-colspan", "aria-level", "aria-posinset", "aria-rowcount",
                "aria-rowindex", "aria-rowspan", "aria-setsize");
            Add(kinds, AriaValueKind.Number, "aria-valuemax", "aria-valuemin", "aria-valuenow");
            Add(kinds, AriaValueKind.String,
                "aria-braillelabel", "aria-brailleroledescription", "aria-colindextext", "aria-description",
                "aria-keyshortcuts", "aria-label", "aria-placeholder", "aria-roledescription", "aria-rowindextext",
                "aria-valuetext");
            Add(kinds, AriaValueKind.Token,
                "aria-autocomplete", "aria-current", "aria-dropeffect", "aria-haspopup", "aria-invalid", "aria-live",
                "aria-orientation", "aria-sort");
            Add(kinds, AriaValueKind.TokenList, "aria-relevant");
            return kinds;
        }

        /// <summary>Builds the token table.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, string[]> CreateTokens()
        {
            Dictionary<string, string[]> tokens = new Dictionary<string, string[]>(StringComparer.Ordinal);
            tokens.Add("aria-autocomplete", new string[] { "none", "inline", "list", "both" });
            tokens.Add("aria-current", new string[] { "page", "step", "location", "date", "time", "true", "false" });
            tokens.Add("aria-dropeffect", new string[] { "none", "copy", "execute", "link", "move", "popup" });
            tokens.Add("aria-haspopup", new string[] { "false", "true", "menu", "listbox", "tree", "grid", "dialog" });
            tokens.Add("aria-invalid", new string[] { "false", "true", "grammar", "spelling" });
            tokens.Add("aria-live", new string[] { "off", "assertive", "polite" });
            tokens.Add("aria-orientation", new string[] { "horizontal", "vertical", "undefined" });
            tokens.Add("aria-sort", new string[] { "none", "ascending", "descending", "other" });
            tokens.Add("aria-relevant", new string[] { "additions", "removals", "text", "all" });
            return tokens;
        }

        /// <summary>Builds the required-attribute table from WAI-ARIA 1.2.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, string[]> CreateRequired()
        {
            Dictionary<string, string[]> required = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                { "checkbox", new string[] { "aria-checked" } },
                { "combobox", new string[] { "aria-expanded" } },
                { "heading", new string[] { "aria-level" } },
                { "menuitemcheckbox", new string[] { "aria-checked" } },
                { "menuitemradio", new string[] { "aria-checked" } },
                { "meter", new string[] { "aria-valuenow" } },
                { "radio", new string[] { "aria-checked" } },
                { "scrollbar", new string[] { "aria-controls", "aria-valuenow" } },
                { "slider", new string[] { "aria-valuenow" } },
                { "switch", new string[] { "aria-checked" } }
            };
            return required;
        }

        /// <summary>Adds one value shape to many names.</summary>
        /// <param name="kinds">The table.</param>
        /// <param name="kind">The shape.</param>
        /// <param name="names">The names.</param>
        private static void Add(Dictionary<string, AriaValueKind> kinds, AriaValueKind kind, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                kinds.Add(names[i], kind);
            }
        }
    }
}
