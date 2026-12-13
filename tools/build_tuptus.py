"""Buduje pets/tuptus.xml (format eSheep animations.xml) z arkusza Tuptusia.

Uzycie:  python tools/build_tuptus.py <spritesheet-extended.png> <wyjscie.xml> [tuptus|rudka|mruczek]

Profile "rudka" i "mruczek": ten sam uklad atlasu, ale rzedy 9-10 to dance i kick-left zamiast rozgladania.

Arkusz zrodlowy: 8 kolumn x 21 rzedow, klatki 192x208, tlo przezroczyste.
Rzedy: 0 idle, 1 running-right, 2 running-left, 3 waving, 4 jumping,
       5 failed, 6 waiting, 7 running (w miejscu), 8 review, 9-10 rozgladanie,
       11 leap-left, 12 sleeping, 13 curl-defense, 14 falling, 15 landing,
       16 carried, 17 greeting-left, 18 turn-left, 19 eating, 20 sniff-walk-left.
"""
import base64
import io
import sys
from xml.sax.saxutils import escape

from PIL import Image

SRC_W, SRC_H = 192, 208
COLS, ROWS = 8, 21
CROP = (8, 0, 184, 202)   # przyciecie pustych marginesow, lapki przy dolnej krawedzi
SCALE = 0.5


def frames(row, cols):
    return [row * COLS + c for c in cols]


# Grafika bazowa patrzy w lewo (rzad 2), "flip" odbija ja w prawo - jak w eSheep.
WALK = frames(2, range(8))
IDLE = frames(0, range(6))
WAVE = frames(3, range(4))
JUMP = frames(4, range(5))
DIZZY = frames(5, range(8))
WAIT = frames(6, range(6))
STOMP = frames(7, range(6))
REVIEW = frames(8, range(6))
LOOK = frames(9, range(8)) + frames(10, range(8))
LEAP = frames(11, range(6))        # program dobiera klatke do fazy lotu (wznoszenie / szczyt / opadanie)
SLEEP = frames(12, range(6))
CURL = frames(13, range(6))
FALL = frames(14, range(4))
LAND = frames(15, range(4))
CARRIED = frames(16, range(4))
GREET = frames(17, range(6))
TURN = frames(18, [2, 1, 0])        # profil -> 3/4 -> przod, potem "flip" odbija w druga strone
EAT = frames(19, range(6))
SNIFF = frames(20, range(8))

#      id  nazwa     klatki  x1  x2  y1  y2 int1 int2 repeat           action  sequence-next                                   border                gravity
ANIMS = [
    (1, "walk",   WALK,   -3, -3, 0, 0,   70,  70, "3+random/25", "none",
     [(44, 1), (20, 2), (12, 3), (6, 4), (5, 13), (4, 5), (9, 15)], [(100, 3, "vertical")], [(100, 10)]),
    (2, "idle",   IDLE,    0,  0, 0, 0,  140, 140, "2+random/30", "none",
     [(30, 1), (12, 7), (7, 8), (6, 9), (5, 5), (4, 6), (5, 13), (7, 3), (8, 2), (5, 16), (8, 17), (3, 19)], [], [(100, 10)]),
    (3, "turn",   TURN,    0,  0, 0, 0,  110, 110, "0", "flip",
     [(70, 1), (30, 2)], [], [(100, 10)]),
    (4, "run",    WALK,   -7, -7, 0, 0,   40,  40, "4+random/20", "none",
     [(60, 1), (40, 2)], [(100, 3, "vertical")], [(100, 10)]),
    (5, "wave",   WAVE,    0,  0, 0, 0,  160, 160, "3", "none",
     [(100, 2)], [], [(100, 10)]),
    (6, "jump",   JUMP,    0,  0, 0, 0,  110, 110, "0", "none",
     [(70, 2), (30, 5)], [], []),
    (7, "look",   LOOK,    0,  0, 0, 0,  110, 110, "0", "none",
     [(100, 2)], [], [(100, 10)]),
    (8, "wait",   WAIT,    0,  0, 0, 0,  160, 160, "2", "none",
     [(100, 2)], [], [(100, 10)]),
    (9, "review", REVIEW,  0,  0, 0, 0,  160, 160, "1", "none",
     [(100, 2)], [], [(100, 10)]),
    (10, "fall",  FALL,    0,  0, 2, 16,  70,  70, "60", "none",
     [(100, 10)], [(100, 11, "none")], []),
    (11, "land",  LAND,    0,  0, 0, 0,   90,  90, "0", "none",
     [(80, 2), (20, 18)], [], [(100, 10)]),
    (12, "drag",  CARRIED, 0,  0, 0, 0,  140, 140, "100", "none",
     [(100, 2)], [], []),
    (13, "stomp", STOMP,   0,  0, 0, 0,   90,  90, "2", "none",
     [(100, 2)], [], [(100, 10)]),
    (14, "leap",  LEAP,    0,  0, 0, 0,   60,  60, "0", "none",
     [(100, 2)], [], [(100, 10)]),
    (15, "sniff", SNIFF,  -2, -2, 0, 0,  100, 100, "2+random/30", "none",
     [(45, 1), (30, 2), (15, 17), (10, 15)], [(100, 3, "vertical")], [(100, 10)]),
    (16, "sleep", SLEEP,   0,  0, 0, 0,  300, 300, "12+random/6", "none",
     [(60, 2), (40, 7)], [], [(100, 10)]),
    (17, "eat",   EAT,     0,  0, 0, 0,  190, 190, "3+random/40", "none",
     [(70, 2), (30, 1)], [], [(100, 10)]),
    (18, "curl",  CURL,    0,  0, 0, 0,  120, 120, "0", "none",
     [(70, 4), (30, 2)], [], [(100, 10)]),
    (19, "greet", GREET,   0,  0, 0, 0,  150, 150, "1", "none",
     [(100, 2)], [], [(100, 10)]),
    (20, "dizzy", DIZZY,   0,  0, 0, 0,  110, 110, "1", "none",
     [(100, 2)], [], [(100, 10)]),
]

