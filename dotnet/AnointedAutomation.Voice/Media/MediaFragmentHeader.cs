// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Media
{
    /// <summary>The five fields in a media fragment header, in wire order.</summary>
    /// <param name="Track">1 for camera video, 2 for screen share.</param>
    /// <param name="Flags">Only bit 0 (key frame) may be set.</param>
    /// <param name="FrameId">The frame id from the media header.</param>
    /// <param name="FragmentIndex">This fragment's index.</param>
    /// <param name="FragmentCount">The frame's fragment count.</param>
    public readonly record struct MediaFragmentHeader(byte Track, byte Flags, uint FrameId, ushort FragmentIndex, ushort FragmentCount);
}
