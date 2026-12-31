// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Intrinsics
{
    /// <summary>
    /// Marks a method whose body is a hardware intrinsic that is never validated or lowered.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
    public sealed class IntrinsicAttribute : Attribute
    {
    }
}
