// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Llms
{

    /// <summary>Formatting helpers shared by the llms builders.</summary>
    internal static class LlmsText
    {
        internal static string Block(string value)
        {
            string[] lines = value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append('\n');
                }
                builder.Append(lines[i].TrimEnd());
            }
            return builder.ToString().Trim();
        }

        internal static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");
        }

        internal static string Indent(string value)
        {
            string[] lines = Block(value).Split('\n');
            StringBuilder builder = new StringBuilder(value.Length + (lines.Length * 4));
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append('\n');
                }
                builder.Append(lines[i].Length == 0 ? string.Empty : "    " + lines[i]);
            }
            return builder.ToString();
        }

        internal static string Json(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }
                        break;
                }
            }
            return builder.ToString();
        }

        internal static string Line(LlmsLink link)
        {
            StringBuilder builder = new StringBuilder(64);
            builder.Append("- [").Append(Escape(InlineText.Collapse(link.Name))).Append("](").Append(Url(link.Url)).Append(')');
            if (link.Description != null)
            {
                builder.Append(": ").Append(InlineText.Collapse(link.Description));
            }
            builder.Append('\n');
            return builder.ToString();
        }

        internal static string Url(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsWhiteSpace(c) || c == '(' || c == ')')
                {
                    return "<" + value + ">";
                }
            }
            return value;
        }
    }
}
