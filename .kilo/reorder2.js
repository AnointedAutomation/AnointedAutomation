const fs = require('fs');
const path = '/tmp/foundation_flow.cs';
let text = fs.readFileSync(path, 'utf8');
let lines = text.split('\n');

function findOuterBody() {
  let start = -1;
  for (let i = 0; i < lines.length; i++) {
    if (/^    (?:public|internal|private|protected)?\s*(?:static\s+)?(?:sealed\s+)?class\s+OwnershipFlowAnalysis\b/.test(lines[i])) { start = i; break; }
  }
  if (start < 0) throw new Error('class not found');
  let bodyStart = -1;
  for (let j = start; j < lines.length; j++) {
    if (lines[j].includes('{')) { bodyStart = j + 1; break; }
  }
  let bodyEnd = -1;
  for (let j = bodyStart; j < lines.length; j++) {
    if (/^    \}$/.test(lines[j])) { bodyEnd = j; break; }
  }
  if (bodyEnd < 0) throw new Error('body end not found');
  return { bodyStart, bodyEnd };
}

function isMemberLine(line) {
  return /^        (private|internal|public|protected|static|sealed|partial|readonly|const|volatile)\b/.test(line);
}

function extractBlocks(bodyLines) {
  const blocks = [];
  let i = 0;
  const n = bodyLines.length;
  while (i < n) {
    if (!isMemberLine(bodyLines[i])) { i++; continue; }
    let start = i;
    while (start > 0 && /^        \/\/\//.test(bodyLines[start - 1])) start--;
    let j = i + 1;
    while (j < n && !isMemberLine(bodyLines[j])) j++;
    // include trailing blank lines up to the next member, but normalize later
    let end = j;
    while (end > start && bodyLines[end - 1].trim() === '') end--;
    blocks.push({ start, end, lines: bodyLines.slice(start, end) });
    i = end;
  }
  return blocks;
}

function declOf(block) {
  return block.lines.filter(l => !l.trim().startsWith('///') && !l.trim().startsWith('//')).join('\n');
}

function nameOf(block) {
  const d = declOf(block);
  let m = d.match(/(?:class|struct|record)\s+(\w+)/);
  if (m) return m[1];
  m = d.match(/(?:static\s+)?(?:async\s+)?[\w<>\[\],?]+\s+(\w+)\s*\(/);
  if (m) return m[1];
  return '';
}

function isNested(block) {
  return /^\s*(?:private|internal|public|protected)?\s*(?:sealed\s+)?(?:class|struct|record)\s+\w+/.test(declOf(block));
}

const { bodyStart, bodyEnd } = findOuterBody();
const body = lines.slice(bodyStart, bodyEnd);
const blocks = extractBlocks(body);
const methods = blocks.filter(b => !isNested(b));
const nested = blocks.filter(b => isNested(b));
const others = blocks.filter(b => !isNested(b) && !methods.includes(b));
methods.sort((a, b) => {
  const aPublic = /public/.test(declOf(a)) ? 0 : 1;
  const bPublic = /public/.test(declOf(b)) ? 0 : 1;
  if (aPublic !== bPublic) return aPublic - bPublic;
  return nameOf(a).localeCompare(nameOf(b), undefined, { sensitivity: 'base' }) || nameOf(a).localeCompare(nameOf(b));
});
nested.sort((a, b) => nameOf(a).localeCompare(nameOf(b), undefined, { sensitivity: 'base' }) || nameOf(a).localeCompare(nameOf(b)));
const ordered = [...others, ...methods, ...nested];
const newBody = [];
ordered.forEach((b, idx) => {
  if (idx > 0) newBody.push('');
  newBody.push(...b.lines);
});
lines.splice(bodyStart, body.length, ...newBody);
fs.writeFileSync(path, lines.join('\n'));
console.log('reordered', methods.length, 'methods and', nested.length, 'nested types');
console.log(ordered.map(b => nameOf(b)).join(', '));