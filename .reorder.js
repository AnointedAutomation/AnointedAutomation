const fs=require('fs');
const file=process.argv[2];
const src=fs.readFileSync(file,'utf8');
const lines=src.split('\n');

function access(line){
  const t=line.trim();
  if(/\bpublic\b/.test(t)) return {rank:0,key:'public'};
  if(/\bprotected internal\b/.test(t)) return {rank:1,key:'protected internal'};
  if(/\bprotected\b/.test(t)) return {rank:2,key:'protected'};
  if(/\bprivate protected\b/.test(t)) return {rank:3,key:'private protected'};
  if(/\binternal\b/.test(t)) return {rank:4,key:'internal'};
  if(/\bprivate\b/.test(t)) return {rank:5,key:'private'};
  return {rank:5,key:'private'};
}

function classify(chunk){
  const decl=chunk.find(l=>l.trim() && !l.trim().startsWith('//') && !l.trim().startsWith('['));
  const t=decl.trim();
  if(/^(public|private|internal|protected)?\s*(static\s+|sealed\s+|abstract\s+|partial\s+)*(class|struct|interface|record|enum)\b/.test(t)) return 'Nested';
  if(/\bconst\b/.test(t) && !t.includes('(')) return 'Constant';
  if(/\bstatic\s+readonly\b/.test(t) && !t.includes('(')) return 'StaticReadonly';
  if(/\bstatic\b/.test(t) && !t.includes('(')) return 'Static';
  if(/\breadonly\b/.test(t) && !t.includes('(')) return 'Readonly';
  if(/^(public|private|internal|protected)\s+[A-Z]\w*\s*\(/.test(t) && !/\s(class|struct|record|interface)\s/.test(t)) return 'Constructor';
  if(/\{\s*(get|set|init)\b/.test(chunk.join('\n')) || (t.includes('=>') && (t.indexOf('=>') < t.indexOf('(') || t.indexOf('(') < 0))) return 'Property';
  if(/\bevent\b/.test(t)) return 'Event';
  if(t.includes('(')) return 'Method';
  return 'Field';
}

function nameOf(chunk,kind){
  const decl=chunk.find(l=>l.trim() && !l.trim().startsWith('//') && !l.trim().startsWith('['));
  const t=decl.trim();
  if(kind==='Constructor'){
    const m=t.match(/([A-Z]\w*)\s*\(/); return m?m[1]:'';
  }
  if(kind==='Property'||kind==='Event'){
    const beforeBrace=t.split('{')[0].split('=>')[0].trim();
    const toks=beforeBrace.split(/\s+/);
    let name=toks[toks.length-1];
    if(name.includes('<')) name=name.split('<')[0];
    return name.replace(/[;{}]/g,'');
  }
  if(kind==='Method'){
    const beforeParen=t.split('(')[0].trim();
    const m=beforeParen.match(/([A-Za-z_]\w*)\s*(?:<[^>]*>)?$/);
    return m?m[1]:beforeParen;
  }
  const before=t.split('=')[0].replace(/;$/,'').trim();
  const toks=before.split(/\s+/);
  let name=toks[toks.length-1];
  if(name.includes('<')) name=name.split('<')[0];
  return name;
}

function arity(chunk){
  const decl=chunk.find(l=>l.trim() && !l.trim().startsWith('//') && !l.trim().startsWith('['));
  const idx=decl.indexOf('(');
  if(idx<0) return 0;
  let depth=0,count=0,seen=false;
  for(let i=idx+1;i<decl.length;i++){
    const c=decl[i];
    if(c==='(') depth++;
    else if(c===')'){ if(depth===0){ break;} depth--; }
    else if(c===','&&depth===0) count++;
    if(!/\s/.test(c)) seen=true;
  }
  return seen?count+1:0;
}

function reorderClass(name){
  const startIdx=lines.findIndex(l=>new RegExp('(class|struct|interface)\\s+'+name+'\\b').test(l));
  if(startIdx<0) throw new Error('class not found '+name);
  let i=startIdx;
  while(i<lines.length && lines[i].trim()!=='{') i++;
  const bodyOpen=i;
  let depth=0, bodyClose=-1;
  for(let j=bodyOpen;j<lines.length;j++){
    const code=lines[j].replace(/\/\/.*$/,'');
    for(const ch of code){
      if(ch==='{') depth++;
      else if(ch==='}') { depth--; if(depth===0){ bodyClose=j; break; } }
    }
    if(bodyClose>=0) break;
  }
  if(bodyClose<0) throw new Error('no close '+name);
  const body=lines.slice(bodyOpen+1,bodyClose);
  let members=[], cur=[], depthB=0;
  let inMember=false;
  let memberHadBrace=false;
  for(let k=0;k<body.length;k++){
    const line=body[k];
    const trimmed=line.trim();
    if(!inMember){
      if(trimmed==='' || trimmed.startsWith('///') || trimmed.startsWith('//') || trimmed.startsWith('[')){
        if(cur.length || trimmed!=='') cur.push(line);
        continue;
      }
      inMember=true;
    }
    let started=false;
    const code=line.replace(/\/\/.*$/,'');
    for(const ch of code){
      if(ch==='{'){depthB++; started=true; memberHadBrace=true;}
      else if(ch==='}') depthB--;
    }
    cur.push(line);
    let complete=false;
    if(depthB===0 && (memberHadBrace || line.trim().endsWith(';'))){
      complete=true;
    }
    if(complete){
      members.push(cur);
      cur=[]; inMember=false; memberHadBrace=false;
    }
  }
  if(cur.length){
    if(cur.some(l=>l.trim() && !l.trim().startsWith('//'))) members.push(cur);
  }
  members=members.map(m=>{
    while(m.length&&!m[0].trim()) m.shift();
    while(m.length&&!m[m.length-1].trim()) m.pop();
    return m;
  }).filter(m=>m.length);
  const sections=['Constant','StaticReadonly','Static','Readonly','Field','Constructor','Property','Event','Method','Nested'];
  const enriched=members.map((m,idx)=>{
    const kind=classify(m);
    const acc=access(m.find(l=>l.trim() && !l.trim().startsWith('//') && !l.trim().startsWith('[')));
    const name=nameOf(m,kind);
    const ar=kind==='Constructor'?arity(m):0;
    return {m,kind,acc,name,ar,idx};
  });
  if(process.env.DEBUG===name) console.log(enriched.map(e=>({kind:e.kind,acc:e.acc.key,name:e.name,first:e.m[0].trim(),decl:e.m.find(l=>l.trim()&&!l.trim().startsWith("///"))})));
  enriched.sort((a,b)=>{
    let d=sections.indexOf(a.kind)-sections.indexOf(b.kind); if(d) return d;
    if(a.acc.rank!==b.acc.rank) return a.acc.rank-b.acc.rank;
    const na=a.name.toLowerCase(), nb=b.name.toLowerCase();
    if(na<nb) return -1; if(na>nb) return 1;
    if(a.name!==b.name) return a.name<b.name?-1:1;
    if(a.kind==='Constructor' && a.ar!==b.ar) return a.ar-b.ar;
    return a.idx-b.idx;
  });
  const out=[];
  for(const e of enriched){ out.push(...e.m); out.push(''); }
  while(out.length&&out[out.length-1]==='') out.pop();
  const newLines=[...lines.slice(0,bodyOpen+1), ...out, ...lines.slice(bodyClose)];
  lines.length=0; lines.push(...newLines);
}

const typeNames=[];
const re=/(?:public|internal|private)?\s*(?:sealed\s+|static\s+|abstract\s+|partial\s+)*(?:class|struct|interface)\s+([A-Za-z_]\w*)/g;
for(let i=0;i<lines.length;i++){
  if(lines[i].includes('///')) continue;
  let m; re.lastIndex=0;
  while((m=re.exec(lines[i]))){
    if(/^    \S/.test(lines[i])) typeNames.push(m[1]);
  }
}
const seen=new Set();
for(const n of typeNames){ if(seen.has(n))continue; seen.add(n); reorderClass(n); }
fs.writeFileSync(file,lines.join('\n'));
console.log('reordered',file,[...seen].join(','));
