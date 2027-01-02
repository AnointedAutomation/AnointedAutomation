// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Logging;

namespace AnointedAutomation.StateMachines
{

    internal sealed class Transition<TState, TTrigger>
        where TState : notnull
        where TTrigger : notnull
    {
        public Transition(string id, TState target, Func<TState, TTrigger, bool>? guard)
        {
            Id = id;
            Target = target;
            Guard = guard;
        }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public Func<TState, TTrigger, bool>? Guard { get; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public TState Target { get; }
    }
}
