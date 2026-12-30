"""Desenha a cachorra em vetor (SVG), nas medidas da imagem de referência (503 x 782).

Uso: python desenho.py saida.html      (página com uma prévia de cada pose)
"""
import math
import sys

VISTA = (6, 101, 492, 469)             # o pedaço da referência que aparece no app, na proporção 1024 x 976
T = "#4a2614"                          # traço
BOCARRA = "M194 380H296V440C296 454 280 464 245 464C210 464 194 454 194 440Z"      # até onde a língua desce

DEFS = f"""<defs>
<linearGradient id="pelo" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#eccf98"/><stop offset=".3" stop-color="#f9e6bd"/><stop offset=".7" stop-color="#f8e3b8"/><stop offset="1" stop-color="#e3c088"/></linearGradient>
<linearGradient id="corpo" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#d9b57c"/><stop offset=".35" stop-color="#f3dcae"/><stop offset="1" stop-color="#eed3a0"/></linearGradient>
<linearGradient id="orelha" x1="0" y1="0" x2=".3" y2="1"><stop offset="0" stop-color="#eda04c"/><stop offset="1" stop-color="#d9812f"/></linearGradient>
<radialGradient id="iris"><stop offset="0" stop-color="#5a2410"/><stop offset=".65" stop-color="#8f431d"/><stop offset="1" stop-color="#b9632c"/></radialGradient>
<radialGradient id="nariz" cx=".48" cy=".2" r=".85"><stop offset="0" stop-color="#74686a"/><stop offset=".3" stop-color="#3a3233"/><stop offset="1" stop-color="#171213"/></radialGradient>
<radialGradient id="focinho"><stop offset="0" stop-color="#d79c5c" stop-opacity=".75"/><stop offset="1" stop-color="#d79c5c" stop-opacity="0"/></radialGradient>
<radialGradient id="cinza"><stop offset="0" stop-color="#4f423e" stop-opacity=".95"/><stop offset=".55" stop-color="#6a5a50" stop-opacity=".7"/><stop offset="1" stop-color="#8a745f" stop-opacity="0"/></radialGradient>
<linearGradient id="coleira" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#b8434f"/><stop offset="1" stop-color="#d8636b"/></linearGradient>
<clipPath id="cabeca"><path d="{(CABECA := 'M165 149C186 137 212 134 244 134C278 134 304 137 326 149C346 172 355 205 354 238C353 270 342 292 334 314C330 332 331 350 323 370C314 389 296 395 282 398C268 411 222 411 208 398C192 395 174 389 166 370C158 350 160 332 155 314C146 292 134 270 133 238C133 205 144 172 165 149Z')}"/></clipPath>
</defs>"""


def traco(d, w=2.2, cor=T, extra=""):
    return f'<path d="{d}" fill="none" stroke="{cor}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round" {extra}/>'


def forma(d, cor, w=3.2, extra=""):
    return f'<path d="{d}" fill="{cor}" stroke="{T}" stroke-width="{w}" stroke-linejoin="round" {extra}/>'


def orelhas(giro):
    """Giro positivo levanta, negativo abaixa. Um número para as duas, ou um par."""
    ge, gd = giro if isinstance(giro, tuple) else (giro, giro)
    esq = (forma("M178 134C168 121 156 119 144 126L52 172C41 178 39 187 43 199C52 235 65 270 80 299C86 310 98 311 106 302C124 281 134 262 134 238C134 200 150 160 178 134Z", "url(#orelha)")
           + f'<path d="M178 134C150 160 134 200 134 236C128 204 136 158 160 130C167 127 173 128 178 134Z" fill="#a9592a" stroke="{T}" stroke-width="2"/>'
           + traco("M62 186C70 218 80 250 92 282M112 160C104 178 101 200 104 220", 1.2, "#b8692b", 'opacity=".55"'))
    dir_ = f'<g transform="translate(489 0) scale(-1 1)"><g transform="rotate({gd} 160 142)">{esq}</g></g>'
    return f'<g transform="rotate({ge} 160 142)">{esq}</g>' + dir_


