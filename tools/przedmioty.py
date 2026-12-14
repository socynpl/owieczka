# Sklada grafiki przedmiotow (propozycje do katalogu) w jeden arkusz grafika/przedmioty.png + przedmioty.txt
# Uruchom z C:\Owieczka: python -I tools/przedmioty.py
from PIL import Image
SRC='czesci/zamowione/propozycje-katalogu/propozycje/'
NAMES=['skrzynia-zamknieta','skrzynia-otwarta','roslina-01-kielek','roslina-02-sadzonka','roslina-03-mlode-drzewko',
       'roslina-04-jablonka','owoc-jablko','koperta','kartka','rakietka','iskra','welna']
ICO='czesci/zamowione/ikony-i-dodatki/ikony-48x48/'
EXTRA=[('slady-pazurow',SRC+'slady-pazurow.png'),('kupka',ICO+'poop.png'),('patyk',ICO+'stick.png'),('kamien',ICO+'stone.png'),
       ('kosc',ICO+'bone.png'),('nasiono',ICO+'seed.png'),('krysztal',ICO+'gem.png'),
       ('moneta','czesci/zamowione/kret-handlarz/stoisko/czesci/moneta.png'),
       ('kaluza-zwierzaka','czesci/zamowione/ikony-i-dodatki/pogoda/kaluza-mala.png')]
def tint_yellow(im):                     # kaluza z deszczu przebarwiona na zolto
    import colorsys
    px=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=px[x,y]
            if a==0: continue
            h,l,s=colorsys.rgb_to_hls(r/255.,g/255.,b/255.)
            r2,g2,b2=colorsys.hls_to_rgb(0.14,l,min(1,s*1.1+0.2))
            px[x,y]=(int(r2*255),int(g2*255),int(b2*255),a)
    return im
MAX=200
POT=110
ims=[]
PATHS=dict((n,SRC+n+'.png') for n in NAMES); PATHS.update(dict(EXTRA)); NAMES=NAMES+[n for n,_ in EXTRA]
for n in NAMES:
    im=Image.open(PATHS[n]).convert('RGBA'); im=im.crop(im.getbbox())
    if n=='kaluza-zwierzaka': im=tint_yellow(im)
    s=min(1.0,MAX/max(im.size))
    if n.startswith('roslina'):                 # ta sama szerokosc doniczki we wszystkich etapach (dolne 25% obrazka)
        al=im.getchannel('A'); pot=max(sum(1 for x in range(im.width) if al.getpixel((x,y))>128) for y in range(int(im.height*.75),im.height))
        s=POT/float(pot)
    im=im.resize((max(1,round(im.width*s)),max(1,round(im.height*s))),Image.LANCZOS); ims.append(im)
W=1024; x=y=rowh=0; pos=[]
for im in ims:
    if x+im.width>W: x=0; y+=rowh+2; rowh=0
    pos.append((x,y)); x+=im.width+2; rowh=max(rowh,im.height)
sheet=Image.new('RGBA',(W,y+rowh)); lines=[]
for n,im,(px,py) in zip(NAMES,ims,pos):
    sheet.paste(im,(px,py)); lines.append('%s %d %d %d %d'%(n,px,py,im.width,im.height))
sheet.save('grafika/przedmioty.png',optimize=True)
open('grafika/przedmioty.txt','w',encoding='ascii',newline='\r\n').write('\n'.join(lines)+'\n')
print(sheet.size); print('\n'.join(lines))
