# wspolne: odczyt i zapis arkusza oraz animacji z pets/*.xml
import re, base64, io
from PIL import Image
def load(p):
    s = open('pets/%s.xml' % p, encoding='utf-8').read()
    png = Image.open(io.BytesIO(base64.b64decode(re.search(r'<png>(.*?)</png>', s, re.S).group(1).strip()))).convert('RGBA')
    an = {}
    for m in re.finditer(r'<animation id="\d+">\s*<name>([^<]+)</name>.*?<sequence[^>]*>(.*?)</sequence>', s, re.S):
        an[m.group(1)] = [int(v) for v in re.findall(r'<frame>(\d+)</frame>', m.group(2))]
    return s, png, an
def cell(png, f): return png.crop((f % 8 * 88, f // 8 * 101, f % 8 * 88 + 88, f // 8 * 101 + 101))
def put(png, f, c): png.paste(c, (f % 8 * 88, f // 8 * 101))
def bb(c): return c.split()[3].point(lambda v: 255 if v > 100 else 0).getbbox()
def save(p, s, png):
    b = io.BytesIO(); png.save(b, 'PNG', optimize=True)
    enc = base64.b64encode(b.getvalue()).decode('ascii')
    m = re.search(r'(<png>)(.*?)(</png>)', s, re.S)
    s = s[:m.start(2)] + enc + s[m.end(2):]
    open('pets/%s.xml' % p, 'w', encoding='utf-8', newline='').write(s)
