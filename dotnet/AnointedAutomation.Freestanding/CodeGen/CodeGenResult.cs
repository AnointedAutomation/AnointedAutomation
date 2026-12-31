// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public sealed class CodeGenResult
    {
        public CodeGenResult(ImmutableArray<CompiledFunction> functions, ImmutableArray<StaticDataItem> data, ImmutableArray<CodeGenError> errors)
        {
            this.Functions = functions.IsDefault ? ImmutableArray<CompiledFunction>.Empty : functions;
            this.Data = data.IsDefault ? ImmutableArray<StaticDataItem>.Empty : data;
            this.Errors = errors.IsDefault ? ImmutableArray<CodeGenError>.Empty : errors;
        }

        public ImmutableArray<CompiledFunction> Functions { get; }

        public ImmutableArray<StaticDataItem> Data { get; }

        public ImmutableArray<CodeGenError> Errors { get; }
    }
}
