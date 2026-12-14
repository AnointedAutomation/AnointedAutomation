// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One detector of personal or sensitive values. The redactor runs every detector on the prompt, resolves the
    /// overlaps and masks what remains, so a team adds a detector (a staff directory, a member list, a house style) and
    /// the guard picks it up with no other change.
    /// </summary>
    public interface IDetector
    {
        /// <summary>The stable id of the detector, for example <c>email</c>. It names the detector in the audit log.</summary>
        string Id { get; }

        /// <summary>The category of every value this detector reports.</summary>
        RedactionCategory category { get; }

        /// <summary>
        /// What the guard does with a detection. Every built-in detector masks, which is
        /// <see cref="SensitiveContentAction.Mask"/>; a sensitive category pack can ask for
        /// <see cref="SensitiveContentAction.Block"/> instead.
        /// </summary>
        SensitiveContentAction action { get; }

        /// <summary>Finds every value of this detector's category in the prompt.</summary>
        /// <param name="text">The prompt. Not null; a blank prompt gives no detection.</param>
        /// <returns>The detections, in a deterministic order.</returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="text"/> is null.</exception>
        IReadOnlyList<Detection> Detect(string text);
    }
}
