// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
namespace AnointedAutomation.Voice
{

    /// <summary>Result of one control command, sent back in a <see cref="VoiceFrameType.ControlAck"/> frame.</summary>
    public enum VoiceControlStatus : byte
    {
        /// <summary>No answer was read.</summary>
        Unknown = 0,
        /// <summary>The command was applied.</summary>
        Ok = 1,
        /// <summary>The command could not be decoded.</summary>
        Malformed = 2,
        /// <summary>The room limit was reached, so the room could not be created.</summary>
        RoomLimitReached = 3
    }
}
