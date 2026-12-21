// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// The label mask: <c>[REDACTED:email]</c>, so the model sees what kind of value stood there without seeing the
    /// value or being invited to repeat it. It is stateless, so one instance serves every call.
    /// </summary>
    internal sealed class LabelMaskStrategy : IMaskingStrategy
    {
        /// <summary>The one instance, because the strategy holds no state.</summary>
        internal static readonly LabelMaskStrategy Instance = new LabelMaskStrategy();

        /// <summary>Creates the strategy; the engine uses <see cref="Instance"/>.</summary>
        private LabelMaskStrategy()
        {
        }

        /// <summary>Writes the redacted label of the match's category.</summary>
        /// <param name="detection">The detection to replace. Not null.</param>
        /// <returns>The label, for example <c>[REDACTED:email]</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="detection"/> is null.</exception>
        public string Mask(Detection detection)
        {
            if (detection == null)
            {
                throw new ArgumentNullException(nameof(detection));
            }

            return "[REDACTED:" + MaskingNames.Lower(detection.category) + "]";
        }
    }
}
