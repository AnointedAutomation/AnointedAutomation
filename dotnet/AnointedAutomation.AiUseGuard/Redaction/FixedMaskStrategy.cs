// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// The fixed mask: one full block character (U+2588) per character of the value, so the shape of the prompt and the
    /// length of the value stay, and the value itself does not. It is stateless, so one instance serves every call.
    /// </summary>
    internal sealed class FixedMaskStrategy : IMaskingStrategy
    {
        /// <summary>The character a fixed mask writes: a full block.</summary>
        private const char MaskCharacter = '\u2588';

        /// <summary>The one instance, because the strategy holds no state.</summary>
        internal static readonly FixedMaskStrategy Instance = new FixedMaskStrategy();

        /// <summary>Creates the strategy; the engine uses <see cref="Instance"/>.</summary>
        private FixedMaskStrategy()
        {
        }

        /// <summary>Writes one block character per character of the match.</summary>
        /// <param name="detection">The detection to replace. Not null.</param>
        /// <returns>The run of block characters.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="detection"/> is null.</exception>
        public string Mask(Detection detection)
        {
            if (detection == null)
            {
                throw new ArgumentNullException(nameof(detection));
            }

            return new string(MaskCharacter, detection.length);
        }
    }
}
