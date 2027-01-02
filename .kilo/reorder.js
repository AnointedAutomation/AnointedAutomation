const fs = require('fs');
const path = '/tmp/foundation_flow.cs';
let text = fs.readFileSync(path, 'utf8');
let lines = text.split('\n');

function findClassBody(className) {
  let start = -1;
  for (let i = 0; i < lines.length; i++) {
    if (new RegExp('\\bclass\\s+' + className + '\\b').test(lines[i])) { start = i; break; }
  }
  if (start < 0) throw new Error('class not found: ' + className);
  let brace = -1;
  for (let j = start; j < lines.length; j++) {
    if (lines[j].includes('{')) { brace = j; break; }
  }
  let depth = 0, bodyStart = -1, bodyEnd = -1;
  for (let j = brace; j < lines.length; j++) {
    depth += (lines[j].match(/\{/g) || []).length - (lines[j].match(/\}/g) || []).length;
    if (bodyStart === -1 && depth > 0) bodyStart = j + 1;
    if (depth === 0 && j > brace) { bodyEnd = j; break; }
  }
  return { bodyStart, bodyEnd };
}

function isMemberStart(line, indent) {
  const re = new RegExp('^' + indent + ' +(private|internal|public|protected|static|sealed|partial|readonly|const|volatile)\\b');
  return re.test(line);
}

function extractMembers(bodyLines, indent) {
  const blocks = [];
  let i = 0;
  const n = bodyLines.length;
  while (i < n) {
    const line = bodyLines[i];
    if (!isMemberStart(line, indent)) { i++; continue; }
    let start = i;
    while (start > 0) {
      const prev = bodyLines[start - 1];
      if (prev.startsWith(indent + ' ///') || prev.startsWith(indent + ' //')) start--;
      else break;
    }
    let b = -1;
    for (let k = i; k < Math.min(i + 6, n); k++) {
      if (bodyLines[k].includes('{')) { b = k; break; }
    }
    let end;
    if (b === -1) {
      let j = i;
      while (j < n && !bodyLines[j].includes(';') && !bodyLines[j].includes('{')) j++;
      end = Math.max(j + 1, i + 1);
      blocks.push({ start, end, lines: bodyLines.slice(start, end) });
      i = end;
      continue;
    }
    let depth = 0, e = -1;
    for (let k = b; k < n; k++) {
      depth += (bodyLines[k].match(/\{/g) || []).length - (bodyLines[k].match(/\}/g) || []).length;
      if (depth === 0 && k >= b) { e = k + 1; break; }
    }
    if (e === -1) e = n;
    blocks.push({ start, end: e, lines: bodyLines.slice(start, e) });
    i = e;
  }
  return blocks;
}

function declText(block) {
  const brace = block.lines.findIndex(l => l.includes('{'));
  const end = brace === -1 ? block.lines.length : brace;
  return block.lines.slice(0, end).filter(l => !l.trim().startsWith('///') && !l.trim().startsWith('//')).join('\n');
}

