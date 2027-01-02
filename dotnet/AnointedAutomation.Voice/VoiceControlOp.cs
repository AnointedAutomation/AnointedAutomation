// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
namespace AnointedAutomation.Voice
{

    /// <summary>Control commands the host API sends to the voice server.</summary>
    public enum VoiceControlOp : byte
    {
        /// <summary>Not a valid command.</summary>
        Unknown = 0,
        /// <summary>Replace the full set of speakers a listener may hear in a room.</summary>
        SetAllowed = 1,
        /// <summary>Add and remove speakers from a listener's allowed set in a room.</summary>
        ChangeAllowed = 2,
        /// <summary>Stop forwarding a user's audio in a room (the user still hears).</summary>
        Mute = 3,
        /// <summary>Forward a muted user's audio again.</summary>
        Unmute = 4,
        /// <summary>Drop the user's live connection to a room.</summary>
        Kick = 5,
        /// <summary>Drop every live connection of the user and reject tokens issued at or before now.</summary>
        Invalidate = 6,
        /// <summary>Drop every connection in the room and forget its sets and mutes.</summary>
        CloseRoom = 7
    }
}
