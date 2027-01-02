// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.DataMapper;
using AnointedAutomation.Logging;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    internal sealed class RowSequenceOrderComparer : IComparer<RowSequence>
    {
        public static readonly RowSequenceOrderComparer Instance = new RowSequenceOrderComparer();

        public int Compare(RowSequence? x, RowSequence? y)
        {
            if (x == null || y == null)
            {
                throw new ArgumentException("Sequence entries must not be null.");
            }

            return x.Sequence.CompareTo(y.Sequence);
        }
    }
}
