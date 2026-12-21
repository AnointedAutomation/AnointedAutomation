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
        /// <summary>The <c>aria-checked</c> attribute name.</summary>
        private const string AriaChecked = "aria-checked";

        /// <summary>The <c>aria-valuenow</c> attribute name.</summary>
        private const string AriaValueNow = "aria-valuenow";

        /// <summary>The <c>button</c> role name.</summary>
        private const string RoleButton = "button";

        /// <summary>The <c>checkbox</c> role name.</summary>
        private const string RoleCheckbox = "checkbox";

        /// <summary>The <c>menuitemcheckbox</c> role name.</summary>
        private const string RoleMenuItemCheckbox = "menuitemcheckbox";

        /// <summary>The <c>menuitemradio</c> role name.</summary>
        private const string RoleMenuItemRadio = "menuitemradio";

        /// <summary>The <c>option</c> role name.</summary>
        private const string RoleOption = "option";

        /// <summary>The <c>presentation</c> role name.</summary>
        private const string RolePresentation = "presentation";

        /// <summary>The <c>radio</c> role name.</summary>
        private const string RoleRadio = "radio";

        /// <summary>The <c>switch</c> role name.</summary>
        private const string RoleSwitch = "switch";

        /// <summary>Every <c>aria-*</c> state and property of WAI-ARIA 1.2 section 6.6, deprecated ones included.</summary>
        internal static readonly IReadOnlyList<string> AllAttributes = new string[]
        {
            "aria-activedescendant", "aria-atomic", "aria-autocomplete", "aria-braillelabel",
            "aria-brailleroledescription", "aria-busy", AriaChecked, "aria-colcount", "aria-colindex",
            "aria-colindextext", "aria-colspan", "aria-controls", "aria-current", "aria-describedby",
            "aria-description", "aria-details", "aria-disabled", "aria-dropeffect", "aria-errormessage",
            "aria-expanded", "aria-flowto", "aria-grabbed", "aria-haspopup", "aria-hidden", "aria-invalid",
            "aria-keyshortcuts", "aria-label", "aria-labelledby", "aria-level", "aria-live", "aria-modal",
            "aria-multiline", "aria-multiselectable", "aria-orientation", "aria-owns", "aria-placeholder",
            "aria-posinset", "aria-pressed", "aria-readonly", "aria-relevant", "aria-required",
            "aria-roledescription", "aria-rowcount", "aria-rowindex", "aria-rowindextext", "aria-rowspan",
            "aria-selected", "aria-setsize", "aria-sort", "aria-valuemax", "aria-valuemin", AriaValueNow,
            "aria-valuetext"
        };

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

        /// <summary>The roles a heading element from <c>h1</c> to <c>h6</c> may take.</summary>
        private static readonly IReadOnlyList<string> HeadingRoles = new string[] { "heading", "tab", "none", RolePresentation };

        /// <summary>The roles the text-like <c>input</c> types may take.</summary>
        private static readonly IReadOnlyList<string> InputTextRoles = new string[] { "combobox", "searchbox", "spinbutton", "textbox" };

        /// <summary>The roles a native HTML <c>input</c> may take for each type.</summary>
        private static readonly Dictionary<string, IReadOnlyList<string>> InputTypeRoles = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            { "checkbox", new string[] { RoleCheckbox, RoleMenuItemCheckbox, RoleOption, RoleSwitch } },
            { "radio", new string[] { RoleMenuItemRadio, RoleRadio } },
            { "range", new string[] { "slider" } },
            { "number", new string[] { "spinbutton" } },
            { "search", new string[] { "searchbox" } },
            { "email", InputTextRoles },
            { "tel", InputTextRoles },
            { "url", InputTextRoles },
            { "text", InputTextRoles },
            { "button", new string[] { RoleButton } },
            { "submit", new string[] { RoleButton } },
            { "reset", new string[] { RoleButton } },
            { "image", new string[] { RoleButton } },
            { "hidden", new string[] { "none", RolePresentation } }
        };

        /// <summary>The value shape of every state and property.</summary>
        private static readonly Dictionary<string, AriaValueKind> Kinds = CreateKinds();

        /// <summary>The roles <c>ul</c> and <c>ol</c> elements may take.</summary>
        private static readonly IReadOnlyList<string> ListRoles = new string[]
        {
            "list", "group", "listbox", "menu", "menubar", "none", RolePresentation, "radiogroup", "tablist", "toolbar", "tree"
        };

        /// <summary>The attributes a role requires, as WAI-ARIA 1.2 lists them; a role absent here requires none.</summary>
        private static readonly Dictionary<string, string[]> Required = CreateRequired();

        /// <summary>The roles each simple HTML element may take.</summary>
        private static readonly Dictionary<string, IReadOnlyList<string>> SimpleTagRoles = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            { "button", new string[] { RoleButton, RoleCheckbox, "combobox", "link", "menuitem", RoleMenuItemCheckbox, RoleMenuItemRadio, RoleOption, RoleRadio, "slider", RoleSwitch, "tab" } },
            { "ul", ListRoles },
            { "ol", ListRoles },
            { "li", new string[] { "listitem", "menuitem", RoleMenuItemCheckbox, RoleMenuItemRadio, RoleOption, RoleRadio, "tab", "treeitem", "none", RolePresentation } },
            { "nav", new string[] { "navigation", "none", RolePresentation } },
            { "main", new string[] { "main" } },
            { "header", new string[] { "banner", "group", "none", RolePresentation } },
            { "footer", new string[] { "contentinfo", "group", "none", RolePresentation } },
            { "section", new string[] { "region", "none", RolePresentation } },
            { "article", new string[] { "article", "feed", "main", "none", RolePresentation, "region" } },
            { "aside", new string[] { "complementary", "feed", "note", "none", RolePresentation, "region", "search" } },
            { "table", new string[] { "table", "grid", "treegrid", "none", RolePresentation } },
            { "form", new string[] { "form", "none", RolePresentation, "search" } }
        };

        /// <summary>The allowed tokens of a token-typed state or property.</summary>
        private static readonly Dictionary<string, string[]> Tokens = CreateTokens();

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
                return AllowedRolesForAnchor(element);
            }
            if (string.Equals(tag, "img", StringComparison.Ordinal))
            {
                return AllowedRolesForImage(element);
            }
            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                return InputRoles(element);
            }
            if (IsHeadingTag(tag))
            {
                return HeadingRoles;
            }

            if (SimpleTagRoles.TryGetValue(tag, out IReadOnlyList<string>? roles))
            {
                return roles;
            }

            return null;
        }

        /// <summary>Tells whether a name is a WAI-ARIA 1.2 state or property.</summary>
        /// <param name="name">The attribute name.</param>
        /// <returns>True when the table lists it.</returns>
        internal static bool IsKnownAttribute(string name)
        {
            return Kinds.ContainsKey(name);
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

        /// <summary>Returns the roles a link may take.</summary>
        /// <param name="element">The anchor element.</param>
        /// <returns>The allowed roles, or null when the anchor has no <c>href</c>.</returns>
        private static IReadOnlyList<string>? AllowedRolesForAnchor(HtmlElement element)
        {
            if (!element.HasAttribute("href"))
            {
                return null;
            }

            return new string[]
            {
                "link", RoleButton, RoleCheckbox, "menuitem", RoleMenuItemCheckbox, RoleMenuItemRadio, RoleOption, RoleRadio,
                RoleSwitch, "tab", "treeitem", "none", RolePresentation
            };
        }

        /// <summary>Returns the roles an image may take.</summary>
        /// <param name="element">The image element.</param>
        /// <returns>The allowed roles for the image's alt text.</returns>
        private static IReadOnlyList<string>? AllowedRolesForImage(HtmlElement element)
        {
            string? alt = element.GetAttribute("alt");
            if (alt == null || alt.Trim().Length == 0)
            {
                return new string[] { "img", "none", RolePresentation };
            }

            return new string[] { "img" };
        }

        /// <summary>Builds the value-shape table.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, AriaValueKind> CreateKinds()
        {
            Dictionary<string, AriaValueKind> kinds = new Dictionary<string, AriaValueKind>(StringComparer.Ordinal);
            Add(kinds, AriaValueKind.Boolean,
                "aria-atomic", "aria-busy", "aria-disabled", "aria-modal", "aria-multiline", "aria-multiselectable",
                "aria-readonly", "aria-required");
            Add(kinds, AriaValueKind.Tristate, AriaChecked, "aria-pressed");
            Add(kinds, AriaValueKind.BooleanUndefined, "aria-expanded", "aria-grabbed", "aria-hidden", "aria-selected");
            Add(kinds, AriaValueKind.IdReference, "aria-activedescendant", "aria-details", "aria-errormessage");
            Add(kinds, AriaValueKind.IdReferenceList,
                "aria-controls", "aria-describedby", "aria-flowto", "aria-labelledby", "aria-owns");
            Add(kinds, AriaValueKind.Integer,
                "aria-colcount", "aria-colindex", "aria-colspan", "aria-level", "aria-posinset", "aria-rowcount",
                "aria-rowindex", "aria-rowspan", "aria-setsize");
            Add(kinds, AriaValueKind.Number, "aria-valuemax", "aria-valuemin", AriaValueNow);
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

        /// <summary>Builds the required-attribute table from WAI-ARIA 1.2.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, string[]> CreateRequired()
        {
            Dictionary<string, string[]> required = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                { RoleCheckbox, new string[] { AriaChecked } },
                { "combobox", new string[] { "aria-expanded" } },
                { "heading", new string[] { "aria-level" } },
                { RoleMenuItemCheckbox, new string[] { AriaChecked } },
                { RoleMenuItemRadio, new string[] { AriaChecked } },
                { "meter", new string[] { AriaValueNow } },
                { RoleRadio, new string[] { AriaChecked } },
                { "scrollbar", new string[] { "aria-controls", AriaValueNow } },
                { "slider", new string[] { AriaValueNow } },
                { RoleSwitch, new string[] { AriaChecked } }
            };
            return required;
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

        /// <summary>Returns the roles a native HTML input may take for its type.</summary>
        /// <param name="element">The input element.</param>
        /// <returns>The allowed roles for its type.</returns>
        private static IReadOnlyList<string>? InputRoles(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            string kind = type == null ? "text" : type.Trim().ToLowerInvariant();

            if (InputTypeRoles.TryGetValue(kind, out IReadOnlyList<string>? roles))
            {
                return roles;
            }

            return null;
        }

        /// <summary>Tells whether a tag is an HTML heading element from <c>h1</c> to <c>h6</c>.</summary>
        /// <param name="tag">The element tag name.</param>
        /// <returns>True when the tag is a heading.</returns>
        private static bool IsHeadingTag(string tag)
        {
            return tag.Length == 2 && tag[0] == 'h' && tag[1] >= '1' && tag[1] <= '6';
        }
    }
}
