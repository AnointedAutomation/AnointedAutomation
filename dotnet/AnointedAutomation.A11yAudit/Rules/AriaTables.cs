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
        private const string ButtonRole = "button";

        /// <summary>The <c>checkbox</c> role name.</summary>
        private const string CheckboxRole = "checkbox";

        /// <summary>The <c>menuitemcheckbox</c> role name.</summary>
        private const string MenuItemCheckboxRole = "menuitemcheckbox";

        /// <summary>The <c>menuitemradio</c> role name.</summary>
        private const string MenuItemRadioRole = "menuitemradio";

        /// <summary>The <c>option</c> role name.</summary>
        private const string OptionRole = "option";

        /// <summary>The <c>presentation</c> role name.</summary>
        private const string PresentationRole = "presentation";

        /// <summary>The <c>radio</c> role name.</summary>
        private const string RadioRole = "radio";

        /// <summary>The <c>switch</c> role name.</summary>
        private const string SwitchRole = "switch";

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

        /// <summary>The allowed roles of button, submit, reset and image inputs.</summary>
        private static readonly string[] ButtonInputRoles = new string[] { ButtonRole };

        /// <summary>The field names a home, work, mobile, fax or pager token may precede: the phone and email family.</summary>
        internal static readonly IReadOnlyList<string> ContactFieldNames = new string[]
        {
            "tel", "tel-country-code", "tel-national", "tel-area-code", "tel-local", "tel-local-prefix",
            "tel-local-suffix", "tel-extension", "email", "impp"
        };

        /// <summary>The allowed roles of a heading element.</summary>
        private static readonly string[] HeadingRoles = new string[] { "heading", "tab", "none", PresentationRole };

        /// <summary>The allowed roles of an image with no alternative text.</summary>
        private static readonly string[] ImageFallbackRoles = new string[] { "img", "none", PresentationRole };

        /// <summary>The allowed roles of an image with alternative text.</summary>
        private static readonly string[] ImageRoles = new string[] { "img" };

        /// <summary>The allowed roles of an input, by its lower-case type.</summary>
        private static readonly Dictionary<string, string[]> InputRoleTable = CreateInputRoles();

        /// <summary>The value shape of every state and property.</summary>
        private static readonly Dictionary<string, AriaValueKind> Kinds = CreateKinds();

        /// <summary>The allowed roles of a link with an href.</summary>
        private static readonly string[] LinkRoles = new string[]
        {
            "link", ButtonRole, CheckboxRole, "menuitem", MenuItemCheckboxRole, MenuItemRadioRole, OptionRole, RadioRole,
            SwitchRole, "tab", "treeitem", "none", PresentationRole
        };

        /// <summary>The attributes a role requires, as WAI-ARIA 1.2 lists them; a role absent here requires none.</summary>
        private static readonly Dictionary<string, string[]> Required = CreateRequired();

        /// <summary>The allowed roles of the elements whose ARIA in HTML table needs no per-element condition.</summary>
        private static readonly Dictionary<string, string[]> TagRoles = CreateTagRoles();

        /// <summary>The allowed roles of text, search, email, tel and url inputs.</summary>
        private static readonly string[] TextInputRoles = new string[] { "combobox", "searchbox", "spinbutton", "textbox" };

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
                return element.HasAttribute("href") ? LinkRoles : null;
            }
            if (string.Equals(tag, "img", StringComparison.Ordinal))
            {
                return ImageElementRoles(element);
            }
            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                return InputRoles(element);
            }
            if (IsHeadingTag(tag))
            {
                return HeadingRoles;
            }

            string[]? roles;
            if (TagRoles.TryGetValue(tag, out roles))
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

        /// <summary>Builds the allowed-role table of input types.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, string[]> CreateInputRoles()
        {
            Dictionary<string, string[]> roles = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                { "checkbox", new string[] { CheckboxRole, MenuItemCheckboxRole, OptionRole, SwitchRole } },
                { "radio", new string[] { MenuItemRadioRole, RadioRole } },
                { "range", new string[] { "slider" } },
                { "number", new string[] { "spinbutton" } },
                { "search", new string[] { "searchbox" } },
                { "email", TextInputRoles },
                { "tel", TextInputRoles },
                { "url", TextInputRoles },
                { "text", TextInputRoles },
                { "button", ButtonInputRoles },
                { "submit", ButtonInputRoles },
                { "reset", ButtonInputRoles },
                { "image", ButtonInputRoles },
                { "hidden", new string[] { "none", PresentationRole } }
            };
            return roles;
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
                { "checkbox", new string[] { AriaChecked } },
                { "combobox", new string[] { "aria-expanded" } },
                { "heading", new string[] { "aria-level" } },
                { "menuitemcheckbox", new string[] { AriaChecked } },
                { "menuitemradio", new string[] { AriaChecked } },
                { "meter", new string[] { AriaValueNow } },
                { "radio", new string[] { AriaChecked } },
                { "scrollbar", new string[] { "aria-controls", AriaValueNow } },
                { "slider", new string[] { AriaValueNow } },
                { "switch", new string[] { AriaChecked } }
            };
            return required;
        }

        /// <summary>Builds the allowed-role table of tags without a per-element condition.</summary>
        /// <returns>The table.</returns>
        private static Dictionary<string, string[]> CreateTagRoles()
        {
            string[] listRoles = new string[]
            {
                "list", "group", "listbox", "menu", "menubar", "none", PresentationRole, "radiogroup", "tablist",
                "toolbar", "tree"
            };
            Dictionary<string, string[]> roles = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                {
                    "button",
                    new string[]
                    {
                        ButtonRole, CheckboxRole, "combobox", "link", "menuitem", MenuItemCheckboxRole,
                        MenuItemRadioRole, OptionRole, RadioRole, "slider", SwitchRole, "tab"
                    }
                },
                { "ul", listRoles },
                { "ol", listRoles },
                {
                    "li",
                    new string[]
                    {
                        "listitem", "menuitem", MenuItemCheckboxRole, MenuItemRadioRole, OptionRole, RadioRole, "tab",
                        "treeitem", "none", PresentationRole
                    }
                },
                { "nav", new string[] { "navigation", "none", PresentationRole } },
                { "main", new string[] { "main" } },
                { "header", new string[] { "banner", "group", "none", PresentationRole } },
                { "footer", new string[] { "contentinfo", "group", "none", PresentationRole } },
                { "section", new string[] { "region", "none", PresentationRole } },
                { "article", new string[] { "article", "feed", "main", "none", PresentationRole, "region" } },
                {
                    "aside",
                    new string[] { "complementary", "feed", "note", "none", PresentationRole, "region", "search" }
                },
                { "table", new string[] { "table", "grid", "treegrid", "none", PresentationRole } },
                { "form", new string[] { "form", "none", PresentationRole, "search" } }
            };
            return roles;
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

        /// <summary>The allowed roles of an image element.</summary>
        /// <param name="element">The image element.</param>
        /// <returns>The roles that fit its alternative text.</returns>
        private static IReadOnlyList<string> ImageElementRoles(HtmlElement element)
        {
            string? alt = element.GetAttribute("alt");
            return alt == null || alt.Trim().Length == 0 ? ImageFallbackRoles : ImageRoles;
        }

        /// <summary>Tells whether a name is a job a native HTML input can still take a role for.</summary>
        /// <param name="element">The input.</param>
        /// <returns>The allowed roles for its type.</returns>
        private static IReadOnlyList<string>? InputRoles(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            string kind = type == null ? "text" : type.Trim().ToLowerInvariant();
            string[]? roles;
            if (InputRoleTable.TryGetValue(kind, out roles))
            {
                return roles;
            }

            return null;
        }

        /// <summary>Tells whether a tag name is an HTML heading.</summary>
        /// <param name="tag">The tag name.</param>
        /// <returns>True for h1 through h6.</returns>
        private static bool IsHeadingTag(string tag)
        {
            return tag.Length == 2 && tag[0] == 'h' && tag[1] >= '1' && tag[1] <= '6';
        }
    }
}