def olho(cx, lado, modo, olhar):
    if modo in ("feliz", "dorme"):
        d = f"M{cx-27} 247Q{cx} 209 {cx+27} 247" if modo == "feliz" else f"M{cx-27} 240Q{cx} 262 {cx+27} 240"
        return traco(d, 5)
    if modo == "tonto":
        g = olhar[0]
        pts = " ".join(f"{cx + r * math.cos(math.radians(a * 30 + g * lado)):.1f},{238 + r * math.sin(math.radians(a * 30 + g * lado)):.1f}" for a, r in ((i, i * 0.72) for i in range(38)))
        return (f'<ellipse cx="{cx}" cy="238" rx="30" ry="33" fill="#fffaf0" stroke="#2c140b" stroke-width="4"/>'
                f'<polyline points="{pts}" fill="none" stroke="#7a3a1b" stroke-width="4" stroke-linecap="round"/>')
    raio = 17 if modo == "espanto" else 22
    ix, iy = cx + lado * 5 + olhar[0], 240 + olhar[1]
    ident = f"o{lado}{modo}{olhar[0]}{olhar[1]}".replace("-", "m").replace(".", "p")
    bola = f'<ellipse cx="{cx}" cy="238" rx="30" ry="33"/>'
    s = f'<clipPath id="{ident}">{bola}</clipPath><ellipse cx="{cx}" cy="238" rx="30" ry="33" fill="#fffaf0"/><g clip-path="url(#{ident})">'
    s += f'<ellipse cx="{cx}" cy="206" rx="34" ry="14" fill="#cdb79c" opacity=".55"/>'
    s += f'<circle cx="{ix}" cy="{iy}" r="{raio}" fill="url(#iris)" stroke="#3d1a0c" stroke-width="2.4"/><circle cx="{ix}" cy="{iy}" r="{raio * .57:.1f}" fill="#160b08"/>'
    s += f'<circle cx="{ix-5}" cy="{iy-10}" r="5.4" fill="#fff"/><circle cx="{ix+8}" cy="{iy+9}" r="2.6" fill="#fff" opacity=".7"/>'
    if modo == "triste":
        y = (218, 200) if lado > 0 else (200, 218)
        y = y[::-1]
        s += f'<path d="M{cx-36} 196H{cx+36}V{y[1]}L{cx-36} {y[0]}Z" fill="#f3dcae"/>' + traco(f"M{cx-36} {y[0]}L{cx+36} {y[1]}", 4)
    if modo == "foco":
        s += f'<path d="M{cx-36} 196H{cx+36}V223H{cx-36}Z" fill="#f3dcae"/>' + traco(f"M{cx-36} 223H{cx+36}", 4)
    if modo == "meio":
        s += f'<path d="M{cx-36} 196H{cx+36}V238H{cx-36}Z" fill="#f3dcae"/>' + traco(f"M{cx-36} 238H{cx+36}", 4)
    s += "</g>"
    return s + f'<ellipse cx="{cx}" cy="238" rx="30" ry="33" fill="none" stroke="#2c140b" stroke-width="4"/>'


SOB = dict(normal="M163 184C171 167 190 161 211 173C192 168 176 172 163 184Z",
           alta="M160 172C170 152 191 147 212 160C192 156 175 160 160 172Z",
           triste="M160 188C176 181 194 170 206 156C200 175 182 186 160 188Z",
           foco="M162 178C178 172 196 178 212 191C194 184 178 182 162 178Z")


