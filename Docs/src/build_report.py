"""REPORT.md -> Docs/src/report.html. Run from the repo root: python Docs/src/build_report.py
Then print to PDF: msedge --headless=new --no-pdf-header-footer --print-to-pdf=Submission/PickpoketVR_Project_Report.pdf Docs/src/report.html"""
import re, sys, markdown

src = open('REPORT.md', encoding='utf-8').read()

# python-markdown needs (a) a blank line before a list and (b) 4-space indents for nesting;
# GitHub needs neither, so adapt the source here instead of in REPORT.md.
item = re.compile(r'^(\s*)([-*]|\d+\.)\s')
out, in_code = [], False
for line in src.split('\n'):
    if line.startswith('```'):
        in_code = not in_code
    if not in_code:
        m = item.match(line)
        if m:
            ind = len(m.group(1))
            if 0 < ind < 4:
                line = '    ' + line.lstrip()
            prev = out[-1] if out else ''
            if prev.strip() and not item.match(prev) and not prev.startswith('    ') and not prev.startswith('>'):
                out.append('')
        elif line.startswith('  ') and not line.startswith('    ') and out and line.strip():
            line = '    ' + line.lstrip()   # continuation paragraph inside a list item
    out.append(line)
src = '\n'.join(out)

html = markdown.markdown(src, extensions=['tables', 'fenced_code', 'sane_lists'])
# images live in Docs/images; the HTML sits in Docs/src
html = html.replace('src="Docs/images/', 'src="../images/')
# wrap standalone images as figures with their alt text as caption
html = re.sub(r'<p><img alt="([^"]*)" src="([^"]+)" ?/?></p>',
              r'<figure><img alt="\1" src="\2"><figcaption>\1</figcaption></figure>', html)
# page breaks before the main numbered sections (h2), except the first
parts = html.split('<h2>')
html = parts[0] + ''.join(('<h2 class="pb">' if i > 0 else '<h2>') + p for i, p in enumerate(parts[1:]))
# bare URLs in table cells -> links
html = re.sub(r'(?<![">])(https?://[^\s<]+)', r'<a href="\1">\1</a>', html)

css = """
@page { size: A4; margin: 16mm 16mm 16mm 16mm; }
:root { --ink:#1d1f23; --muted:#5b616b; --rule:#d9dce1; --soft:#f4f5f7; --accent:#8f560c; }
* { box-sizing: border-box; }
html { font-size: 9.6pt; }
body { font-family: "Segoe UI", "Helvetica Neue", Arial, sans-serif; color: var(--ink); line-height: 1.5; margin: 0; }
h1, h2, h3, h4 { font-family: Georgia, "Times New Roman", serif; font-weight: 600; line-height: 1.2; margin: 0; break-after: avoid; }
h1 { font-size: 26pt; margin-bottom: 2mm; }
h2 { font-size: 16pt; margin: 0 0 4mm; padding-bottom: 2mm; border-bottom: 1.5px solid var(--ink); }
h2.pb { break-before: page; }
h3 { font-size: 12.5pt; margin: 6mm 0 2mm; }
h4 { font-size: 10.5pt; margin: 5mm 0 2mm; font-family: "Segoe UI", Arial, sans-serif; font-weight: 700; color: var(--accent); }
p { margin: 0 0 2.6mm; }
ul, ol { margin: 0 0 3mm; padding-left: 5.5mm; }
li { margin-bottom: 1.1mm; }
a { color: #2f5f9e; text-decoration: none; word-break: break-all; }
code { font-family: Consolas, "Cascadia Mono", monospace; font-size: 8.6pt; background: var(--soft); padding: 0 1mm; border-radius: 2px; }
pre { font-family: Consolas, monospace; font-size: 8.1pt; background: var(--soft); padding: 3mm; border-radius: 3px; margin: 0 0 3mm; white-space: pre-wrap; overflow-wrap: anywhere; line-height: 1.35; break-inside: avoid; overflow: hidden; }
pre code { background: none; padding: 0; font-size: inherit; }
table { width: 100%; border-collapse: collapse; margin: 1mm 0 4mm; font-size: 8.8pt; }
th, td { text-align: left; vertical-align: top; padding: 1.4mm 2mm; border-bottom: 1px solid var(--rule); }
th { background: var(--soft); font-weight: 600; border-bottom: 1.5px solid #b9bdc4; }
tr { break-inside: avoid; }
blockquote { margin: 0 0 4mm; border-left: 3px solid var(--accent); background: #faf6ef; padding: 2.5mm 3.5mm; }
blockquote p:last-child { margin: 0; }
figure { margin: 2mm 0 5mm; break-inside: avoid; }
figure img { width: 100%; max-height: 105mm; object-fit: contain; border-radius: 3px; display: block; background: #15171c; }
figcaption { font-size: 8.4pt; color: var(--muted); margin-top: 1.2mm; }
hr { display: none; }
strong { font-weight: 650; }
"""
out = f"""<!doctype html><html lang="en"><head><meta charset="utf-8">
<title>PickpoketVR — Project Report</title><style>{css}</style></head><body>{html}</body></html>"""
open('Docs/src/report.html', 'w', encoding='utf-8').write(out)
print('ok', len(out))