PROFILE = sys.argv[3] if len(sys.argv) > 3 else "tuptus"
HEADER = {"title": "Tuptuś", "info": "Ciekawski jeż o naturalnych ruchach, brązowych kolcach i ciemnym nosku."}
if PROFILE in ("rudka", "mruczek"):
    DANCE = frames(9, range(8))
    KICK = frames(10, range(6))
    ANIMS = [a if a[1] != "look" else (a[0], a[1], WAIT) + a[3:] for a in ANIMS]
    ANIMS += [
        (21, "dance", DANCE,   0,  0, 0, 0,  120, 120, "3", "none",
         [(100, 2)], [], [(100, 10)]),
        (22, "kick",  KICK,    0,  0, 0, 0,   70,  70, "0", "none",
         [(70, 2), (30, 4)], [], [(100, 10)]),
    ]
    HEADER = {"title": "Rudka", "info": "Ciekawska lisiczka w turkusowym szaliku. Uwielbia tańczyć i kopać piłkę."}
    if PROFILE == "mruczek":
        HEADER = {"title": "Mruczek", "info": "Puszysty kotek. Lubi drzemki, zabawę piłką i taniec."}

SPAWNS = [
    (1, 70, "random*(screenW-imageW)/100", "-imageH", 10),
    (2, 30, "screenW", "areaH-imageH", 1),
]


def build_sheet(path):
    src = Image.open(path).convert("RGBA")
    cw, ch = CROP[2] - CROP[0], CROP[3] - CROP[1]
    tw, th = round(cw * SCALE), round(ch * SCALE)
    sheet = Image.new("RGBA", (tw * COLS, th * ROWS), (0, 0, 0, 0))
    for r in range(ROWS):
        for c in range(COLS):
            cell = src.crop((c * SRC_W + CROP[0], r * SRC_H + CROP[1],
                             c * SRC_W + CROP[2], r * SRC_H + CROP[3]))
            sheet.paste(cell.resize((tw, th), Image.LANCZOS), (c * tw, r * th))
    buf = io.BytesIO()
    sheet.save(buf, "PNG", optimize=True)
    return base64.b64encode(buf.getvalue()).decode("ascii"), sheet.size


def anim_xml(a):
    (aid, name, frs, x1, x2, y1, y2, i1, i2, rep, action, seq, border, grav) = a
    out = [f'    <animation id="{aid}">', f"      <name>{name}</name>"]
    for tag, x, y, i in (("start", x1, y1, i1), ("end", x2, y2, i2)):
        out += [f"      <{tag}>", f"        <x>{x}</x>", f"        <y>{y}</y>",
                "        <offsety>0</offsety>", "        <opacity>1</opacity>",
                f"        <interval>{i}</interval>", f"      </{tag}>"]
    out.append(f'      <sequence repeatfrom="0" repeat="{rep}">')
    out += [f"        <frame>{f}</frame>" for f in frs]
    out.append(f"        <action>{action}</action>")
    out += [f'        <next probability="{p}" only="none">{n}</next>' for p, n in seq]
    out.append("      </sequence>")
    if border:
        out.append("      <border>")
        out += [f'        <next probability="{p}" only="{o}">{n}</next>' for p, n, o in border]
        out.append("      </border>")
    if grav:
        out.append("      <gravity>")
        out += [f'        <next probability="{p}" only="none">{n}</next>' for p, n in grav]
        out.append("      </gravity>")
    out.append("    </animation>")
    return "\n".join(out)


def main():
    png, size = build_sheet(sys.argv[1])
    spawns = "\n".join(
        f'    <spawn id="{i}" probability="{p}">\n      <x>{x}</x>\n      <y>{y}</y>\n      <next>{n}</next>\n    </spawn>'
        for i, p, x, y, n in SPAWNS)
    xml = f"""<?xml version="1.0" encoding="utf-8"?>
<animations xmlns="https://esheep.petrucci.ch/">
  <header>
    <author>Wiktor</author>
    <title>{HEADER["title"]}</title>
    <petname>{HEADER["title"]}</petname>
    <version>1.1</version>
    <info>{escape(HEADER["info"])}</info>
    <application>1</application>
    <icon></icon>
  </header>
  <image>
    <tilesx>{COLS}</tilesx>
    <tilesy>{ROWS}</tilesy>
    <skins>1</skins>
    <png><![CDATA[{png}]]></png>
    <transparency></transparency>
  </image>
  <spawns>
{spawns}
  </spawns>
  <animations>
{chr(10).join(anim_xml(a) for a in ANIMS)}
  </animations>
  <childs>
  </childs>
</animations>
"""
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        f.write(xml)
    print("sheet", size, "xml bytes", len(xml))


if __name__ == "__main__":
    main()
