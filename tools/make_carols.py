"""Proste wlasne aranzacje kolend i piosenek swiatecznych (melodie z domeny publicznej) jako pliki MIDI.

Uzycie:  python tools/make_carols.py <folder_wyjsciowy>

Kazdy utwor: melodia (pozytywka) + delikatne dzwonki oktawe wyzej + cichy podklad
(dlugi dzwiek toniki i kwinty w kazdym takcie), w niektorych dzwoneczki sanne.
Nuty zapisane jako "E4:1" = nuta E w 4. oktawie, 1 cwiercnuta; "R:1" = pauza.
"""
import os
import struct
import sys

TPQ = 480
NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi_note(n):
    pitch, octave = n[:-1], int(n[-1])
    v = NAMES[pitch[0]] + (1 if "#" in pitch else 0) - (1 if pitch.endswith("b") and len(pitch) > 1 else 0)
    return 12 * (octave + 1) + v


def parse(seq):
    out = []
    for tok in seq.split():
        n, d = tok.split(":")
        out.append((None if n == "R" else midi_note(n), float(d)))
    return out


def vlq(x):
    b = [x & 0x7F]
    x >>= 7
    while x:
        b.append((x & 0x7F) | 0x80)
        x >>= 7
    return bytes(reversed(b))


def build(song):
    events = []   # (tick, kolejnosc, bajty)
    bpm, beats_per_bar, tonic = song["bpm"], song["bar"], midi_note(song["tonic"])
    events.append((0, 0, b"\xff\x51\x03" + struct.pack(">I", int(60000000 / bpm))[1:]))
    for ch, prog in ((0, 10), (1, 8), (2, 89)):      # pozytywka, czelesta, miekki pad
        events.append((0, 0, bytes([0xC0 | ch, prog])))
    events.append((0, 0, bytes([0xB0 | 1, 7, 70])))   # glosnosc czelesty
    events.append((0, 0, bytes([0xB0 | 2, 7, 45])))   # glosnosc podkladu
    t = int(song.get("pickup", 0) * TPQ)
    start = t
    for note, dur in parse(song["melody"]):
        ln = int(dur * TPQ)
        if note is not None:
            off = max(1, ln - 30)
            events.append((t, 1, bytes([0x90, note, 96])))
            events.append((t + off, 0, bytes([0x80, note, 0])))
            events.append((t, 1, bytes([0x91, note + 12, 50])))
            events.append((t + off, 0, bytes([0x81, note + 12, 0])))
        t += ln
    end = t
    # podklad: tonika + kwinta, takt po takcie (od pierwszego pelnego taktu)
    bar = beats_per_bar * TPQ
    b = start
    while b < end:
        ln = min(bar, end - b)
        for n in (tonic - 12, tonic - 5):
            events.append((b, 1, bytes([0x92, n, 60])))
            events.append((b + ln - 10, 0, bytes([0x82, n, 0])))
        b += bar
    # dzwoneczki sanne (perkusja GM: 83 = Jingle Bell)
    if song.get("bells"):
        b = start
        while b < end:
            events.append((b, 1, bytes([0x99, 83, 55])))
            events.append((b + 60, 0, bytes([0x89, 83, 0])))
            b += TPQ // 2
    end_t = end + TPQ * 2
    events.append((end_t, 2, b"\xff\x2f\x00"))
    events.sort(key=lambda e: (e[0], e[1]))
    data, last = b"", 0
    for tick, _, ev in events:
        data += vlq(tick - last) + ev
        last = tick
    header = b"MThd" + struct.pack(">IHHH", 6, 0, 1, TPQ)
    return header + b"MTrk" + struct.pack(">I", len(data)) + data


