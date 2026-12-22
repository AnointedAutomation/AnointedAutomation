// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Concurrent;

namespace AnointedAutomation.Logging.Buffers
{
    internal static class LogBuffer
    {
        internal const int Capacity = 1000;

        internal static void Append(ConcurrentQueue<LogMessage> messages, LogMessage message)
        {
            messages.Enqueue(message);
            while (messages.Count > Capacity)
            {
                if (!messages.TryDequeue(out _))
                {
                    break;
                }
            }
        }
    }
}
