// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.CodeGen
{
    /// <summary>
    /// Tracks the stack frame layout and rsp offset for one method.
    /// </summary>
    public sealed class FrameLayout
    {
        private readonly List<int> locals = new List<int>();
        private int rspOffset;
        private int temporaryDepth;

        public FrameLayout() : this(0) { }

        public FrameLayout(int argumentCount)
        {
            if (argumentCount < 0 || argumentCount > 6)
            {
                throw new ArgumentOutOfRangeException("argumentCount", argumentCount, "AA2009: at most 6 arguments");
            }
            this.ArgumentCount = argumentCount;
            this.rspOffset = 0;
        }

        public int ArgumentCount { get; }

        /// <summary>
        /// Current tracked rsp offset relative to frame base. Must be multiple of 16 at every call.
        /// </summary>
        public int RspOffset
        {
            get { return this.rspOffset; }
        }

        public int TemporaryDepth
        {
            get { return this.temporaryDepth; }
        }

        public int AllocateLocal(int sizeBytes)
        {
            if (sizeBytes <= 0)
            {
                throw new ArgumentOutOfRangeException("sizeBytes", sizeBytes, "size must be positive");
            }
            int aligned = (sizeBytes + 7) / 8 * 8;
            this.locals.Add(aligned);
            return -(this.locals.Count * 8); // placeholder rbp-relative
        }

        public void PushTemporary()
        {
            this.rspOffset += 8;
            this.temporaryDepth += 1;
        }

        public void PopTemporary()
        {
            if (this.temporaryDepth <= 0)
            {
                throw new InvalidOperationException("no temporary to pop");
            }
            this.rspOffset -= 8;
            this.temporaryDepth -= 1;
        }

        public int FrameSize
        {
            get
            {
                int total = 0;
                foreach (int size in this.locals)
                {
                    total += size;
                }
                // round up to 16
                if (total % 16 != 0)
                {
                    total += 16 - (total % 16);
                }
                return total;
            }
        }

        public bool IsAligned
        {
            get { return this.rspOffset % 16 == 0; }
        }
    }
}
