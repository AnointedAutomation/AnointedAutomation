# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Advisory quality checks. The source snapshot contains tracked files only."""
import json
import os
from collections import Counter
from pathlib import Path
import subprocess

root = Path.cwd()
tools = Path(__file__).resolve().parent
sources = [p for p in root.rglob('*') if p.is_file() and not p.is_symlink()]
counts = Counter()
report = (tools / 'quality.tsv').open('w', encoding='utf-8')
report.write('Path\tLine\tMetric\tFinding\n')

def escape(value):
    return str(value).replace('%', '%25').replace('\r', '%0D').replace('\n', '%0A')

def warn(path, line, metric, message):
    counts[metric] += 1
    location = escape(path).replace(',', '%2C').replace(':', '%3A')
    print(f'::warning file={location},line={int(line)},title={metric}::{escape(message)}')
    report.write(f'{path}\t{line}\t{metric}\t{message}\n')

def diagnostics(lines):
    for row in lines.splitlines():
        path, line, rule, message = row.split('\t', 3)
        metric = {'CA1502': 'Cyclomatic', 'complexity': 'Cyclomatic',
                  'S3776': 'Cognitive', 'sonar/cognitive-complexity': 'Cognitive',
                  'AA0020': 'Cognitive', 'AA0021': 'Nesting', 'AA0022': 'Length',
                  'Parameters': 'Parameters', 'max-params': 'Parameters', 'Scan': 'Scan'}[rule]
        warn(path, line, metric, f'{rule} - {message}')

def files(extensions):
    return sorted(str(p.relative_to(root)) for p in sources if p.suffix.lower() in extensions.split())

def files(extensions):
    return sorted(str(p.relative_to(root)) for p in sources if p.suffix.lower() in extensions.split())

web = files('.js .jsx .mjs .cjs .ts .tsx .html .htm')
if web:
    (tools / 'web.json').write_text(json.dumps(web))
    diagnostics(subprocess.check_output(['node', tools / 'web.mjs'], text=True))

cs = files('.cs')
if cs:
    (tools / 'cs.list').write_text('\n'.join(cs))
    subprocess.run(['dotnet', 'run', '--project', 'audit.csproj', '--', root], cwd=tools, check=True)
    diagnostics((tools / 'cs.tsv').read_text())

other = files('.cpp .cc .cxx .c .h .hpp .py .swift .kt .php .java')
for source in lizard.analyze_files(other, exts=lizard.get_extensions(['cognitive'])):
    for fn in source.function_list:
        for metric, value, limit in [('Cyclomatic', fn.cyclomatic_complexity, 10),
                                      ('Cognitive', fn.cognitive_complexity, 15),
                                      ('Parameters', fn.parameter_count, 7)]:
            if value > limit:
                warn(source.filename, fn.start_line, metric, f'{fn.name} - {value} (limit {limit})')

subprocess.run([tools / 'node_modules/.bin/jscpd', '.', '--min-lines', '5', '--min-tokens', '50',
                '--reporters', 'json', '--silent', '--output', tools / 'pairs'], check=True)
pairs = json.loads((tools / 'pairs/jscpd-report.json').read_text())
for pair in pairs['duplicates']:
    first, second = pair['firstFile'], pair['secondFile']
    warn(first['name'], first['start'], 'Duplication',
         f"{pair['lines']} lines, {pair['tokens']} tokens also at {second['name']}:{second['start']}")

report.close()
summary = ['## Code quality warnings', '', '| Metric | Threshold | Findings |', '|---|---|---:|']
for metric, threshold in [('Cyclomatic', '> 10'), ('Cognitive', '> 15'),
                           ('Parameters', '> 7'), ('Duplication', '5 lines and 50 tokens')]:
    summary.append(f'| {metric} | {threshold} | {counts[metric]} |')
summary.extend(['', 'Full list in the quality-report artifact. GitHub limits inline annotations.',
                'Includes tests. C# uses source analysis without project builds or generators.',
                'ESLint and SonarJS cover web code. Lizard covers other supported languages.'])
if counts['Scan']:
    summary.append(f'**Incomplete scan** - {counts['Scan']} parser warnings. See the report.')
with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as stream:
    print('\n'.join(summary), file=stream)
print('\n'.join(summary))
