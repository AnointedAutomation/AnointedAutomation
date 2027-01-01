// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public sealed class CodeGenError
    {
        public CodeGenError(string operation, string location, string message)
        {
            this.Operation = operation ?? throw new ArgumentNullException("operation");
            this.Location = location ?? throw new ArgumentNullException("location");
            this.Message = message ?? throw new ArgumentNullException("message");
        }

        public string Operation { get; }

        public string Location { get; }

        public string Message { get; }
    }
}
