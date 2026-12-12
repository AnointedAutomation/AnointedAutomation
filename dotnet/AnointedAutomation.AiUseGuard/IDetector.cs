// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One detector of personal or sensitive values. A policy runs every detector it holds on the prompt, so a team
    /// adds a detector (a staff directory, a member list, a house style) and the guard picks it up with no other
    /// change. A detector reports typed <see cref="Detection"/> values and never throws for a normal outcome: an
    /// empty list means it found nothing.
    /// </summary>
    public interface IDetector
    {
        /// <summary>The stable id of the detector, for example <c>pii.email</c>. It names the detector in a result and the audit log.</summary>
        string Id { get; }

        /// <summary>The categories this detector can report, for example <c>email</c>. A policy checks its strategy map against this list.</summary>
        IReadOnlyList<string> Categories { get; }

        /// <summary>Finds every value of this detector's categories in the text.</summary>
        /// <param name="text">The text to scan. Not null; a blank text gives no detection.</param>
        /// <returns>The detections, in a deterministic order.</returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="text"/> is null.</exception>
        IReadOnlyList<Detection> Detect(string text);
    }
}