def boca(modo):
    lado = "M171 311C167 330 169 352 182 374C194 391 220 393 244 382C270 393 296 391 308 374C320 352 322 330 318 311"
    s = ""
    if modo == "aberta":
        s += forma("M200 389C206 424 224 440 245 440C266 440 284 424 290 389C270 393 256 388 245 382C234 388 220 393 200 389Z", "#5b1f22", 3)
        s += forma("M222 404C220 432 226 457 245 457C264 457 270 432 268 404C258 396 232 396 222 404Z", "#ee8583", 2.6) + traco("M245 405V436", 1.8, "#c25a5e")
    elif modo in ("bocejo1", "bocejo2", "bocejo3"):
        f = int(modo[-1])
        b = 408 + 22 * f
        s += forma(f"M200 388C{198 - 2 * f} {b - 12} 222 {b} 245 {b}C268 {b} {292 + 2 * f} {b - 12} 290 388C270 391 256 386 245 381C234 386 220 391 200 388Z", "#5b1f22", 3)
        s += forma(f"M218 {b - 14}C222 {b - 34} 268 {b - 34} 272 {b - 14}C262 {b - 4} 228 {b - 4} 218 {b - 14}Z", "#ee8583", 2.4)
        s += "".join(f'<path d="M{x} 391L{x + 5} 404L{x + 10} 391Z" fill="#fffdf4" stroke="{T}" stroke-width="1.4"/>' for x in (208, 272))
    elif modo == "ohh":
        s += forma("M222 387C220 412 232 422 245 422C258 422 270 412 268 387C260 390 252 386 245 382C238 386 230 390 222 387Z", "#5b1f22", 2.8)
    elif modo == "linguinha":
        s += forma("M207 389C218 414 272 414 283 389C268 392 256 388 245 382C234 388 222 392 207 389Z", "#51403a", 2.6)
        s += forma("M256 390C254 408 260 420 270 419C281 418 284 404 280 389C272 392 264 392 256 390Z", "#ee8583", 2.4) + traco("M269 393V407", 1.5, "#c25a5e")
    elif modo == "bravo":
        s += forma("M200 388C212 410 278 410 290 388C270 391 256 387 245 382C234 387 220 391 200 388Z", "#5b1f22", 2.6)
        s += "".join(f'<path d="M{x} 389L{x + 5} 401L{x + 10} 389Z" fill="#fffdf4" stroke="{T}" stroke-width="1.4"/>' for x in (208, 222, 258, 272))
    elif modo == "triste":
        return traco("M184 380C196 366 222 366 245 377C268 366 294 366 306 380", 3) + traco("M226 397Q245 389 264 397", 2.4)
    else:
        s += forma("M207 389C218 414 272 414 283 389C268 392 256 388 245 382C234 388 222 392 207 389Z", "#51403a", 2.6)
    return s + traco(lado, 2.6) + traco("M165 314Q171 306 177 311M324 314Q318 306 312 311", 2.4)


def cabeca(olhos, sob, bo, olhar=(0, 0), orelha=0, inclina=0, desce=0, anda=0, lambe=None, lagrima=False, mascara=None):
    s = f'<g transform="translate({anda} {desce}) rotate({inclina} 245 330)">' + orelhas(orelha)
    s += forma(CABECA, "url(#pelo)", 3.4)
    s += '<g clip-path="url(#cabeca)"><ellipse cx="245" cy="290" rx="66" ry="66" fill="url(#focinho)"/><ellipse cx="245" cy="386" rx="98" ry="46" fill="url(#cinza)"/>'
    s += '<path d="M133 240C140 300 160 330 166 372L140 380L120 240ZM354 240C347 300 330 330 323 372L350 380L368 240Z" fill="#c99a5c" opacity=".35"/></g>'
    s += boca(bo)
    s += olho(183, 1, olhos, olhar) + olho(306, -1, olhos, olhar)
    se, sd = sob if isinstance(sob, tuple) else (sob, sob)
    s += f'<path d="{SOB[se]}" fill="{T}"/><path d="{SOB[sd]}" fill="{T}" transform="translate(489 0) scale(-1 1)"/>'
    s += traco("M244 142V160M238 146L240 156M251 146L249 156M206 283Q214 291 224 293M284 283Q276 291 266 293", 1.2, "#b88a52", 'opacity=".7"')
    s += forma("M245 303C268 302 290 312 291 334C291 352 274 365 262 373C252 378 238 378 228 373C216 365 199 352 199 334C200 312 222 302 245 303Z", "url(#nariz)", 2.6, 'style="stroke:#120c0c"')
    s += '<path d="M212 346C220 340 232 346 233 356C226 361 214 356 212 346ZM278 346C270 340 258 346 257 356C264 361 276 356 278 346Z" fill="#050303"/>'
    s += '<ellipse cx="240" cy="313" rx="24" ry="5.5" fill="#cfc4c4" opacity=".38"/>' + traco("M245 362V382", 2.6, "#1d1212")
    s += "".join(f'<circle cx="{x}" cy="{y}" r="1.5" fill="#3b2b25"/>' for x, y in ((192, 362), (200, 372), (188, 350), (297, 362), (289, 372), (301, 350)))
    s += traco("M180 350L146 340M182 360L148 362M309 350L343 340M307 360L341 362", 0.9, "#6b4a33", 'opacity=".6"')
    if lambe is not None:                     # de -1 a 1: de um canto ao outro, por cima do nariz
        x = 245 + 34 * lambe
        s += forma(f"M228 392C224 372 {x - 20} 366 {x - 17} 340C{x - 15} 322 {x + 15} 322 {x + 17} 340C{x + 20} 366 268 372 264 392C254 397 238 397 228 392Z", "#ee8583", 2.6) + traco(f"M246 388Q{x} 370 {x} 344", 1.8, "#c25a5e")
    if lagrima:
        s += '<path d="M160 270C152 284 154 295 162 295C170 295 170 284 160 270Z" fill="#bfe6f5" stroke="#5a8ea6" stroke-width="2"/>'
    if mascara:                               # o pedaço onde o app encaixa a cara
        s += f'<path d="{CABECA}{BOCARRA}" fill="{mascara}"/>'
    return s + "</g>"


