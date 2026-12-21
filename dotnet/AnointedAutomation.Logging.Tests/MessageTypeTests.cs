// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using Xunit;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Logging.Tests
{
    public class MessageTypeTests
    {
        [Fact]
        public void MessageType_HasCorrectValues()
        {
            // Assert
            Assert.Equal(0, (int)MessageType.Error);
            Assert.Equal(1, (int)MessageType.Warning);
            Assert.Equal(2, (int)MessageType.Success);
            Assert.Equal(3, (int)MessageType.Informational);
            Assert.Equal(4, (int)MessageType.Message);
            Assert.Equal(5, (int)MessageType.Critical);
            Assert.Equal(6, (int)MessageType.Celebrate);
            Assert.Equal(7, (int)MessageType.Debug);
            Assert.Equal(8, (int)MessageType.Trace);
        }
    }
}
