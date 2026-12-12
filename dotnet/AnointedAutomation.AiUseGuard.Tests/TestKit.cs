// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>
    /// A detector with a caller-chosen id and categories and no rule of its own, so a test can build a policy without
    /// a real detector and can prove the policy checks ids and categories, not detections.
    /// </summary>
    internal sealed class FakeDetector : IDetector
    {
        private readonly List<string> _categories;

        /// <summary>Creates the fake detector.</summary>
        /// <param name="id">The id the policy sees.</param>
        /// <param name="categories">The categories the policy may map a strategy to.</param>
        internal FakeDetector(string id, params string[] categories)
        {
            Id = id;
            _categories = new List<string>(categories);
        }

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public IReadOnlyList<string> Categories { get { return _categories.AsReadOnly(); } }

        /// <inheritdoc />
        public IReadOnlyList<Detection> Detect(string text)
        {
            return Array.Empty<Detection>();
        }
    }
}
