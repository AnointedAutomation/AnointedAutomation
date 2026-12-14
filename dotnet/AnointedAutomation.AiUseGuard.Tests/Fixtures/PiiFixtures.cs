// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>
    /// The shared detector fixtures: twenty true positives and twenty look-alikes for email, phone and Social Security
    /// number detection, with the exact value each positive must report.
    /// </summary>
    public static class PiiFixtures
    {
        /// <summary>Twenty texts that hold a standard email address and the address each one holds.</summary>
        /// <returns>The text and the exact address.</returns>
        public static TheoryData<string, string> EmailPositives()
        {
            TheoryData<string, string> data = new TheoryData<string, string>();
            data.Add("Write to mary@example.org today.", "mary@example.org");
            data.Add("Contact john.doe@sub.example.co.uk for details.", "john.doe@sub.example.co.uk");
            data.Add("jane_doe+tag@example.com", "jane_doe+tag@example.com");
            data.Add("sales%team@example.net", "sales%team@example.net");
            data.Add("first-last@example.io", "first-last@example.io");
            data.Add("user123@example.dev", "user123@example.dev");
            data.Add("a.b.c@example.museum", "a.b.c@example.museum");
            data.Add("x@y-z.example.com", "x@y-z.example.com");
            data.Add("info@sub.domain.example.edu", "info@sub.domain.example.edu");
            data.Add("no-reply@service.example.app", "no-reply@service.example.app");
            data.Add("office@st-marys.church", "office@st-marys.church");
            data.Add("help@example.travel", "help@example.travel");
            data.Add("person@example.technology", "person@example.technology");
            data.Add("test.user@example.photography", "test.user@example.photography");
            data.Add("name@example.co", "name@example.co");
            data.Add("user@example.info", "user@example.info");
            data.Add("user@example.biz", "user@example.biz");
            data.Add("user@example.mobi", "user@example.mobi");
            data.Add("user@example.name", "user@example.name");
            data.Add("user@example.aero", "user@example.aero");
            return data;
        }

        /// <summary>Twenty texts that look like an email address but are not one.</summary>
        /// <returns>The text to scan.</returns>
        public static TheoryData<string> EmailNegatives()
        {
            TheoryData<string> data = new TheoryData<string>();
            data.Add("a@b");
            data.Add("x..y@site.org");
            data.Add("@site.org");
            data.Add("name@-site.org");
            data.Add("photo@2x.png");
            data.Add("user@localhost");
            data.Add("a@b.c");
            data.Add(".dot@site.org");
            data.Add("dot.@site.org");
            data.Add("x@site..org");
            data.Add("x@site.org-");
            data.Add("x@@site.org");
            data.Add("x@ site.org");
            data.Add("@");
            data.Add("x@.org");
            data.Add("x@site.123");
            data.Add("mailto:");
            data.Add("site.org");
            data.Add("x at site");
            data.Add("x@site.o");
            return data;
        }

        /// <summary>Twenty texts that hold a phone number, the exact number and its confidence.</summary>
        /// <returns>The text, the exact number and the confidence.</returns>
        public static TheoryData<string, string, double> PhonePositives()
        {
            TheoryData<string, string, double> data = new TheoryData<string, string, double>();
            data.Add("Call (555) 234-5678 now.", "(555) 234-5678", 0.80);
            data.Add("Call (555)234-5678 now.", "(555)234-5678", 0.80);
            data.Add("Call 555-234-5678 now.", "555-234-5678", 0.80);
            data.Add("Call 555.234.5678 now.", "555.234.5678", 0.80);
            data.Add("Call 555 234 5678 now.", "555 234 5678", 0.80);
            data.Add("Call +1 555 234 5678 now.", "+1 555 234 5678", 0.80);
            data.Add("Call +1-555-234-5678 now.", "+1-555-234-5678", 0.80);
            data.Add("Call 1-555-234-5678 now.", "1-555-234-5678", 0.80);
            data.Add("Call 1.555.234.5678 now.", "1.555.234.5678", 0.80);
            data.Add("Call +1 (555) 234-5678 now.", "+1 (555) 234-5678", 0.80);
            data.Add("Call 1 (555) 234-5678 now.", "1 (555) 234-5678", 0.80);
            data.Add("Call +15552345678 now.", "+15552345678", 0.90);
            data.Add("Call +442071838750 now.", "+442071838750", 0.90);
            data.Add("Call +4930901820 now.", "+4930901820", 0.90);
            data.Add("Call +61299998888 now.", "+61299998888", 0.90);
            data.Add("Call +819012345678 now.", "+819012345678", 0.90);
            data.Add("Phone: 212-555-0199.", "212-555-0199", 0.80);
            data.Add("Phone: (212) 555-0199.", "(212) 555-0199", 0.80);
            data.Add("Phone: 415.555.2671.", "415.555.2671", 0.80);
            data.Add("Phone: +1 415 555 2671.", "+1 415 555 2671", 0.80);
            return data;
        }

        /// <summary>Twenty texts that look like a phone number but are not one.</summary>
        /// <returns>The text to scan.</returns>
        public static TheoryData<string> PhoneNegatives()
        {
            TheoryData<string> data = new TheoryData<string>();
            data.Add("2024-05-06");
            data.Add("05/06/2024");
            data.Add("ISBN 978-0-306-40615-7");
            data.Add("ISBN 555-234-5678");
            data.Add("555-234.5678");
            data.Add("123-456-7890");
            data.Add("012-345-6789");
            data.Add("555-1234");
            data.Add("5552345678");
            data.Add("555-234-56789");
            data.Add("555-234-5678-9");
            data.Add("1-555-234-5678-9");
            data.Add("+1555");
            data.Add("+0123456789");
            data.Add("Call 555 234-5678");
            data.Add("Ref 12345678901234567890");
            data.Add("555.234 5678");
            data.Add("abc555-234-5678");
            data.Add("555-234-5678abc");
            data.Add("(123) 456-7890");
            return data;
        }

        /// <summary>Twenty texts that hold an issued Social Security number and the exact number each one holds.</summary>
        /// <returns>The text and the exact number.</returns>
        public static TheoryData<string, string> SsnPositives()
        {
            TheoryData<string, string> data = new TheoryData<string, string>();
            data.Add("SSN 123-45-6789 on file.", "123-45-6789");
            data.Add("Her number is 234-56-7890.", "234-56-7890");
            data.Add("Record 345-67-8901.", "345-67-8901");
            data.Add("File 456-78-9012.", "456-78-9012");
            data.Add("ID 567-89-0123.", "567-89-0123");
            data.Add("Tax 678-90-1234.", "678-90-1234");
            data.Add("Form 789-01-2345.", "789-01-2345");
            data.Add("Copy 890-12-3456.", "890-12-3456");
            data.Add("Note 801-23-4567.", "801-23-4567");
            data.Add("Case 012-34-5678.", "012-34-5678");
            data.Add("SSN 234 56 7890.", "234 56 7890");
            data.Add("Number 345 67 8901.", "345 67 8901");
            data.Add("Record 456 78 9012.", "456 78 9012");
            data.Add("File 567 89 0123.", "567 89 0123");
            data.Add("Tax 678 90 1234.", "678 90 1234");
            data.Add("SSN: 789012345.", "789012345");
            data.Add("Social security number 890123456.", "890123456");
            data.Add("SSN 801234567.", "801234567");
            data.Add("Social Security 012345678.", "012345678");
            data.Add("SSN#123456789.", "123456789");
            return data;
        }

        /// <summary>Twenty texts that look like a Social Security number but cannot be an issued one.</summary>
        /// <returns>The text to scan.</returns>
        public static TheoryData<string> SsnInvalid()
        {
            TheoryData<string> data = new TheoryData<string>();
            data.Add("000-12-3456");
            data.Add("666-12-3456");
            data.Add("900-12-3456");
            data.Add("912-12-3456");
            data.Add("999-12-3456");
            data.Add("123-00-4567");
            data.Add("123-45-0000");
            data.Add("000 12 3456");
            data.Add("666 12 3456");
            data.Add("912 12 3456");
            data.Add("123 00 4567");
            data.Add("123 45 0000");
            data.Add("000123456");
            data.Add("666123456");
            data.Add("912123456");
            data.Add("123004567");
            data.Add("123450000");
            data.Add("123-45 6789");
            data.Add("123 45-6789");
            data.Add("1234567890");
            return data;
        }
    }
}
