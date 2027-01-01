"""Faz os sons de aviso da Claudenete, todos no mesmo volume percebido.

    python fazer.py     (precisa do numpy)
"""
import wave
from pathlib import Path
import numpy as np
R=44100; aqui=Path(__file__).resolve().parent
def t(d): return np.arange(int(R*d))/R
def env(x,a,k): return np.minimum(1,x/a)*np.exp(-k*x)
def junta(dur,*partes):
    o=np.zeros(int(R*dur))
    for ini,s in partes:
        i=int(ini*R); n=min(len(s),len(o)-i); o[i:i+n]+=s[:n]
    return o
def sino(f,d,k,a=.01,h=((2,.15),)):
    x=t(d); return env(x,a,k)*np.sin(2*np.pi*f*x)+sum(g*env(x,a,k*2.2)*np.sin(2*np.pi*f*m*x) for m,g in h)
def eco(s,atraso,ganho,n=3):
    o=s.copy()
    for j in range(1,n+1):
        i=int(atraso*R*j); o[i:]+=s[:-i]*ganho**j
    return o
def gota(f0,f1,d=.22):
    x=t(d); f=f0+(f1-f0)*(1-np.exp(-x*28)); return env(x,.006,17)*np.sin(2*np.pi*np.cumsum(f)/R)
def sopro(fs,d):
    x=t(d); e=np.sin(np.pi*np.minimum(1,x/d))**2; return e*sum(np.sin(2*np.pi*f*x+i)+.4*np.sin(2*np.pi*f*1.004*x) for i,f in enumerate(fs))
def fm(f,d,k):
    x=t(d); return env(x,.008,k)*np.sin(2*np.pi*f*x+1.6*np.exp(-14*x)*np.sin(2*np.pi*f*2*x))
def batida(forca):
    # Nó do dedo no vidro: um estalo curtinho, o corpo grave e um fio de brilho.
    x=t(.3); estalo=np.random.default_rng(5).normal(size=len(x))*np.exp(-x*420)*.10
    corpo=sum(g*env(x,.003,k)*np.sin(2*np.pi*f*x) for f,g,k in ((262,.7,22),(415,.8,26),(690,.45,34),(1480,.12,40)))
    return forca*np.tanh(1.6*(corpo+estalo))      # achata o pico, para soar forte sem estourar
def latidinho():
    # Cachorro pequeno: os latidos do latido.wav (recorte do Renan (renansantos88) de "Dog barking mono", de Brandon Morris, CC0),
    # mais agudos e mais curtos. O segundo sobe um pouco mais.
    with wave.open(str(aqui/"latido.wav")) as w: s=np.frombuffer(w.readframes(w.getnframes()),"<i2")/32767
    def um(ini,fim,vel):
        p=s[int(ini*R):int(fim*R)]; x=np.interp(np.arange(0,len(p)-1,vel),np.arange(len(p)),p)
        return x*np.minimum(1,np.arange(len(x),0,-1)/(.03*R))
    return junta(.55,(0,um(0,.25,1.62)*.85),(3/12,um(.25,.60,1.75)))
marimba=((3.93,.18),(9.2,.03))
OPCOES=[
 ("Lembrete","pulso duplo suave do relógio",junta(.83,(0,sino(720,.5,11,.006,((2.23,.12),))),(.145,sino(720,.68,8,.009,((2.23,.08),))*.63))),
 ("Daily","convite da agenda",junta(1.2,(0,gota(340,680)),(.16,sino(880,.94,5,.012,marimba)*.78))),
 ("Sino","badalo exclusivo das aprovações",junta(1.25,*[(i,sino(1140,.92,5,.003,((2.71,.25),(4.13,.12),(5.36,.055)))*g) for i,g in ((0,1),(.19,.68))])),
 ("Gota","duas gotinhas de água, curtinho",eco(junta(.9,(0,gota(420,820)),(.13,gota(560,1080)*.8)),.11,.28)),
 ("Madeira","duas notas de marimba, quente",junta(.9,(0,sino(392,.7,9,.004,marimba)),(.12,sino(587.3,.7,8,.004,marimba)))),
 ("Vidro","uma nota só, com um brilho que some",eco(junta(1.4,(0,sino(1046.5,1.1,6,.015,((2.01,.2),(3.02,.06))))),.17,.35)),
 ("Sopro","um acorde que sobe e some, sem batida",sopro((349.2,523.3,659.3),1.1)),
 ("Toque","dois toques abafados, bem discreto",junta(.5,(0,sino(220,.3,24,.004,((2,.3),(3,.1)))),(.11,sino(294,.35,20,.004,((2,.3),(3,.1)))))),
 ("Robozinha","três notinhas eletrônicas rápidas",junta(.9,(0,fm(523.3,.3,16)),(.07,fm(659.3,.3,16)),(.14,fm(784,.6,9)))),
 # O intervalo é o das batidas dela: 3 quadros, em personagem/busto/toctoc.py.
 ("Toc-toc","duas batidinhas no vidro da tela",junta(.7,(0,batida(.85)),(3/12,batida(1)))),
 # O latidinho segue as patadas da Lua, nos mesmos tempos. O "latido.wav", da Kyra, é gravação, e o "miado.wav",
 # da Estrela, foi gerado no ElevenLabs: nenhum dos dois se faz aqui.
 ("Latidinho","dois latidos de cachorro pequeno",latidinho()),
]
def volume(s):
    F=np.fft.rfft(s); f=np.fft.rfftfreq(len(s),1/R)+1e-9; q=f*f
    A=1.2589*12194**2*q*q/((q+20.6**2)*(q+12194**2)*np.sqrt((q+107.7**2)*(q+737.9**2)))
    p=np.fft.irfft(F*A,len(s))**2; n=int(.125*R); return np.sqrt(np.convolve(p,np.ones(n)/n,"same").max())
for nome,desc,s in OPCOES:
    c=int(.03*R); s=s.copy(); s[-c:]*=np.linspace(1,0,c)
    s*=.028/volume(s); assert abs(s).max()<.25,nome      # no volume 100 o app multiplica por 4
    with wave.open(str(aqui/f"{nome.lower()}.wav"),"wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((s*32767).astype("<i2").tobytes())
    print(f"{nome}: {desc}")
