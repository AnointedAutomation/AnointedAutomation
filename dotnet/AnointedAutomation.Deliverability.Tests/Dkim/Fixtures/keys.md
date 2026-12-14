# DKIM test keys

Jesus is King ✝️

Throwaway public keys for the DKIM tests. The private halves were discarded after generation. The fixture strings
live in `../DkimFixtures.cs`; each is the base64 of the DER bytes below, made with OpenSSL 3.0.13.

## RSA: 2048, 1024 and 512 bits

    openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out rsa2048.pem
    openssl pkey -in rsa2048.pem -pubout -outform DER -out rsa2048.der
    base64 -w0 rsa2048.der

The 1024-bit and 512-bit keys use the same commands with `rsa_keygen_bits:1024` and `rsa_keygen_bits:512`. OpenSSL
prints the modulus length the fixtures must match:

    openssl rsa -pubin -in rsa2048.pem -text -noout | head -1   # Public-Key: (2048 bit)
    openssl rsa -pubin -in rsa1024.pem -text -noout | head -1   # Public-Key: (1024 bit)
    openssl rsa -pubin -in rsa512.pem -text -noout | head -1    # Public-Key: (512 bit)

`DerReaderTests.Modulus_MatchesOpenSsl` asserts those three numbers, so a parser change cannot silently misread a key.

## ed25519

    openssl genpkey -algorithm ed25519 -out ed25519.pem
    openssl pkey -in ed25519.pem -pubout -outform DER -out ed25519.der
    tail -c 32 ed25519.der | base64 -w0

A DKIM ed25519 `p=` is the raw 32-byte key (RFC 8463), not the 44-byte DER wrapper, so the fixture is the last 32
bytes of the DER SubjectPublicKeyInfo.

## Bad input

`BadBase64` is plain text, not base64, so the checker reports `dkim.syntax` instead of guessing a key.
