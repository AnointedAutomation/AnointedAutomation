// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

public sealed class IntVariable
{
    public string Name { get; }
    public long Lower { get; }
    public long Upper { get; }
    internal int Index { get; }

    public IntVariable(string name, long lower, long upper, int index)
    {
        Name = name;
        Lower = lower;
        Upper = upper;
        Index = index;
    }
}