// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.DonationReceipts.Receipts;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Covers #827 review: the in-memory numbering hands out the prefix plus a six-digit counter, once each.</summary>
    public class InMemoryReceiptNumberingTests
    {
        /// <summary>Proves the first number is the start value and every call advances the counter by one.</summary>
        [Fact]
        public void Next_StartsAtGivenNumberAndAdvances()
        {
            InMemoryReceiptNumbering numbering = new InMemoryReceiptNumbering("R-", 1L);

            Assert.Equal("R-000001", numbering.Next());
            Assert.Equal("R-000002", numbering.Next());
            Assert.Equal("R-000003", numbering.Next());
        }

        /// <summary>Proves concurrent callers sharing one numbering never receive the same receipt number.</summary>
        [Fact]
        public void Next_IsThreadSafe()
        {
            InMemoryReceiptNumbering numbering = new InMemoryReceiptNumbering("R-", 1L);
            string[] numbers = new string[1000];

            Parallel.For(0, numbers.Length, index => { numbers[index] = numbering.Next(); });

            HashSet<string> distinct = new HashSet<string>();
            for (int i = 0; i < numbers.Length; i++)
            {
                Assert.True(distinct.Add(numbers[i]), "Duplicate receipt number " + numbers[i] + ".");
            }
            Assert.Equal(numbers.Length, distinct.Count);
            Assert.Contains("R-001000", distinct);
        }
    }
}
