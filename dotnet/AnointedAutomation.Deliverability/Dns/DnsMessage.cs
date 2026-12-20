// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// Builds and reads DNS messages in the RFC 1035 wire format: one question, the standard header, name compression
    /// with backwards-only pointers and a bound on every length. Nothing here touches the network, so the parser can be
    /// held to captured bytes.
    /// </summary>
    internal static class DnsMessage
    {

        private const ushort ClassInternet = 1;
        private const ushort EdnsUdpPayloadSize = 4096;
        private const int HeaderLength = 12;
        private const int MaxLabelLength = 63;
        private const int MaxNameLength = 255;
        private const int MaxPointerJumps = 64;
        private const ushort RecursionDesiredFlag = 0x0100;
        private const ushort ResponseFlag = 0x8000;
        private const ushort TruncatedFlag = 0x0200;
        /// <summary>The A record type (RFC 1035 section 3.2.2).</summary>
        internal const ushort TypeA = 1;

        /// <summary>The AAAA record type (RFC 3596).</summary>
        internal const ushort TypeAaaa = 28;

        /// <summary>The CNAME record type (RFC 1035 section 3.2.2).</summary>
        internal const ushort TypeCname = 5;

        /// <summary>The MX record type (RFC 1035 section 3.2.2).</summary>
        internal const ushort TypeMx = 15;

        /// <summary>The NS record type (RFC 1035 section 3.2.2).</summary>
        internal const ushort TypeNs = 2;

        /// <summary>The OPT pseudo record type (RFC 6891).</summary>
        internal const ushort TypeOpt = 41;

        /// <summary>The PTR record type (RFC 1035 section 3.2.2).</summary>
        internal const ushort TypePtr = 12;

        /// <summary>The TXT record type (RFC 1035 section 3.2.2).</summary>
        internal const ushort TypeTxt = 16;

        /// <summary>
        /// Builds a standard query for one name and record type, optionally with an EDNS0 record that advertises a
        /// 4096 byte UDP payload (RFC 6891 section 6).
        /// </summary>
        /// <param name="id">The 16 bit query id.</param>
        /// <param name="name">The name to ask about, without a trailing dot.</param>
        /// <param name="qtype">The record type.</param>
        /// <param name="edns">True to add the EDNS0 OPT record.</param>
        /// <returns>The query bytes.</returns>
        /// <exception cref="ArgumentException">The name is empty, a label is too long, or the name is too long.</exception>
        internal static byte[] BuildQuery(ushort id, string name, ushort qtype, bool edns)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A DNS query needs a name.", nameof(name));
            }

            List<byte> bytes = new List<byte>(64);
            AppendUInt16(bytes, id);
            AppendUInt16(bytes, RecursionDesiredFlag);
            AppendUInt16(bytes, 1);
            AppendUInt16(bytes, 0);
            AppendUInt16(bytes, 0);
            AppendUInt16(bytes, edns ? (ushort)1 : (ushort)0);

            AppendName(bytes, name);
            AppendUInt16(bytes, qtype);
            AppendUInt16(bytes, ClassInternet);

            if (edns)
            {
                // The OPT record has the root name, its payload size in the class field and no data (RFC 6891 6.1.2).
                bytes.Add(0);
                AppendUInt16(bytes, TypeOpt);
                AppendUInt16(bytes, EdnsUdpPayloadSize);
                AppendUInt32(bytes, 0);
                AppendUInt16(bytes, 0);
            }

            return bytes.ToArray();
        }

        /// <summary>Reads the truncated bit of a response (RFC 1035 section 4.1.1).</summary>
        /// <param name="response">The response bytes.</param>
        /// <returns>True when the response was cut short and must be repeated over TCP.</returns>
        internal static bool IsTruncated(byte[] response)
        {
            if (response.Length < HeaderLength)
            {
                return false;
            }

            ushort flags = ReadUInt16(response, 2);
            return (flags & TruncatedFlag) != 0;
        }

        /// <summary>
        /// True when the response answers this query: the same id, the response bit set and the same question. A packet
        /// that does not match is discarded and the resolver keeps waiting.
        /// </summary>
        /// <param name="response">The response bytes.</param>
        /// <param name="id">The id the query used.</param>
        /// <param name="name">The name the query asked about.</param>
        /// <param name="qtype">The record type the query asked about.</param>
        /// <returns>True when the response belongs to the query.</returns>
        /// <exception cref="DnsParseException">The message cannot be read far enough to compare its question.</exception>
        internal static bool Matches(byte[] response, ushort id, string name, ushort qtype)
        {
            if (response.Length < HeaderLength)
            {
                return false;
            }
            if (ReadUInt16(response, 0) != id)
            {
                return false;
            }

            ushort flags = ReadUInt16(response, 2);
            if ((flags & ResponseFlag) == 0)
            {
                return false;
            }
            if (ReadUInt16(response, 4) == 0)
            {
                return false;
            }

            int offset = HeaderLength;
            string questionName = ReadName(response, ref offset);
            if (!string.Equals(TrimDot(questionName), TrimDot(name), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (offset + 4 > response.Length)
            {
                return false;
            }

            return ReadUInt16(response, offset) == qtype;
        }

        /// <summary>Reads one response for the question the query asked.</summary>
        /// <param name="response">The response bytes.</param>
        /// <param name="expectedId">The id the query used.</param>
        /// <param name="name">The name the query asked about.</param>
        /// <param name="qtype">The record type the query asked about.</param>
        /// <returns>The status and the records of the asked type.</returns>
        /// <exception cref="DnsParseException">The message is not a valid response to this query.</exception>
        internal static DnsParsed Parse(byte[] response, ushort expectedId, string name, ushort qtype)
        {
            int offset = ReadHeaderAndQuestions(response, expectedId, name, qtype, out int rcode, out int answerCount);
            if (rcode == 3)
            {
                return new DnsParsed(DnsStatus.NxDomain, new List<string>());
            }
            if (rcode != 0)
            {
                return new DnsParsed(DnsStatus.ServerFail, new List<string>());
            }

            List<string> records = ReadAnswers(response, ref offset, answerCount, qtype);
            if (records.Count == 0)
            {
                return new DnsParsed(DnsStatus.NoData, new List<string>());
            }

            return new DnsParsed(DnsStatus.Ok, records);
        }

        private static void AppendLabel(byte[] response, ref int position, int length, StringBuilder builder, ref int totalLength)
        {
            if (position + 1 + length > response.Length)
            {
                throw new DnsParseException("A DNS label runs past the end of the message.");
            }

            totalLength += length + 1;
            if (totalLength > MaxNameLength)
            {
                throw new DnsParseException("A DNS name is longer than 255 octets.");
            }

            if (builder.Length > 0)
            {
                builder.Append('.');
            }
            builder.Append(Encoding.ASCII.GetString(response, position + 1, length));
            position += length + 1;
        }

        /// <summary>Appends one name as its length-prefixed labels and the root label.</summary>
        private static void AppendName(List<byte> bytes, string name)
        {
            string trimmed = TrimDot(name);
            string[] labels = trimmed.Split('.');
            int totalLength = 1;
            for (int i = 0; i < labels.Length; i++)
            {
                string label = labels[i];
                if (label.Length == 0)
                {
                    throw new ArgumentException("A DNS name must not hold an empty label.", nameof(name));
                }
                if (label.Length > MaxLabelLength)
                {
                    throw new ArgumentException("A DNS label must be 63 characters or fewer.", nameof(name));
                }

                totalLength += label.Length + 1;
                if (totalLength > MaxNameLength)
                {
                    throw new ArgumentException("A DNS name must be 255 octets or fewer.", nameof(name));
                }

                bytes.Add((byte)label.Length);
                byte[] text = Encoding.ASCII.GetBytes(label);
                for (int c = 0; c < text.Length; c++)
                {
                    bytes.Add(text[c]);
                }
            }

            bytes.Add(0);
        }

        private static void AppendUInt16(List<byte> bytes, ushort value)
        {
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)(value & 0xFF));
        }

        private static void AppendUInt32(List<byte> bytes, uint value)
        {
            bytes.Add((byte)(value >> 24));
            bytes.Add((byte)((value >> 16) & 0xFF));
            bytes.Add((byte)((value >> 8) & 0xFF));
            bytes.Add((byte)(value & 0xFF));
        }

        private static int FollowPointer(byte[] response, int position, byte length, ref int offset, ref bool jumped, ref int jumps)
        {
            if (position + 1 >= response.Length)
            {
                throw new DnsParseException("A DNS compression pointer is cut short.");
            }

            int pointer = ((length & 0x3F) << 8) | response[position + 1];
            if (pointer >= position)
            {
                throw new DnsParseException("A DNS compression pointer must point backwards.");
            }

            jumps++;
            if (jumps > MaxPointerJumps)
            {
                throw new DnsParseException("A DNS name has too many compression pointers.");
            }
            if (!jumped)
            {
                offset = position + 2;
                jumped = true;
            }
            return pointer;
        }

        private static string ReadAddress(byte[] response, int offset, int dataLength, int expectedLength, string error)
        {
            if (dataLength != expectedLength)
            {
                throw new DnsParseException(error);
            }
            byte[] address = new byte[expectedLength];
            Array.Copy(response, offset, address, 0, expectedLength);
            return new IPAddress(address).ToString();
        }

        private static void ReadAnswer(byte[] response, ref int offset, ushort qtype, List<string> records)
        {
            ReadName(response, ref offset);
            if (offset + 10 > response.Length)
            {
                throw new DnsParseException("A DNS answer is cut short.");
            }

            ushort type = ReadUInt16(response, offset);
            offset += 2;
            offset += 2;
            offset += 4;
            int dataLength = ReadUInt16(response, offset);
            offset += 2;
            if (dataLength < 0 || offset + dataLength > response.Length)
            {
                throw new DnsParseException("A DNS answer is longer than the message.");
            }

            if (type == qtype)
            {
                records.Add(ReadRecord(response, offset, dataLength, type));
            }
            offset += dataLength;
        }

        private static List<string> ReadAnswers(byte[] response, ref int offset, int answerCount, ushort qtype)
        {
            List<string> records = new List<string>();
            for (int i = 0; i < answerCount; i++)
            {
                ReadAnswer(response, ref offset, qtype, records);
            }
            return records;
        }

        private static int ReadHeaderAndQuestions(byte[] response, ushort expectedId, string name, ushort qtype, out int rcode, out int answerCount)
        {
            if (response.Length < HeaderLength)
            {
                throw new DnsParseException("The response is shorter than a DNS header.");
            }
            if (ReadUInt16(response, 0) != expectedId)
            {
                throw new DnsParseException("The response id does not match the query id.");
            }

            ushort flags = ReadUInt16(response, 2);
            if ((flags & ResponseFlag) == 0)
            {
                throw new DnsParseException("The message is not a response.");
            }

            rcode = flags & 0x000F;
            int questionCount = ReadUInt16(response, 4);
            answerCount = ReadUInt16(response, 6);
            int offset = HeaderLength;
            for (int i = 0; i < questionCount; i++)
            {
                ValidateQuestion(response, ref offset, i, name, qtype);
            }
            return offset;
        }

        private static string ReadMx(byte[] response, int offset, int dataLength)
        {
            if (dataLength < 3)
            {
                throw new DnsParseException("An MX record is too short.");
            }

            int preference = ReadUInt16(response, offset);
            int nameOffset = offset + 2;
            string host = ReadName(response, ref nameOffset);
            return preference.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + host;
        }

        /// <summary>
        /// Reads one name at an offset, following compression pointers that point strictly backwards and refusing a
        /// pointer loop, a forward pointer or a name longer than 255 octets (RFC 1035 section 2.3.4, section 4.1.4).
        /// </summary>
        private static string ReadName(byte[] response, ref int offset)
        {
            StringBuilder builder = new StringBuilder();
            int position = offset;
            int totalLength = 0;
            int jumps = 0;
            bool jumped = false;

            while (true)
            {
                if (position >= response.Length)
                {
                    throw new DnsParseException("A DNS name runs past the end of the message.");
                }

                byte length = response[position];
                if ((length & 0xC0) == 0xC0)
                {
                    position = FollowPointer(response, position, length, ref offset, ref jumped, ref jumps);
                    continue;
                }

                if ((length & 0xC0) != 0)
                {
                    throw new DnsParseException("A DNS label length is not supported.");
                }
                if (length == 0)
                {
                    if (!jumped)
                    {
                        offset = position + 1;
                    }
                    break;
                }
                AppendLabel(response, ref position, length, builder, ref totalLength);
            }

            return builder.ToString();
        }

        /// <summary>Reads the data of one answer in its text form for the record type.</summary>
        private static string ReadRecord(byte[] response, int offset, int dataLength, ushort type)
        {
            if (type == TypeTxt)
            {
                return ReadTxt(response, offset, dataLength);
            }
            if (type == TypeA)
            {
                return ReadAddress(response, offset, dataLength, 4, "An A record must hold four bytes.");
            }
            if (type == TypeAaaa)
            {
                return ReadAddress(response, offset, dataLength, 16, "An AAAA record must hold sixteen bytes.");
            }
            if (type == TypeMx)
            {
                return ReadMx(response, offset, dataLength);
            }

            int recordOffset = offset;
            return ReadName(response, ref recordOffset);
        }

        private static string ReadTxt(byte[] response, int offset, int dataLength)
        {
            // RFC 7208 section 3.3: the character-strings of one record are joined with no separator.
            List<byte> text = new List<byte>(dataLength);
            int position = offset;
            int end = offset + dataLength;
            while (position < end)
            {
                int length = response[position];
                position++;
                if (position + length > end)
                {
                    throw new DnsParseException("A TXT character-string is longer than its record.");
                }

                for (int i = 0; i < length; i++)
                {
                    text.Add(response[position + i]);
                }
                position += length;
            }

            return Encoding.UTF8.GetString(text.ToArray());
        }

        private static ushort ReadUInt16(byte[] data, int offset)
        {
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }

        /// <summary>Removes one trailing dot, so an absolute name and a relative one compare equal.</summary>
        private static string TrimDot(string name)
        {
            if (name.EndsWith(".", StringComparison.Ordinal))
            {
                return name.Substring(0, name.Length - 1);
            }

            return name;
        }

        private static void ValidateQuestion(byte[] response, ref int offset, int index, string name, ushort qtype)
        {
            string questionName = ReadName(response, ref offset);
            if (offset + 4 > response.Length)
            {
                throw new DnsParseException("A DNS question is cut short.");
            }

            ushort questionType = ReadUInt16(response, offset);
            offset += 2;
            offset += 2;
            if (index == 0 && !string.Equals(TrimDot(questionName), TrimDot(name), StringComparison.OrdinalIgnoreCase))
            {
                throw new DnsParseException("The response question does not match the query.");
            }
            if (index == 0 && questionType != qtype)
            {
                throw new DnsParseException("The response question type does not match the query.");
            }
        }
    }

    /// <summary>The status and records of one parsed response.</summary>
    internal sealed class DnsParsed
    {
        /// <summary>Creates a parsed response.</summary>
        /// <param name="status">The outcome.</param>
        /// <param name="records">The records of the asked type, empty unless the status is Ok.</param>
        internal DnsParsed(DnsStatus status, IReadOnlyList<string> records)
        {
            Status = status;
            Records = records;
        }

        /// <summary>The records of the asked type, empty unless the status is <see cref="DnsStatus.Ok"/>.</summary>
        internal IReadOnlyList<string> Records { get; }

        /// <summary>The outcome.</summary>
        internal DnsStatus Status { get; }
    }

    /// <summary>
    /// A response that cannot be trusted: a bad id or question, a cut message, a forward or looping compression pointer
    /// or an over-long name. The resolver turns it into <see cref="DnsStatus.ServerFail"/> at its own boundary.
    /// </summary>
    public sealed class DnsParseException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What is wrong with the response.</param>
        public DnsParseException(string message)
            : base(message)
        {
        }
    }
}
