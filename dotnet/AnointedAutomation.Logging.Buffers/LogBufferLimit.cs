// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging.Buffers;

// Preserve the public constant on each existing type for source and binary compatibility.
#if AA_APIMIDDLEWARES
namespace AnointedAutomation.APIMiddleware
#elif AA_REPOSITORY_MONGO
namespace AnointedAutomation.Repository.Mongo
#else
namespace AnointedAutomation.Repository.MySql
#endif
{
#if AA_APIMIDDLEWARES
    public partial class IPBlacklistMiddleware
#elif AA_REPOSITORY_MONGO
    public partial class MongoHelper
#else
    public partial class MySqlHelper
#endif
    {
        /// <summary>The most log messages kept in the in-memory buffer; older ones are dropped first.</summary>
        public const int MaxBufferedLogs = LogBuffer.Capacity;
    }
}
