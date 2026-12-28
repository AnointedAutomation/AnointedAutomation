// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// Marks a parameter that takes ownership from the caller, so the caller gives up every other reference.
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
    public sealed class TransfersOwnershipAttribute : Attribute
    {
    }
}
