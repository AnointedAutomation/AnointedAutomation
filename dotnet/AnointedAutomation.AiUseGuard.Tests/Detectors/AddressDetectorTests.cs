// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests of the US street address and PO box detector.</summary>
    public sealed class AddressDetectorTests
    {

        /// <summary>Proves an address inside a sentence stops at its ZIP, with an exact span.</summary>
        [Fact]
        public void Detect_AddressInSentence_ExactSpan()
        {
            AddressDetector detector = new AddressDetector();

            Detection match = Assert.Single(detector.Detect("She lives at 12 Chapel Lane, Brookfield, IL 60513 today."));
            Assert.Equal(13, match.start);
            Assert.Equal("12 Chapel Lane, Brookfield, IL 60513", match.Value);
        }

        /// <summary>Proves a business name with a street suffix but no house number is not an address.</summary>
        [Fact]
        public void Detect_BusinessNameWithYear_FindsNothing()
        {
            AddressDetector detector = new AddressDetector();

            Assert.Empty(detector.Detect("Main Street Bakery opened in 2020"));
        }

        /// <summary>Proves a direction before the street name is part of the span.</summary>
        [Fact]
        public void Detect_DirectionBeforeStreetName_ExactSpan()
        {
            AddressDetector detector = new AddressDetector();
            string text = "45 N Oak Ave";

            Detection match = Assert.Single(detector.Detect(text));
            Assert.Equal(text, match.Value);
        }
        /// <summary>Proves a full address with a unit, city, state and ZIP is one match with the exact span.</summary>
        [Fact]
        public void Detect_FullAddress_ExactSpan()
        {
            AddressDetector detector = new AddressDetector();
            string text = "123 Main St Apt 4, Springfield, IL 62704";

            IReadOnlyList<Detection> matches = detector.Detect(text);

            Detection match = Assert.Single(matches);
            Assert.Equal(DetectorIds.Address, match.DetectorId);
            Assert.Equal(RedactionCategory.StreetAddress, match.category);
            Assert.Equal(0, match.start);
            Assert.Equal(text.Length, match.length);
            Assert.Equal(text, match.Value);
            Assert.Equal(0.85, match.confidence, 2);
        }

        /// <summary>Proves a hash unit that follows a space is part of the span, with and without a city and ZIP.</summary>
        [Fact]
        public void Detect_HashUnitAfterStreet_ExactSpan()
        {
            AddressDetector detector = new AddressDetector();

            Detection shortMatch = Assert.Single(detector.Detect("123 Main St #4"));
            Assert.Equal("123 Main St #4", shortMatch.Value);

            string full = "123 Main St #4, Springfield, IL 62704";
            Detection fullMatch = Assert.Single(detector.Detect(full));
            Assert.Equal(full, fullMatch.Value);
        }

        /// <summary>Proves a house number that starts inside a token is not an address.</summary>
        [Fact]
        public void Detect_HouseNumberAfterALetterOrDigit_FindsNothing()
        {
            AddressDetector detector = new AddressDetector();

            Assert.Empty(detector.Detect("A12 Main St"));
            Assert.Empty(detector.Detect("Room101 Oak Ave"));
            Assert.Single(detector.Detect("Flat 12 Main St"));
        }

        /// <summary>Proves a house number with no street suffix is not an address.</summary>
        [Fact]
        public void Detect_HouseNumberWithoutSuffix_FindsNothing()
        {
            AddressDetector detector = new AddressDetector();

            Assert.Empty(detector.Detect("Order 123 Main shipped"));
        }

        /// <summary>Proves an incomplete city/state tail does not produce a negative span and the street still matches.</summary>
        [Fact]
        public void Detect_IncompleteCityStateTail_KeepsStreetSpan()
        {
            AddressDetector detector = new AddressDetector();

            Detection match = Assert.Single(detector.Detect("123 Main St, Springfield and more"));

            Assert.Equal("123 Main St", match.Value);
        }

        /// <summary>Proves a null prompt is rejected.</summary>
        [Fact]
        public void Detect_NullText_ThrowsArgumentNullException()
        {
            AddressDetector detector = new AddressDetector();

            Assert.Throws<ArgumentNullException>(() => detector.Detect(null!));
        }

        /// <summary>Proves a PO box written with full stops and inside a sentence is found.</summary>
        [Fact]
        public void Detect_PoBoxWithPeriods_Found()
        {
            AddressDetector detector = new AddressDetector();

            Detection match = Assert.Single(detector.Detect("Send it to P.O. Box 99 today."));
            Assert.Equal("P.O. Box 99", match.Value);
        }

        /// <summary>Proves a PO box is a match of its own with the exact span and confidence 0.90.</summary>
        [Fact]
        public void Detect_PoBox_ExactSpan()
        {
            AddressDetector detector = new AddressDetector();

            Detection match = Assert.Single(detector.Detect("PO Box 12"));
            Assert.Equal(0, match.start);
            Assert.Equal(9, match.length);
            Assert.Equal("PO Box 12", match.Value);
            Assert.Equal(0.90, match.confidence, 2);
        }

        /// <summary>Proves a street suffix that starts a longer word is not an address.</summary>
        [Fact]
        public void Detect_SuffixThatStartsALongerWord_FindsNothing()
        {
            AddressDetector detector = new AddressDetector();

            Assert.Empty(detector.Detect("123 Main Stand"));
        }

        /// <summary>Proves two addresses in one prompt are both found in document order.</summary>
        [Fact]
        public void Detect_TwoAddresses_SortedByStart()
        {
            AddressDetector detector = new AddressDetector();

            IReadOnlyList<Detection> matches = detector.Detect("12 Chapel Lane and 9 Oak Rd");

            Assert.Equal(2, matches.Count);
            Assert.Equal("12 Chapel Lane", matches[0].Value);
            Assert.Equal("9 Oak Rd", matches[1].Value);
        }

        /// <summary>Proves a unit and a city that ends the text are part of the span.</summary>
        [Fact]
        public void Detect_UnitAndCityAtEnd_ExactSpan()
        {
            AddressDetector detector = new AddressDetector();
            string text = "123 Main St Apt 4, Springfield";

            Detection match = Assert.Single(detector.Detect(text));
            Assert.Equal(text, match.Value);
        }

        /// <summary>Proves a ZIP+4 extension is part of the span.</summary>
        [Fact]
        public void Detect_ZipPlusFour_IncludedInSpan()
        {
            AddressDetector detector = new AddressDetector();
            string text = "123 Main St, Springfield, IL 62704-1234";

            Detection match = Assert.Single(detector.Detect(text));
            Assert.Equal(text.Length, match.length);
            Assert.Equal(text, match.Value);
        }
    }
}
