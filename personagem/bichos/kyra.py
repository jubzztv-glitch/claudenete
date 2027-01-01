"""Monta a Kyra, a cachorra do Renan, a partir do desenho em vetor que ele fez (PR 1 do repositório)."""
import numpy as np

from estudio import P, almofada, bola, chapa, frente_de, material, no, torno, tubo
from estudio2d import caminho, faixa, oval
from pecas import com_traco, desenha, olho, tintas

CORES = [dict(id="original", nome="Caramelo", tons=[(250, 230, 188), (232, 148, 64), (170, 90, 44), (128, 108, 98)])]
K = 2.0813


def r(pontos):
    """Dos pontos do desenho do Renan para os nossos."""
    p = np.asarray(pontos, float)
    return np.stack([512 + (p[:, 0] - 244.5) * K, (p[:, 1] - 101) * K], 1)


def vira(p):
    return np.stack([1024 - p[:, 0], p[:, 1]], 1)[::-1]


def monta(pasta):
    t = tintas()
    pelo = material("pelo", pesos=(1, 0, 0, 0))
    orelha, dentro = material("orelha", pesos=(0, 1, 0, 0)), material("dentro", pesos=(0, 0, 1, 0), chapado=True)
    cabeca_m = material("cabeca", mapa=f"{pasta}/kyra_cabeca.png")
    corpo_m = material("corpo", mapa=f"{pasta}/kyra_corpo.png")
    iris = [material("iris0", (70, 30, 16), chapado=True), material("iris1", (126, 62, 30), chapado=True), material("iris2", (196, 112, 54), chapado=True)]
    vermelho = material("coleira", (212, 84, 94), (162, 52, 68))
    preto = material("fecho", (56, 50, 54), (38, 33, 38))

    corpo = no("corpo", 512, 980)
    b = {"corpo": corpo}
    torno("tronco", [(470, 512, 96, 60, -90, 2), (560, 512, 128, 70, -110, 2), (640, 512, 176, 90, -130, 2.1), (730, 512, 212, 118, -150, 2.2),
                     (840, 512, 224, 140, -160, 2.2), (930, 512, 214, 140, -160, 2.2), (1060, 512, 184, 130, -160, 2.2)], corpo_m, 4.6, corpo, uv=(250, 480, 524, 540))
    cabeca = b["cabeca"] = no("cabeca", 512, 560, -20, corpo)
    c = torno("cabeca_m", [(56, 512, 24, 30, -40, 2), (64, 512, 74, 66, -80, 2), (80, 512, 126, 100, -115, 2.1), (110, 512, 174, 132, -150, 2.2), (185, 512, 214, 168, -190, 2.2),
                           (284, 512, 230, 190, -200, 2.2), (392, 512, 206, 200, -180, 2.2), (442, 512, 190, 206, -160, 2.3), (516, 512, 177, 214, -120, 2.4),
                           (565, 512, 164, 212, -90, 2.4), (604, 512, 128, 200, -60, 2.3), (630, 512, 70, 180, 20, 2.1), (640, 512, 30, 160, 60, 2)],
              cabeca_m, 4.8, cabeca, uv=(250, 40, 524, 620))
    z = frente_de(c)
    bola("focinho", 512, 512, 170, 128, 104, 96, cabeca_m, 0, cabeca)

    # Orelhas: a dobra em cima e a aba caída para o lado, cada uma na sua junta.
    aba = r(caminho("M178 134C168 121 156 119 144 126L52 172C41 178 39 187 43 199C52 235 65 270 80 299C86 310 98 311 106 302C124 281 134 262 134 238C134 200 150 160 178 134Z")[0])
    avesso = r(caminho("M178 134C150 160 134 200 134 236C128 204 136 158 160 130C167 127 173 128 178 134Z")[0])
    for nome, f in (("orelha_e", lambda p: p), ("orelha_d", vira)):
        raiz = f(r([(160, 142)]))[0]
        j = b[nome] = no(nome, *raiz, 40, cabeca)
        almofada(nome + "_m", f(aba), 60, 26, orelha, 4.8, j, meio=tuple(f(r([(96, 205)]))[0]))
        desenha(nome + "_dentro", com_traco(f(avesso), dentro, t, 3), 92, j)
        for q, l in (([(62, 186), (70, 218), (92, 282)], [1, 4, 1]), ([(114, 168), (106, 192), (103, 222)], [1, 4, 1])):
            desenha(nome + "_risco", [(f(faixa(r(q), l)), dentro)], 90, j)

    ze = 232
    modos = dict(aberto=("aberto", 0, 2), meio=("meio", 0, 4), fechado=("fechado", 0, 0), feliz=("feliz", 0, 0), cima=("aberto", 0, -14), cima_meio=("meio", 0, 0),
                 baixo=("aberto", 0, 20), baixo_meio=("meio", 0, 14), foco=("foco", 0, 16), triste=("molhado", 0, 8), espanto=("espanto", 0, 0),
                 **{f"tonto{k}": ("tonto", k * 60, 0) for k in range(6)})
    e = olho("olho_e", -1, 512 - 128, 285, 60, 67, ze, t, iris, pelo, cabeca, modos)
    d = olho("olho_d", 1, 512 + 128, 285, 60, 67, ze, t, iris, pelo, cabeca, modos)
    b["olhos"] = {m: e[m] + d[m] for m in modos}

    sob = dict(normal="M163 184C171 167 190 161 211 173C192 168 176 172 163 184Z", alta="M160 172C170 152 191 147 212 160C192 156 175 160 160 172Z",
               triste="M160 188C176 181 194 170 206 156C200 175 182 186 160 188Z", foco="M162 178C178 172 196 178 212 191C194 184 178 182 162 178Z")
    forma = {n: r(caminho(s)[0]) for n, s in sob.items()}
    b["sob_e"] = {n: desenha(f"sob_e_{n}", [(p, t["traco"])], ze, cabeca) for n, p in forma.items()}
    b["sob_d"] = {n: desenha(f"sob_d_{n}", [(vira(p), t["traco"])], ze, cabeca) for n, p in forma.items()}

    b["boca"] = bocas(t, r, 302, cabeca)
    nariz = r(caminho("M245 303C268 302 290 312 291 334C291 352 274 365 262 373C252 378 238 378 228 373C216 365 199 352 199 334C200 312 222 302 245 303Z")[0])
    almofada("nariz", nariz, 300, 62, t["nariz"], 4.4, cabeca, meio=(512, 486))
    zn = 372
    for s in (1, -1):
        n = r(caminho("M212 346C220 340 232 346 233 356C226 361 214 356 212 346Z")[0])
        desenha("narina", [(n if s > 0 else vira(n), t["narina"])], zn, cabeca)
    desenha("nariz_brilho", [(oval(500, 441, 44, 10), t["nariz_b"])], zn, cabeca)
    lagrima = r(caminho("M160 270C152 284 154 295 162 295C170 295 170 284 160 270Z")[0])
    b["lagrima"] = desenha("lagrima", com_traco(lagrima, t["lagrima"], t, 3), 250, cabeca)

    # A coleira pende do pescoço com o pingente; a junta deixa ele balançar.
    col = b["coleira"] = no("coleira", 512, 620, 60, corpo)
    arco = [(380, 540, -130), (326, 600, -10), (350, 678, 104), (420, 726, 150), (512, 744, 172), (604, 726, 150), (674, 678, 104), (698, 600, -10), (644, 540, -130)]
    tubo("coleira_m", arco, 28, 15, vermelho, 4.4, col, passos=70)
    fecho = [(484, 722), (616, 715), (622, 790), (490, 797)]
    almofada("fecho", [p for a, q in zip(fecho, fecho[1:] + fecho[:1]) for p in np.linspace(a, q, 8, endpoint=False)], 200, 16, preto, 4.2, col, aneis=5)
    desenha("fecho_r", [(faixa([(518, 742), (580, 739), (582, 772), (521, 776), (518, 742)], [4, 4]), t["note_b"])], 222, col)
    pingente = b["pingente"] = no("pingente", 426, 742, 190, col)
    desenha("argola", [(oval(426, 766, 15, 37), t["traco"]), (oval(426, 766, 10, 32), t["note_b"]), (oval(426, 766, 5, 26), t["traco"])], 196, pingente)
    osso = r(caminho("M186 497C176 491 184 479 193 485C198 488 197 493 203 495C209 497 212 491 218 491C229 491 230 503 221 505C229 510 223 522 213 517C208 514 209 509 203 507C197 505 195 511 188 511C177 511 176 499 186 497Z")[0])
    almofada("osso", osso + [0, -2], 210, 10, preto, 4.0, pingente, aneis=5)

    rabo = b["rabo"] = no("rabo", 700, 930, -220, corpo)
    tubo("rabo_m", [(690, 940, -220), (768, 866, -220), (826, 778, -220), (852, 690, -220), (846, 640, -220)], [32, 32, 27, 20, 9], [26, 26, 22, 16, 8], pelo, 4.8, rabo, redondo=True)
    b.update(t=t, pelo=pelo, palma=pelo)
    return b


