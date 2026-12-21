// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.APIMiddleware.Utility
{
    /// <summary>Correlate network events within one process without retaining the source address in logs.</summary>
    internal static class AddressLog
    {
        private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);

        /// <summary>Keep every cause and stack without copying provider messages or exception data.</summary>
        internal static string DescribeFailure(Exception failure)
        {
            StringBuilder details = new StringBuilder();
            Stack<Exception> pending = new Stack<Exception>();
            pending.Push(failure);
            while (pending.Count > 0)
            {
                Exception current = pending.Pop();
                details.AppendLine(current.GetType().FullName).AppendLine(current.StackTrace);
                AggregateException? aggregate = current as AggregateException;
                if (aggregate != null)
                {
                    for (int index = aggregate.InnerExceptions.Count - 1; index >= 0; index--)
                    {
                        pending.Push(aggregate.InnerExceptions[index]);
                    }
                }
                else if (current.InnerException != null)
                {
                    pending.Push(current.InnerException);
                }
            }
            return details.ToString();
        }

        /// <summary>Returns an opaque process-local token. Never use it for access decisions.</summary>
        internal static string ForLog(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "(no client address)";
            }
            byte[] digest = HMACSHA256.HashData(Key, Encoding.UTF8.GetBytes(value));
            return "client-" + System.Convert.ToHexString(digest, 0, 12);
        }
    }
}
