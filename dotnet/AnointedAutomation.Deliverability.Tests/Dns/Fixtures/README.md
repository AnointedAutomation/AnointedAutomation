# DNS response fixtures

Jesus is King ✝️

These `.bin` files are complete DNS responses in the RFC 1035 wire format, with query id `0x1234`, the question
`example.com TXT IN` and class `IN`. The parser tests read them byte for byte, so no test sends a packet and no test
needs a network.

They were written byte by byte from RFC 1035 (header, question, answer with compression) on a machine without network
access, not captured from a live resolver. The `dig` command below each file is the one that captures the same answer;
re-capturing it needs the same query id and the same question, so a fresh capture is a new file and a review, not a
drop-in replacement.

| File | What it holds |
|---|---|
| `txt-multi-chunk.bin` | One TXT record as two character-strings, `"v=spf1 "` and `"include:_spf.example.com -all"`, whose owner is the pointer `0xC00C`. |
| `nxdomain.bin` | RCODE 3 with no answers. |
| `nodata.bin` | RCODE 0 with no answers. |
| `tc-truncated.bin` | RCODE 0 with the TC bit set, which starts the TCP retry. |
| `pointer-loop.bin` | Answer owner is a compression pointer to the pointer's own offset. The parser must reject it. |
| `forward-pointer.bin` | Answer owner is a compression pointer to an offset after itself. The parser must reject it. |
| `name-over-255.bin` | Answer owner is five 63 byte labels, 320 octets on the wire. The parser must reject it. |

How each was captured (or, for the invalid ones, how the same bytes are produced by a broken server):

```sh
dig @192.0.2.53 -p 53 example.com TXT +noedns +norecurse +tries=1 +time=5
```

The fixed invalid fixtures (`pointer-loop`, `forward-pointer`, `name-over-255`) cannot come from a correct resolver;
they are the bytes a hostile or broken one sends, and a test pins the refusal. The header of each file is
`id 0x1234`, `flags 0x8180` (`0x8183` for NXDOMAIN, `0x8380` for truncated), one question, one answer where present.
