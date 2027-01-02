// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{
    public enum Status
    {
        Unknown = 0,

        [EnumMember(Value = "in-progress")]
        InProgress = 1,

        [EnumMember(Value = "done/ok")]
        Done = 2,

        Pending = 3,
    }
}
