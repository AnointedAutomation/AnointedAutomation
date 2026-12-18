# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Exercise the installed reporter against disposable functions before scanning the checkout."""
import os
from pathlib import Path
import subprocess
import sys

tools = Path(sys.argv[1])
sample = Path('probe,100%.js')
with sample.open('w') as script:
    for decisions in (9, 10, 15, 16):
        args = 'a,b,c,d,e,f,g,h' if decisions == 16 else 'a,b,c,d,e,f,g'
        print(f'function check{decisions}({args}) {{', file=script)
        for n in range(decisions):
            print(f'  if (a > {n}) a--;', file=script)
        print('}', file=script)

summary = tools / 'probe.md'
output = subprocess.check_output(
    [sys.executable, tools / 'report.py'], text=True,
    env=dict(os.environ, GITHUB_STEP_SUMMARY=str(summary)))
if 'file=probe%2C100%25.js,' not in output:
    raise RuntimeError('Warning location was not escaped')
for metric, limit, count in [('Cyclomatic', 10, 3), ('Cognitive', 15, 1), ('Parameters', 7, 1)]:
    if output.count(f'title={metric}::') != count or f'| {metric} | > {limit} | {count} |' not in summary.read_text():
        raise RuntimeError(f'Unexpected warnings or summary for {metric}')
