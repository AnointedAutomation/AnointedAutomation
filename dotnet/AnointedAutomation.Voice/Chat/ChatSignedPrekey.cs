// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>The signed prekey id, public key and signature. The receiving constructor copies the byte arrays.</summary>
    public readonly struct ChatSignedPrekey
    {
        /// <summary>Groups the inputs for a ChatDeviceBundle.</summary>
        /// <param name="signedPrekeyId">The signed prekey id.</param>
        /// <param name="signedPrekey">The 32 byte signed prekey public key.</param>
        /// <param name="signedPrekeySignature">The 64 byte identity signature over the signed prekey.</param>
        public ChatSignedPrekey(uint signedPrekeyId, byte[] signedPrekey, byte[] signedPrekeySignature)
        {
            SignedPrekeyId = signedPrekeyId;
            SignedPrekey = signedPrekey;
            SignedPrekeySignature = signedPrekeySignature;
        }

        internal byte[] SignedPrekey { get; }

        internal uint SignedPrekeyId { get; }

        internal byte[] SignedPrekeySignature { get; }
    }
}