def bocas(t, r, z, pai):
    """As bocas do desenho do Renan. A fechada mostra só o risco; as outras abrem por baixo dele."""
    risco = [(faixa(r([(182, 374), (196, 387), (220, 391), (244, 381), (268, 391), (292, 387), (306, 374)]), [3, 6, 6, 7, 6, 6, 3], 60), t["traco"]),
             (faixa(r([(244.5, 362), (244.5, 382)]), [5, 5], 6), t["traco"])]

    def aberta(y, larg, lingua=True, dentes=False):
        topo = r([(244.5 - larg, 387), (222, 391), (244.5, 381), (267, 391), (244.5 + larg, 387)])
        fundo = r([(244.5 + larg * .92, y - 18), (244.5 + larg * .55, y - 2), (244.5, y), (244.5 - larg * .55, y - 2), (244.5 - larg * .92, y - 18)])
        from estudio2d import linha
        c = np.r_[linha(topo, 30), linha(fundo, 30)]
        partes = com_traco(c, t["boca"], t, 5)
        if lingua:
            partes.append((oval(512, r([(0, y - 6)])[0][1] - 10, larg * 1.25, max(12, (y - 391) * .8)), t["lingua"]))
            from pecas import recorta
            convexo = np.r_[linha(r([(244.5 - larg, 388), (244.5 + larg, 388)]), 8), linha(fundo, 30)]
            partes[-1] = (recorta(partes[-1][0], convexo), t["lingua"])
        if dentes:
            partes += [(r([(x, 389), (x + 5, 402), (x + 10, 389)]), t["dente"]) for x in (208, 271)]
        return partes
    grupos = dict(fechada=[], fala1=aberta(403, 24, False), fala2=aberta(414, 30), fala3=aberta(427, 36), bocejo1=aberta(428, 40, True, True),
                  bocejo2=aberta(446, 44, True, True), bocejo3=aberta(462, 46, True, True), ohh=aberta(418, 20, False))
    lingua = r(caminho("M222 400C219 432 226 459 245 459C264 459 270 432 268 400C258 394 232 394 222 400Z")[0])
    grupos["aberta"] = aberta(430, 42, False) + com_traco(lingua, t["lingua"], t, 4) + [(faixa(r([(244.5, 402), (245, 420), (244.5, 440)]), [2, 5, 2]), t["lingua_s"])]
    ponta = r(caminho("M256 390C254 408 260 420 270 419C281 418 284 404 280 389C272 392 264 392 256 390Z")[0])
    grupos["linguinha"] = com_traco(ponta, t["lingua"], t, 4) + [(faixa(r([(269, 394), (269, 407)]), [3, 3], 6), t["lingua_s"])]
    saida = {n: desenha(f"boca_{n}", p + risco, z, pai) for n, p in grupos.items()}
    triste = [(faixa(r([(190, 388), (206, 376), (226, 374), (244, 379), (263, 374), (283, 376), (299, 388)]), [3, 6, 6, 7, 6, 6, 3], 60), t["traco"]), risco[1],
              (faixa(r([(228, 399), (244.5, 393), (261, 399)]), [1, 4, 1]), t["traco"])]
    saida["triste"] = desenha("boca_triste", triste, z, pai)
    return saida
