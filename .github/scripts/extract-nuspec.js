// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
const fs = require('fs');
const zlib = require('zlib');
const file = process.argv[2];
const data = fs.readFileSync(file);
function findEOCD(b) {
  for (let i = b.length - 22; i >= 0; i--) {
    if (b.readUInt32LE(i) === 0x06054b50) return i;
  }
  return -1;
}
const eocd = findEOCD(data);
if (eocd < 0) { process.stderr.write('EOCD not found\n'); process.exit(1); }
const cdSize = data.readUInt32LE(eocd + 12);
const cdOffset = data.readUInt32LE(eocd + 16);
let pos = cdOffset;
const end = cdOffset + cdSize;
while (pos < end) {
  if (data.readUInt32LE(pos) !== 0x02014b50) break;
  const method = data.readUInt16LE(pos + 10);
  const csize = data.readUInt32LE(pos + 20);
  const fnlen = data.readUInt16LE(pos + 28);
  const extra = data.readUInt16LE(pos + 30);
  const commlen = data.readUInt16LE(pos + 32);
  const lho = data.readUInt32LE(pos + 42);
  const name = data.toString('utf8', pos + 46, pos + 46 + fnlen);
  if (name.endsWith('.nuspec')) {
    const lfnlen = data.readUInt16LE(lho + 26);
    const lextra = data.readUInt16LE(lho + 28);
    const dataOffset = lho + 30 + lfnlen + lextra;
    const raw = data.slice(dataOffset, dataOffset + csize);
    let out;
    if (method === 0) out = raw;
    else if (method === 8) out = zlib.inflateRawSync(raw);
    else { process.stderr.write('unsupported method ' + method + '\n'); process.exit(1); }
    process.stdout.write(out);
    process.exit(0);
  }
  pos += 46 + fnlen + extra + commlen;
}
process.stderr.write('nuspec not found\n'); process.exit(1);
