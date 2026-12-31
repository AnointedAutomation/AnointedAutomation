// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;

namespace AnointedAutomation.Freestanding.CodeGen
{
    /// <summary>
    /// Lowered machine code for one method.
    /// </summary>
    public sealed class CompiledFunction
    {
        public CompiledFunction(string name, byte[] code, ImmutableArray<CallFixup> callFixups, ImmutableArray<DataFixup> dataFixups)
        {
            if (name == null)
            {
                throw new ArgumentNullException("name");
            }
            if (code == null)
            {
                throw new ArgumentNullException("code");
            }
            this.Name = name;
            this.Code = code;
            this.CallFixups = callFixups.IsDefault ? ImmutableArray<CallFixup>.Empty : callFixups;
            this.DataFixups = dataFixups.IsDefault ? ImmutableArray<DataFixup>.Empty : dataFixups;
        }

        public string Name { get; }

        public byte[] Code { get; }

        public ImmutableArray<CallFixup> CallFixups { get; }

        public ImmutableArray<DataFixup> DataFixups { get; }
    }
}
