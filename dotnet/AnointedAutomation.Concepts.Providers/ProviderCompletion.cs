// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;

namespace AnointedAutomation.Concepts.Providers
{
    internal static class ProviderCompletion
    {
        internal const string SystemInstruction =
            "You answer for the AnointedAutomation.Concepts reasoning engine. Reply with exactly one JSON object that matches "
            + "the JSON schema in the user's message, answering every field in this single reply. No prose, no code fences.";

        internal static T Schema<T>(string replySchema, ConcurrentDictionary<string, T> schemas, Func<string, T> create)
        {
            if (string.IsNullOrWhiteSpace(replySchema))
            {
                throw new ArgumentException("The reply schema is empty.", nameof(replySchema));
            }

            return schemas.GetOrAdd(replySchema, create);
        }
    }
}
