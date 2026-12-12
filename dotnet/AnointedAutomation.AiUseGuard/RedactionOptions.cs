// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// The two things one redactor needs: the detectors to run and how a detected value is replaced. There is no hash
    /// key and no clock here: the redactor never sees either, because <see cref="Audit.RedactionAuditor"/> owns the
    /// audit entries. Every value is required and checked when the options are built, so a guard never runs with a
    /// guessed default.
    /// </summary>
    public sealed class RedactionOptions
    {
        private readonly List<IPiiDetector> _detectors;

        /// <summary>Creates an option set.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; may be empty.</param>
        /// <param name="maskStyle">How a detected value is replaced. <see cref="RedactionMaskStyle.None"/> is rejected.</param>
        /// <exception cref="ArgumentException">
        /// The detectors are null, the mask style is <see cref="RedactionMaskStyle.None"/>, or a detector entry is null.
        /// </exception>
        public RedactionOptions(IReadOnlyList<IPiiDetector> detectors, RedactionMaskStyle maskStyle)
        {
            if (detectors == null)
            {
                throw new ArgumentException("An option set needs its detectors; use an empty one for none.", nameof(detectors));
            }
            if (maskStyle == RedactionMaskStyle.None)
            {
                throw new ArgumentException("An option set needs a mask style of CategoryLabel or Placeholder.", nameof(maskStyle));
            }

            List<IPiiDetector> detectorCopy = new List<IPiiDetector>(detectors.Count);
            for (int i = 0; i < detectors.Count; i++)
            {
                if (detectors[i] == null)
                {
                    throw new ArgumentException("A detector entry is null.", nameof(detectors));
                }

                detectorCopy.Add(detectors[i]);
            }

            _detectors = detectorCopy;
            this.maskStyle = maskStyle;
        }

        /// <summary>The detectors to run, in order.</summary>
        public IReadOnlyList<IPiiDetector> Detectors { get { return _detectors.AsReadOnly(); } }

        /// <summary>How a detected value is replaced.</summary>
        public RedactionMaskStyle maskStyle { get; }
    }
}
