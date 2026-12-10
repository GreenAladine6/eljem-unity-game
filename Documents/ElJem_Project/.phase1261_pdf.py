import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path('.phase1261_python').resolve()))
import pymupdf as pdf

sources = (('.phase1261_archaeo.pdf', 'paper'), ('Phase12_5_AFRICA10_INP_original.pdf', 'africa'))
for path, tag in sources:
    doc = pdf.open(path)
    print(tag, len(doc))
    for i, page in enumerate(doc):
        txt = page.get_text()
        if tag == 'paper' and re.search(r'El[ -]Jem|Thysdrus', txt, re.I):
            hits = [line.strip()[:130] for line in txt.splitlines() if re.search(r'Fig.|SE|azimuth|collapse|ahead|vault|south', line, re.I)]
            if hits:
                print(i, ' | '.join(hits[:11]))
            if i < 20:
                page.get_pixmap(matrix=pdf.Matrix(1.30, 1.30), alpha=False).save(f'.phase1261_{tag}_{i}.png')
        if tag == 'africa' and 328 <= i <= 333:
            print(i, re.findall(r'Fig\.\s*\d+[^\n]*',txt)[:8])
            page.get_pixmap(matrix=pdf.Matrix(1.25, 1.25), alpha=False).save(f'.phase1261_{tag}_{i}.png')
