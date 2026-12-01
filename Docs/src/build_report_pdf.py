"""Build the submission PDF of the project report.

    python Docs/src/build_report_pdf.py        (run from the repo root; needs: markdown, pymupdf, Microsoft Edge)

REPORT.md -> Docs/src/report.html (body) -> headless Edge -> body PDF
then a cover page + table of contents with real page numbers are added in front,
page numbers are stamped, the TOC is made clickable and PDF bookmarks are set.
Output: Submission/PickpoketVR_Project_Report.pdf
"""
import os, re, subprocess, html as H
import pymupdf

# ---- fill these in -------------------------------------------------------------------------
COURSE = ""        # course name; leave empty to leave it off the cover
TEAM = ["Varun Ventrapragada (team lead)", "CJ Pranav", "Parthiv Cheeti", "Gowtham Killi", "Vineela", "G Sai Siddharth"]
VIDEO = "https://youtu.be/lrvEiKaKjJE"          # YouTube link; leave empty to print "link to be added"
DATE = "December 2026"
REPO = "https://github.com/varunventra/PickpoketVR"
# --------------------------------------------------------------------------------------------

EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
ROOT = os.getcwd()
SRC = os.path.join(ROOT, "Docs", "src")
OUT = os.path.join(ROOT, "Submission", "PickpoketVR_Project_Report.pdf")
TMP_BODY, TMP_FRONT = os.path.join(SRC, "_body.pdf"), os.path.join(SRC, "_front.pdf")
FRONT_HTML = os.path.join(SRC, "_front.html")


def edge_pdf(html_path, pdf_path):
    url = "file:///" + html_path.replace("\\", "/")
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                    "--virtual-time-budget=5000", f"--print-to-pdf={pdf_path}", url],
                   check=True, capture_output=True)


# 1. body: the existing REPORT.md -> report.html converter, minus the title block (the cover carries it)
exec(open(os.path.join(SRC, "build_report.py"), encoding="utf-8").read().replace(
    "src = open('REPORT.md', encoding='utf-8').read()",
    "src = open('REPORT.md', encoding='utf-8').read()\n"
    "src = src[src.index('**How to read this report**'):]"))
edge_pdf(os.path.join(SRC, "report.html"), TMP_BODY)
body = pymupdf.open(TMP_BODY)

# 2. headings (## / ### / #### Step) and the body page each one starts on
md = open("REPORT.md", encoding="utf-8").read()
md = md[md.index("**How to read this report**"):]
md = re.sub(r"```.*?```", "", md, flags=re.S)
heads = []
for m in re.finditer(r"^(#{2,4}) (.+)$", md, flags=re.M):
    level, text = len(m.group(1)), m.group(2)
    if level == 4 and not text.startswith("Step"):
        continue
    text = re.sub(r"\s*\(`.*$", "", text)             # drop "(`ScriptA`, `ScriptB`)" lists
    text = re.sub(r"[*`]", "", text).strip()
    heads.append([level, text, None])

norm = lambda s: re.sub(r"\s+", " ", s).replace("\u00a0", " ")
page_text = [norm(p.get_text()) for p in body]
cursor = 0
for h in heads:
    key = norm(h[1])[:28]
    for p in range(cursor, len(body)):
        if key in page_text[p]:
            h[2] = cursor = p
            break
    else:
        raise SystemExit(f"heading not found in PDF: {h[1]}")