function classify(block) {
  const d = declText(block);
  if (/\bclass\s+\w+/.test(d) && !d.includes('{')) return 'nested';
  if (!d.includes('{')) {
    if (d.includes(';')) {
      if (/\b(?:get|set)\b/.test(d)) return 'property';
      return 'field';
    }
  }
  if (/\b(get|set)\b/.test(d) && !d.includes('(')) return 'property';
  const m = d.match(/(?:class|struct|record)\s+(\w+)/);
  const ctorName = m ? m[1] : null;
  if (ctorName) {
    const ctorCall = new RegExp('\\b' + ctorName + '\\s*\\(');
    const withoutCtor = d.replace(ctorCall, ' ');
    if (ctorCall.test(d) && !/\b[\w<>\[\],?]+\s+\w+\s*\(/.test(withoutCtor)) return 'constructor';
  }
  if (d.includes('(')) return 'method';
  return 'other';
}

function nameOf(block) {
  const d = declText(block);
  let m = d.match(/(?:class|struct|record)\s+(\w+)/);
  if (m) return m[1];
  m = d.match(/(?:static\s+)?(?:async\s+)?[\w<>\[\],?]+\s+(\w+)\s*\(/);
  if (m) return m[1];
  m = d.match(/(?:public|private|protected|internal)?\s*(?:static\s+)?[\w<>\[\],?]+\s+(\w+)\s*;/);
  if (m) return m[1];
  return '';
}

function accessOf(block) {
  const d = declText(block);
  if (/\bpublic\b/.test(d)) return 0;
  if (/\bprotected\s+internal\b/.test(d)) return 1;
  if (/\bprotected\b/.test(d)) return 2;
  if (/\binternal\b/.test(d)) return 4;
  if (/\bprivate\b/.test(d)) return 5;
  return 5;
}

function fieldKind(block) {
  const d = declText(block);
  if (/\bconst\b/.test(d)) return 0;
  if (/\bstatic\b/.test(d) && /\breadonly\b/.test(d)) return 1;
  if (/\bstatic\b/.test(d)) return 2;
  if (/\breadonly\b/.test(d)) return 3;
  return 4;
}

function reorderMembers(blocks) {
  const groups = { field: [], constructor: [], property: [], event: [], method: [], nested: [], other: [] };
  for (const b of blocks) {
    const type = classify(b);
    if (type === 'field') groups.field.push(b);
    else if (type === 'constructor') groups.constructor.push(b);
    else if (type === 'property') groups.property.push(b);
    else if (type === 'event') groups.event.push(b);
    else if (type === 'method') groups.method.push(b);
    else if (type === 'nested') groups.nested.push(b);
    else groups.other.push(b);
  }
  const sortFields = (a, b) => {
    const ka = fieldKind(a), kb = fieldKind(b);
    if (ka !== kb) return ka - kb;
    return nameOf(a).localeCompare(nameOf(b), undefined, { sensitivity: 'base' }) || nameOf(a).localeCompare(nameOf(b));
  };
  groups.field.sort(sortFields);
  groups.constructor.sort((a, b) => {
    const pa = (declText(a).match(/\(([^)]*)\)/)?.[1] || '').split(',').filter(x => x.trim()).length;
    const pb = (declText(b).match(/\(([^)]*)\)/)?.[1] || '').split(',').filter(x => x.trim()).length;
    return pa - pb;
  });
  const sortAccess = (arr) => arr.sort((a, b) => accessOf(a) - accessOf(b) || nameOf(a).localeCompare(nameOf(b), undefined, { sensitivity: 'base' }) || nameOf(a).localeCompare(nameOf(b)));
  sortAccess(groups.property);
  sortAccess(groups.method);
  groups.nested.sort((a, b) => nameOf(a).localeCompare(nameOf(b), undefined, { sensitivity: 'base' }) || nameOf(a).localeCompare(nameOf(b)));
  return [...groups.field, ...groups.constructor, ...groups.property, ...groups.event, ...groups.method, ...groups.nested, ...groups.other];
}

let { bodyStart, bodyEnd } = findClassBody('OwnershipFlowAnalysis');
let body = lines.slice(bodyStart, bodyEnd);
let blocks = extractMembers(body, '        ');
let ordered = reorderMembers(blocks);
let newBody = [];
for (const b of ordered) newBody.push(...b.lines);
lines.splice(bodyStart, body.length, ...newBody);

for (const cls of ['StateBuilder', 'AnalysisContext']) {
  ({ bodyStart, bodyEnd } = findClassBody(cls));
  body = lines.slice(bodyStart, bodyEnd);
  blocks = extractMembers(body, '            ');
  ordered = reorderMembers(blocks);
  newBody = [];
  for (const b of ordered) newBody.push(...b.lines);
  lines.splice(bodyStart, body.length, ...newBody);
}

fs.writeFileSync(path, lines.join('\n'));
console.log('done');