// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// Parses an RFC 1035 answer packet. The parser has guards for every size and pointer case: an answer longer than
    /// one TCP frame is rejected, a character-string that runs past its record is dropped, and a compression pointer is
    /// followed at most 128 times, so a pointer loop cannot hang the resolver.
    /// </summary>
    internal static class DnsMessage
    {
        /// <summary>The largest answer the resolver accepts, the TCP frame length limit.</summary>
        internal const int MaximumPacketLength = 65535;

        /// <summary>True when the answer carries the truncated flag, so it must be retried over TCP.</summary>
        /// <param name="answer">The answer packet.</param>
        /// <returns>True for a truncated answer.</returns>
        internal static bool IsTruncated(byte[] answer)
        {
            return answer.Length >= 4 && (answer[2] & 0x02) != 0;
        }

        /// <summary>Parses the answer records of one type.</summary>
        /// <param name="answer">The answer packet.</param>
        /// <param name="type">The record type asked for.</param>
        /// <returns>The parsed answer.</returns>
        internal static DnsResult Parse(byte[] answer, ushort type)
        {
            if (answer.Length < 12 || answer.Length > MaximumPacketLength)
            {
                DnsLog.Warning("the answer", type, "the packet length is outside the RFC 1035 frame.");
                return new DnsResult(DnsStatus.ServerFail, Array.Empty<string>());
            }

            int rcode = answer[3] & 0x0F;
            if (rcode == 3)
            {
                return new DnsResult(DnsStatus.NxDomain, Array.Empty<string>());
            }
            if (rcode != 0)
            {
                return new DnsResult(DnsStatus.ServerFail, Array.Empty<string>());
            }

            int questions = (answer[4] << 8) | answer[5];
            int answers = (answer[6] << 8) | answer[7];

            int offset = 12;
            for (int i = 0; i < questions && offset < answer.Length; i++)
            {
                if (!SkipName(answer, ref offset))
                {
                    return new DnsResult(DnsStatus.ServerFail, Array.Empty<string>());
                }
                offset += 4;
            }

            List<string> records = new List<string>();
            for (int i = 0; i < answers && offset + 10 <= answer.Length; i++)
            {
                if (!SkipName(answer, ref offset))
                {
                    break;
                }
                int recordType = (answer[offset] << 8) | answer[offset + 1];
                int dataLength = (answer[offset + 8] << 8) | answer[offset + 9];
                offset += 10;
                int dataEnd = offset + dataLength;
                if (dataEnd > answer.Length)
                {
                    break;
                }

                string? text = ReadRecord(answer, offset, dataLength, recordType, recordType == type);
                if (text != null)
                {
                    records.Add(text);
                }
                offset = dataEnd;
            }

            if (records.Count == 0)
            {
                return new DnsResult(DnsStatus.NoData, Array.Empty<string>());
            }
            if (type == 15)
            {
                records.Sort(CompareMx);
            }
            return new DnsResult(DnsStatus.Ok, records);
        }

        /// <summary>Reads one answer record as text, or null when the type is not the one asked for.</summary>
        /// <param name="answer">The answer packet.</param>
        /// <param name="offset">Where the record data starts.</param>
        /// <param name="length">The record data length.</param>
        /// <param name="recordType">The record's type.</param>
        /// <param name="wanted">True when this is the type that was asked for.</param>
        /// <returns>The record text, or null.</returns>
        internal static string? ReadRecord(byte[] answer, int offset, int length, int recordType, bool wanted)
        {
            if (!wanted)
            {
                return null;
            }

            if (recordType == 16)
            {
                StringBuilder text = new StringBuilder();
                int end = offset + length;
                int position = offset;
                while (position < end)
                {
                    int chunk = answer[position];
                    position++;
                    if (position + chunk > end)
                    {
                        break;
                    }
                    text.Append(Encoding.UTF8.GetString(answer, position, chunk));
                    position += chunk;
                }
                return text.ToString();
            }
            if (recordType == 1 && length == 4)
            {
                return answer[offset].ToString(CultureInfo.InvariantCulture) + "."
                    + answer[offset + 1].ToString(CultureInfo.InvariantCulture) + "."
                    + answer[offset + 2].ToString(CultureInfo.InvariantCulture) + "."
                    + answer[offset + 3].ToString(CultureInfo.InvariantCulture);
            }
            if (recordType == 28 && length == 16)
            {
                byte[] bytes = new byte[16];
                Array.Copy(answer, offset, bytes, 0, 16);
                return new IPAddress(bytes).ToString();
            }
            if (recordType == 15 && length > 2)
            {
                int preference = (answer[offset] << 8) | answer[offset + 1];
                int position = offset + 2;
                string host = ReadName(answer, ref position);
                return preference.ToString(CultureInfo.InvariantCulture) + " " + host;
            }
            if (recordType == 12 || recordType == 5)
            {
                int position = offset;
                return ReadName(answer, ref position);
            }

            return null;
        }

        /// <summary>Sorts MX records by preference ascending, then host ordinal.</summary>
        /// <param name="left">The first record.</param>
        /// <param name="right">The second record.</param>
        /// <returns>The comparison result.</returns>
        internal static int CompareMx(string left, string right)
        {
            int leftSpace = left.IndexOf(' ');
            int rightSpace = right.IndexOf(' ');
            int leftPreference = int.Parse(left.Substring(0, leftSpace), CultureInfo.InvariantCulture);
            int rightPreference = int.Parse(right.Substring(0, rightSpace), CultureInfo.InvariantCulture);
            if (leftPreference != rightPreference)
            {
                return leftPreference.CompareTo(rightPreference);
            }
            return string.CompareOrdinal(left.Substring(leftSpace + 1), right.Substring(rightSpace + 1));
        }

        /// <summary>Reads a possibly compressed name and moves the offset past it.</summary>
        /// <param name="packet">The packet.</param>
        /// <param name="offset">The read position, advanced past the name in the record.</param>
        /// <returns>The name, without a trailing dot.</returns>
        internal static string ReadName(byte[] packet, ref int offset)
        {
            List<string> labels = new List<string>();
            int position = offset;
            int guard = 0;
            bool jumped = false;

            while (position < packet.Length && guard < 128)
            {
                guard++;
                int length = packet[position];
                if (length == 0)
                {
                    if (!jumped)
                    {
                        offset = position + 1;
                    }
                    return string.Join(".", labels);
                }
                if ((length & 0xC0) == 0xC0)
                {
                    if (position + 1 >= packet.Length)
                    {
                        break;
                    }
                    int pointer = ((length & 0x3F) << 8) | packet[position + 1];
                    if (!jumped)
                    {
                        offset = position + 2;
                    }
                    jumped = true;
                    position = pointer;
                    continue;
                }
                position++;
                if (position + length > packet.Length)
                {
                    break;
                }
                labels.Add(Encoding.UTF8.GetString(packet, position, length));
                position += length;
            }

            if (!jumped)
            {
                offset = position;
            }
            return string.Join(".", labels);
        }

        /// <summary>Skips a possibly compressed name.</summary>
        /// <param name="packet">The packet.</param>
        /// <param name="offset">The read position, advanced past the name.</param>
        /// <returns>True when a name was read.</returns>
        internal static bool SkipName(byte[] packet, ref int offset)
        {
            int before = offset;
            ReadName(packet, ref offset);
            return offset > before;
        }
    }
}