# 3. front matter: cover + table of contents; re-render until its page count is stable
def front_html(offset):
    rows = []
    for level, text, p in heads:
        rows.append(f'<div class="t l{level}"><span class="n">{H.escape(text)}</span>'
                    f'<span class="d"></span><span class="p">{p + offset + 1}</span></div>')
    team = "".join(f"<li>{H.escape(t)}</li>" for t in TEAM)
    video = (f'<a href="{VIDEO}">{H.escape(VIDEO)}</a>' if VIDEO else "<em>link to be added</em>")
    return f"""<!doctype html><html><head><meta charset="utf-8"><style>
@page {{ size: A4; margin: 16mm; }}
@page cover {{ margin: 0; }}
* {{ box-sizing: border-box; }}
body {{ margin: 0; font-family: "Segoe UI", Arial, sans-serif; color: #1d1f23; font-size: 9.6pt; }}
.cover {{ page: cover; height: 297mm; display: flex; flex-direction: column; background: #15171c; color: #f3efe7; break-after: page; }}
.hero {{ height: 150mm; background: url('../images/plaza_crowd.png') center/cover; }}
.band {{ height: 2.2mm; background: #e3a23b; }}
.inner {{ padding: 15mm 18mm 0; flex: 1; display: flex; flex-direction: column; }}
.kicker {{ font-size: 9pt; letter-spacing: .18em; text-transform: uppercase; color: #e3a23b; font-weight: 600; }}
h1 {{ font-family: Georgia, serif; font-size: 40pt; font-weight: 600; margin: 3mm 0 2mm; letter-spacing: -.01em; }}
.sub {{ font-size: 13pt; color: #cfc9bd; margin: 0 0 9mm; }}
.meta {{ display: grid; grid-template-columns: 30mm 1fr; row-gap: 2.6mm; font-size: 10pt; }}
.meta .k {{ color: #9a958c; }}
.meta a {{ color: #f3efe7; text-decoration: none; }}
.meta ul {{ margin: 0; padding: 0; list-style: none; columns: 2; column-gap: 8mm; }}
.meta li {{ margin-bottom: 1mm; }}
.foot {{ margin-top: auto; padding: 0 0 12mm; font-size: 8.5pt; color: #9a958c; }}
h2 {{ font-family: Georgia, serif; font-size: 18pt; font-weight: 600; margin: 0 0 5mm; padding-bottom: 2mm; border-bottom: 1.5px solid #1d1f23; }}
.t {{ display: flex; align-items: baseline; gap: 2mm; line-height: 1.32; }}
.t .d {{ flex: 1; border-bottom: 1px dotted #aab0b8; transform: translateY(-1mm); }}
.t .p {{ min-width: 7mm; text-align: right; font-variant-numeric: tabular-nums; }}
.l2 {{ font-weight: 650; font-size: 10pt; margin-top: 2.6mm; }}
.l3 {{ padding-left: 6mm; font-size: 9pt; }}
.l4 {{ padding-left: 12mm; font-size: 8.6pt; color: #4a4f57; }}
</style></head><body>
<section class="cover">
  <div class="hero"></div><div class="band"></div>
  <div class="inner">
    <div class="kicker">Project report · {H.escape(COURSE)}</div>
    <h1>PickpoketVR</h1>
    <p class="sub">A pickpocketing game about who you steal from.<br>
    Unity 6 · Universal Render Pipeline 17.5 · Windows · keyboard + mouse</p>
    <div class="meta">
      <div class="k">Team</div><div><ul>{team}</ul></div>
      <div class="k">GitHub</div><div><a href="{REPO}">{REPO}</a></div>
      <div class="k">Video</div><div>{video}</div>
      <div class="k">Date</div><div>{DATE}</div>
    </div>
    <div class="foot">Third-party assets and packages are listed with links in §1. The report rebuilds the project from an empty Unity project in §4.</div>
  </div>
</section>
<section><h2>Contents</h2>{''.join(rows)}</section>
</body></html>"""


offset = 2
for _ in range(3):
    open(FRONT_HTML, "w", encoding="utf-8").write(front_html(offset))
    edge_pdf(FRONT_HTML, TMP_FRONT)
    front = pymupdf.open(TMP_FRONT)
    if len(front) == offset:
        break
    offset = len(front)
    front.close()

# 4. merge, clickable TOC, bookmarks, page numbers
doc = pymupdf.open()
doc.insert_pdf(front)
doc.insert_pdf(body)
total = len(doc)

y_min, toc_page = -1, 1
for level, text, p in heads:
    target = p + offset
    placed = False
    while toc_page < offset and not placed:
        page = doc[toc_page]
        for r in page.search_for(norm(text)[:28]):
            if r.y0 > y_min:
                page.insert_link({"kind": pymupdf.LINK_GOTO, "page": target, "to": pymupdf.Point(0, 0),
                                  "from": pymupdf.Rect(40, r.y0 - 1, page.rect.width - 40, r.y1 + 1)})
                y_min, placed = r.y0, True
                break
        if not placed:
            toc_page, y_min = toc_page + 1, -1

doc.set_toc([[1, "Cover", 1], [1, "Contents", 2]] +
            [[level - 1, text, p + offset + 1] for level, text, p in heads])

for i in range(1, total):
    page = doc[i]
    w, h = page.rect.width, page.rect.height
    page.insert_text((45, h - 22), "PickpoketVR: Project Report", fontsize=7.5, fontname="helv", color=(.45, .47, .5))
    label = f"{i + 1} / {total}"
    page.insert_text((w - 45 - pymupdf.get_text_length(label, "helv", 7.5), h - 22), label,
                     fontsize=7.5, fontname="helv", color=(.45, .47, .5))

doc.set_metadata({"title": "PickpoketVR — Project Report", "subject": "Project report", "keywords": "Unity, VR, pseudo-haptics"})
front.close(); body.close()
doc.save(OUT, garbage=3, deflate=True)
for f in (TMP_BODY, TMP_FRONT, FRONT_HTML):
    os.remove(f)
print(f"wrote {OUT}: {total} pages ({offset} front + {total - offset} body), {len(heads)} TOC entries")
