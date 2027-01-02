// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Concepts.Reasoning.Language
{
    /// <summary>
    /// The safe log context for a rejected reply: what kind of reply, the id label and value, and the model.
    /// </summary>
    internal sealed class RejectionContext
    {
        public RejectionContext(string kind, string ownerLabel, string owner, string model)
        {
            Kind = kind;
            OwnerLabel = ownerLabel;
            Owner = owner;
            Model = model;
        }

        public string Kind { get; }

        public string Model { get; }

        public string Owner { get; }

        public string OwnerLabel { get; }
    }
}
