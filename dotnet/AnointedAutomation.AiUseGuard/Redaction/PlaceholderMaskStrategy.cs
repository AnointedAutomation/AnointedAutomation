// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// The placeholder mask: <c>[EMAIL_1]</c>, numbered per category from 1 in order of first appearance. One value
    /// always gets one placeholder, so a repeated value reuses it and the engine's map restores the text byte for byte.
    /// The numbering and the map belong to one call, so the engine makes a new strategy for each call.
    /// </summary>
    internal sealed class PlaceholderMaskStrategy : IMaskingStrategy
    {
        private readonly Dictionary<string, int> _lastNumberByCategory;
        private readonly Dictionary<string, string> _placeholders;
        private readonly Dictionary<string, string> _tokensByKey;

        /// <summary>Creates the strategy for one call.</summary>
        /// <param name="placeholders">The token-to-value map the call fills. Not null; the engine owns it.</param>
        /// <exception cref="ArgumentNullException"><paramref name="placeholders"/> is null.</exception>
        internal PlaceholderMaskStrategy(Dictionary<string, string> placeholders)
        {
            if (placeholders == null)
            {
                throw new ArgumentNullException(nameof(placeholders));
            }

            _placeholders = placeholders;
            _tokensByKey = new Dictionary<string, string>(StringComparer.Ordinal);
            _lastNumberByCategory = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        /// <summary>Writes the placeholder of the match, reusing the one its value already has in its category.</summary>
        /// <param name="detection">The detection to replace. Not null.</param>
        /// <returns>The placeholder, for example <c>[EMAIL_1]</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="detection"/> is null.</exception>
        public string Mask(Detection detection)
        {
            if (detection == null)
            {
                throw new ArgumentNullException(nameof(detection));
            }

            string name = MaskingNames.Upper(detection.category);
            string key = name + ":" + detection.Value;
            string? existing;
            if (_tokensByKey.TryGetValue(key, out existing))
            {
                return existing;
            }

            int number;
            if (!_lastNumberByCategory.TryGetValue(name, out number))
            {
                number = 0;
            }
            number++;
            _lastNumberByCategory[name] = number;

            string token = "[" + name + "_" + number.ToString(CultureInfo.InvariantCulture) + "]";
            _tokensByKey.Add(key, token);
            _placeholders.Add(token, detection.Value);
            return token;
        }
    }
}
