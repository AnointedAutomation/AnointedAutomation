// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A sin concept: a <see cref="MoralConcept"/> that belongs to one overarching root sin
    /// (<see cref="Root"/>) and may also be rooted in others Scripture names
    /// (<see cref="AlsoRootedIn"/>). Every sin comes from the heart (Mark 7:21-22).
    /// </summary>
    public abstract class SinConcept : MoralConcept
    {
        /// <summary>Other roots Scripture names for this sin; empty by default.</summary>
        [JsonIgnore]
        public virtual IReadOnlyList<ScriptureReference> AlsoRootedIn => Array.Empty<ScriptureReference>();

        /// <summary>The overarching root sin this concept belongs to.</summary>
        [JsonIgnore]
        public abstract SinRoot Root { get; }


    }
}
