// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// Everything one redactor needs: the detectors to run, the mask style, the salt of the audit hashes, the clock that
    /// dates the audit entries and the sinks that receive them. Every value is required and checked when the options are
    /// built, so a guard never runs with a guessed default.
    /// </summary>
    public sealed class RedactionOptions
    {
        private readonly List<IPiiDetector> _detectors;
        private readonly List<IRedactionAuditSink> _auditSinks;

        /// <summary>Creates an option set.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; may be empty.</param>
        /// <param name="maskStyle">How a detected value is replaced. <see cref="RedactionMaskStyle.None"/> is rejected.</param>
        /// <param name="hashSalt">
        /// The secret salt of every audit hash. Not null or blank, and keep it out of the repository: the same value and
        /// the same salt always give the same hash, so a caller can match a value it already knows, and a different salt
        /// gives a different hash.
        /// </param>
        /// <param name="clock">The clock the audit entries are dated from. Injected, so a test is deterministic.</param>
        /// <param name="auditSinks">The sinks that receive the audit entries. Not null; may be empty.</param>
        /// <exception cref="ArgumentException">
        /// The detectors, the salt or the sinks are null or blank, the mask style is <see cref="RedactionMaskStyle.None"/>,
        /// or a detector or a sink entry is null.
        /// </exception>
        public RedactionOptions(
            IReadOnlyList<IPiiDetector> detectors,
            RedactionMaskStyle maskStyle,
            string hashSalt,
            TimeProvider clock,
            IReadOnlyList<IRedactionAuditSink> auditSinks)
        {
            if (detectors == null)
            {
                throw new ArgumentException("An option set needs its detectors; use an empty one for none.", nameof(detectors));
            }
            if (maskStyle == RedactionMaskStyle.None)
            {
                throw new ArgumentException("An option set needs a mask style of CategoryLabel or Placeholder.", nameof(maskStyle));
            }
            if (string.IsNullOrWhiteSpace(hashSalt))
            {
                throw new ArgumentException("An option set needs a hash salt.", nameof(hashSalt));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            if (auditSinks == null)
            {
                throw new ArgumentException("An option set needs its audit sinks; use an empty one for none.", nameof(auditSinks));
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

            List<IRedactionAuditSink> sinkCopy = new List<IRedactionAuditSink>(auditSinks.Count);
            for (int i = 0; i < auditSinks.Count; i++)
            {
                if (auditSinks[i] == null)
                {
                    throw new ArgumentException("An audit sink entry is null.", nameof(auditSinks));
                }

                sinkCopy.Add(auditSinks[i]);
            }

            _detectors = detectorCopy;
            _auditSinks = sinkCopy;
            this.maskStyle = maskStyle;
            HashSalt = hashSalt;
            Clock = clock;
        }

        /// <summary>The detectors to run, in order.</summary>
        public IReadOnlyList<IPiiDetector> Detectors { get { return _detectors.AsReadOnly(); } }

        /// <summary>How a detected value is replaced.</summary>
        public RedactionMaskStyle maskStyle { get; }

        /// <summary>The secret salt of every audit hash.</summary>
        public string HashSalt { get; }

        /// <summary>The clock the audit entries are dated from.</summary>
        public TimeProvider Clock { get; }

        /// <summary>The sinks that receive the audit entries.</summary>
        public IReadOnlyList<IRedactionAuditSink> AuditSinks { get { return _auditSinks.AsReadOnly(); } }
    }
}