SONGS = [
    dict(file="01 Jingle Bells.mid", bpm=150, bar=4, tonic="C4", bells=True, melody="""
        E4:1 E4:1 E4:2  E4:1 E4:1 E4:2  E4:1 G4:1 C4:1.5 D4:0.5  E4:4
        F4:1 F4:1 F4:1.5 F4:0.5  F4:1 E4:1 E4:1 E4:0.5 E4:0.5  E4:1 D4:1 D4:1 E4:1  D4:2 G4:2
        E4:1 E4:1 E4:2  E4:1 E4:1 E4:2  E4:1 G4:1 C4:1.5 D4:0.5  E4:4
        F4:1 F4:1 F4:1 F4:1  F4:1 E4:1 E4:1 E4:0.5 E4:0.5  G4:1 G4:1 F4:1 D4:1  C4:4"""),
    dict(file="02 Cicha noc.mid", bpm=96, bar=3, tonic="C4", melody="""
        G4:1.5 A4:0.5 G4:1  E4:3  G4:1.5 A4:0.5 G4:1  E4:3
        D5:2 D5:1  B4:3  C5:2 C5:1  G4:3
        A4:2 A4:1  C5:1.5 B4:0.5 A4:1  G4:1.5 A4:0.5 G4:1  E4:3
        A4:2 A4:1  C5:1.5 B4:0.5 A4:1  G4:1.5 A4:0.5 G4:1  E4:3
        D5:2 D5:1  F5:1.5 D5:0.5 B4:1  C5:3  E5:3
        C5:1 G4:1 E4:1  G4:1.5 F4:0.5 D4:1  C4:6"""),
    dict(file="03 We Wish You a Merry Christmas.mid", bpm=160, bar=3, tonic="G3", bells=True, pickup=0, melody="""
        D4:1  G4:1 G4:0.5 A4:0.5 G4:0.5 F#4:0.5  E4:1 E4:1 E4:1
        A4:1 A4:0.5 B4:0.5 A4:0.5 G4:0.5  F#4:1 D4:1 D4:1
        B4:1 B4:0.5 C5:0.5 B4:0.5 A4:0.5  G4:1 E4:1 D4:0.5 D4:0.5  E4:1 A4:1 F#4:1  G4:2"""),
    dict(file="04 Deck the Halls.mid", bpm=132, bar=4, tonic="C4", melody="""
        G4:1.5 F4:0.5 E4:1 D4:1  C4:1 D4:1 E4:1 C4:1  D4:0.5 E4:0.5 F4:0.5 D4:0.5 E4:1.5 D4:0.5  C4:1 B3:1 C4:2
        G4:1.5 F4:0.5 E4:1 D4:1  C4:1 D4:1 E4:1 C4:1  D4:0.5 E4:0.5 F4:0.5 D4:0.5 E4:1.5 D4:0.5  C4:1 B3:1 C4:2
        D4:1.5 E4:0.5 F4:1 D4:1  E4:1.5 F4:0.5 G4:1 D4:1  E4:0.5 F#4:0.5 G4:1 A4:0.5 B4:0.5 C5:1  B4:1 A4:1 G4:2
        G4:1.5 F4:0.5 E4:1 D4:1  C4:1 D4:1 E4:1 C4:1  A4:0.5 A4:0.5 A4:0.5 A4:0.5 G4:1.5 F4:0.5  E4:1 D4:1 C4:2"""),
    dict(file="05 Joy to the World.mid", bpm=110, bar=4, tonic="C4", melody="""
        C5:2 B4:1.5 A4:0.5  G4:3 F4:1  E4:2 D4:2  C4:3 G4:1
        A4:3 A4:1  B4:3 B4:1  C5:3 C5:1
        C5:1 B4:1 A4:1 G4:1  G4:1.5 F4:0.5 E4:1 C5:1  C5:1 B4:1 A4:1 G4:1  G4:1.5 F4:0.5 E4:1 E4:1
        E4:1 E4:1 E4:1 E4:0.5 F4:0.5  G4:3 F4:0.5 E4:0.5  D4:1 D4:1 D4:1 D4:0.5 E4:0.5  F4:3 E4:0.5 D4:0.5
        C4:1 C5:2 A4:1  G4:1.5 F4:0.5 E4:1 F4:1  E4:2 D4:2  C4:4"""),
    dict(file="06 Good King Wenceslas.mid", bpm=120, bar=4, tonic="G3", melody="""
        G4:1 G4:1 G4:1 A4:1  G4:1 G4:1 D4:2  E4:1 D4:1 E4:1 F#4:1  G4:2 G4:2
        G4:1 G4:1 G4:1 A4:1  G4:1 G4:1 D4:2  E4:1 D4:1 E4:1 F#4:1  G4:2 G4:2
        D5:1 C5:1 B4:1 A4:1  B4:1 A4:1 G4:2  E4:1 D4:1 E4:1 F#4:1  G4:2 G4:2
        D4:1 D4:1 E4:1 F#4:1  G4:1 G4:1 A4:2  D5:1 C5:1 B4:1 A4:1  G4:2 C5:2  G4:4"""),
]

if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for s in SONGS:
        data = build(s)
        with open(os.path.join(out, s["file"]), "wb") as f:
            f.write(data)
        print(s["file"], len(data), "B")