def corpo(sobe=0, osso=0):
    """O tronco estica quando ela respira; a coleira acompanha a cabeça. osso: giro da plaquinha."""
    s = f'<g transform="translate(0 {610 * (1 - (280 - sobe) / 280):.3f}) scale(1 {(280 - sobe) / 280:.5f})">'
    s += forma("M196 345C176 366 160 392 156 412C146 440 139 470 138 505C138 540 146 570 156 610H334C344 570 351 540 350 500C349 466 340 438 332 412C328 392 312 366 292 345Z", "url(#corpo)", 3.4)
    s += traco("M190 545C206 556 226 566 243 584C260 566 280 556 298 545M236 512L245 524L256 510M160 455L151 470M333 455L341 468M228 540L236 550M262 540L255 550", 1.6, "#a9763f", 'opacity=".75"')
    s += f'</g><g transform="translate(0 {sobe})">'
    s += forma("M158 396C172 440 208 458 245 458C282 458 316 440 329 396L330 424C318 466 284 487 245 487C206 487 170 468 156 426Z", "url(#coleira)", 3)
    s += f'<g transform="rotate(-3 262 471)"><rect x="231" y="452" width="64" height="37" rx="7" fill="#272326" stroke="#120e10" stroke-width="2.6"/><path d="M246 453V488M280 453V488M252 463H274V478H252Z" stroke="#4d474b" stroke-width="2.4" fill="none"/></g>'
    s += '<ellipse cx="203" cy="468" rx="6" ry="17" fill="none" stroke="#a8958a" stroke-width="4.4"/>'
    forma_osso = "M186 497C176 491 184 479 193 485C198 488 197 493 203 495C209 497 212 491 218 491C229 491 230 503 221 505C229 510 223 522 213 517C208 514 209 509 203 507C197 505 195 511 188 511C177 511 176 499 186 497Z"
    return s + f'<path d="{forma_osso}" fill="#2b2528" stroke="#120e10" stroke-width="2.6" transform="rotate({osso} 203 484)"/></g>'


def pata(x, y, giro=0, palma=False, braco=110, largo=28):
    s = f'<g transform="translate({x} {y}) rotate({giro})">'
    if braco:
        s += forma(f"M-24 18C-26 40 -30 70 -{largo} {braco}H{largo}C30 70 26 40 24 18Z", "#f0d6a4")
    s += forma("M-33 8C-36 -12 -24 -22 -14 -20C-8 -28 8 -28 14 -20C24 -22 36 -12 33 8C32 26 18 32 0 32C-18 32 -32 26 -33 8Z", "#f8e4ba")
    if palma:
        s += '<path d="M-14 16C-14 4 -6 0 0 0C6 0 14 4 14 16C12 24 -12 24 -14 16Z" fill="#5a4642"/>'
        s += "".join(f'<ellipse cx="{a}" cy="{b}" rx="5.4" ry="7" fill="#5a4642"/>' for a, b in ((-21, -4), (-8, -12), (8, -12), (21, -4)))
    else:
        s += traco("M-12 -18C-14 -8 -13 0 -11 6M12 -18C14 -8 13 0 11 6", 2.4)
    return s + "</g>"


