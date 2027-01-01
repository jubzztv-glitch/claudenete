"""Junta os quadros gravados pelo Program.cs: python testes/Filme/montar.py <pasta>, com os quadros em <pasta>/quadros. Sai central.webp."""
import sys,glob,os
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
s=sys.argv[1]; f=sorted(glob.glob(s+'/quadros/*.png'))
def abrir(a): return Image.open(a).convert('RGB').resize((1024,640),Image.LANCZOS)
with ThreadPoolExecutor(8) as p: q=list(p.map(abrir,f))
n=20; W=Image.new('RGB',(4*480,5*300))
for i in range(n): W.paste(q[int((i+.5)*len(q)/n)].resize((480,300)),(i%4*480,i//4*300))
W.save(s+'/folha.png')
q[0].save(s+'/central.webp',save_all=True,append_images=q[1:],duration=83,loop=0,quality=72,method=3)
print(len(q),os.path.getsize(s+'/central.webp')//1024,'KB')