def notebook():
    return ('<path d="M92 508Q93 498 103 498H387Q397 498 398 508L408 600H82Z" fill="#3e3c42" stroke="#1d1b20" stroke-width="3.4"/>'
            '<path d="M95 504Q97 501 103 501H387Q393 501 395 504" fill="none" stroke="#85858c" stroke-width="3"/>')


def potinho(x, y):
    return (f'<g transform="translate({x} {y})">' + forma("M-62 -20C-58 20 -52 34 -40 36H40C52 34 58 20 62 -20Z", "#4f8fb0")
            + f'<ellipse cx="0" cy="-20" rx="62" ry="11" fill="#bfe6f5" stroke="{T}" stroke-width="3.2"/>'
            + '<text x="0" y="20" text-anchor="middle" textLength="54" lengthAdjust="spacingAndGlyphs" font-family="DejaVu Sans, Arial, sans-serif" font-weight="bold" font-size="21" fill="#fffdf4" stroke="#23485a" stroke-width="3" paint-order="stroke">KYRA</text></g>')


def ossinho(x, y, giro):
    return (f'<g transform="translate({x} {y}) rotate({giro})">'
            + forma("M-72 -13C-82 -42 -120 -26 -106 0C-120 26 -82 42 -72 13H72C82 42 120 26 106 0C120 -26 82 -42 72 -13Z", "#fff6e2") + "</g>")


def batida(x, y):
    r = "".join(f'<path d="M0 -50L-5 -66Q0 -76 5 -66Z" transform="rotate({a})" fill="#ffd65c" stroke="{T}" stroke-width="2"/>' for a in range(-120, 121, 40))
    return f'<g transform="translate({x} {y})">{r}</g>'


def poses():
    return {
        "Parada": corpo() + cabeca("aberto", "normal", "fechada"),
        "Trabalhando": corpo() + cabeca("foco", "foco", "fechada", (0, 9), -3, 0, 6) + notebook() + pata(170, 498, -6, braco=0) + pata(320, 498, 6, braco=0),
        "Terminou": corpo() + cabeca("feliz", "alta", "aberta", orelha=12),
        "Deu erro": corpo() + cabeca("triste", "triste", "triste", (0, 5), -16, 0, 8),
        "Esperando você": corpo() + cabeca("aberto", "alta", "fechada", (0, -4), 8, 9),
        "Chamando (toc-toc)": corpo() + cabeca("aberto", "alta", "aberta", orelha=8) + batida(84, 408) + pata(84, 408, -20, True, 230, 44),
        "Sem fazer nada": corpo() + cabeca("aberto", "normal", "fechada", (0, 11), -4, -4) + ossinho(245, 516, -8) + pata(207, 534, 10, braco=90) + pata(286, 524, -10, braco=100),
        "Cochilando": corpo() + cabeca("dorme", "normal", "fechada", orelha=-9, inclina=-7, desce=12),
    }


def svg(dentro, largura=1024):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{" ".join(map(str, VISTA))}" width="{largura}" height="{largura * 976 // 1024}">{DEFS}{dentro}</svg>'


if __name__ == "__main__":
    fichas = "".join(f"<figure>{svg(d, 420)}<figcaption>{n}</figcaption></figure>" for n, d in poses().items())
    open(sys.argv[1], "w").write(f"""<!doctype html><meta charset="utf-8"><title>Prévia</title><style>body{{margin:0;padding:16px;width:1768px;display:grid;
grid-template-columns:repeat(4,420px);gap:16px 24px;background:#2d323e;font:600 22px sans-serif;color:#fff}}figure{{margin:0;text-align:center}}svg{{background:#59708a;border-radius:18px;display:block}}
figcaption{{padding:8px}}</style>{fichas}""")
