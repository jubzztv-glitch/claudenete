"""Trava de saúde do código da Claudenete: o que já passou do limite só pode diminuir.

Uso: python .claude/skills/saude/saude.py            confere (sai com 1 se piorou)
     python .claude/skills/saude/saude.py --lista    mostra os arquivos acima do limite
     python .claude/skills/saude/saude.py --baixar   depois de uma limpeza, aperta os tetos (nunca sobe) e registra dados novos
"""
import json
import re
import sys
from pathlib import Path

LIMITE = 400  # linhas de CÓDIGO por arquivo; comentário não conta, para ninguém apagar explicação só para caber
RAIZ = Path(__file__).resolve().parents[3]
TETOS = Path(__file__).with_name("tetos.json")

# Estes recebem a hora de fora, e é isso que deixa os testes rodarem com um relógio de mentira.
SEM_RELOGIO = {"app/Atuacao.cs", "app/Piscada.cs", "app/Chacoalho.cs", "app/Fala.cs", "app/RitosDados.cs"}
RELOGIO = re.compile(r"\bDateTime\.(?:Now|UtcNow|Today)\b")
VAZIO = re.compile(r"\bcatch\b(?:\s*\([^)]*\))?(?:\s*when\s*\((?:[^()]|\([^()]*\))*\))?\s*\{\s*\}")
COR = re.compile(r"\bColor\.FromRgb\(")

AVISOS = {
    "linhas": (LIMITE, "linhas de código: ponha o assunto novo num arquivo próprio"),
    "relogio": (0, "leituras do relógio onde a hora vem de fora: receba por parâmetro"),
    "vazios": (0, "catch vazio: diga à pessoa, registre no Trace ou explique num comentário e combine o teto"),
    "cores": (0, "cores escritas no código: use as que já existem em Trabalho.cs ou nos XAML"),
}

# O que fica gravado no disco da pessoa. Renomear perde o dado dela, e enum vai como número.
GRAVADOS = {
    "app/Config.cs": ["Config", "PreferenciasAgentes", "PermissaoAgentes"],
    "app/Catalogo.cs": ["SomDoAviso", "Perfil"],
    "app/Figurino.cs": ["AparenciaAvatar"],
    "app/Caderno.cs": ["Compromisso", "Registro", "Categoria", "Frequencia"],
    "app/RitosDados.cs": ["Plano", "Captura", "Ata", "Modelo"],
}


def sem_comentario(texto):
    """Tira comentários e o miolo dos textos, mantendo as quebras de linha."""
    padrao = re.compile(r'"""[\s\S]*?"""|\$?@?"(?:\\.|[^"\\\n])*"|/\*[\s\S]*?\*/|//[^\n]*')
    return padrao.sub(lambda m: '""' + "\n" * m[0].count("\n") if '"' in m[0][:3] else "\n" * m[0].count("\n"), texto)


def ler(nome):
    return sem_comentario((RAIZ / nome).read_text(encoding="utf-8-sig"))


def medir():
    dados = {tipo: {} for tipo in AVISOS}
    for pasta in ("app", "linux"):
        for arquivo in sorted((RAIZ / pasta).glob("*.cs")):
            nome = arquivo.relative_to(RAIZ).as_posix()
            codigo = ler(nome)
            achados = {
                "linhas": sum(bool(linha.strip()) for linha in codigo.splitlines()),
                "relogio": len(RELOGIO.findall(codigo)) if nome in SEM_RELOGIO else 0,
                "vazios": len(VAZIO.findall(codigo)),
                "cores": len(COR.findall(codigo)),
            }
            for tipo, n in achados.items():
                if n > AVISOS[tipo][0]:
                    dados[tipo][nome] = n
    return dados


def fechar(texto, inicio, abre, fecha):
    """Onde termina o par aberto em inicio."""
    fundo = 0
    for i in range(inicio, len(texto)):
        fundo += (texto[i] == abre) - (texto[i] == fecha)
        if fundo == 0:
            return i
    raise ValueError("par sem fim")


def nomes_gravados(codigo, tipo):
    enum = re.search(rf"\benum {tipo}\s*\{{([^}}]*)\}}", codigo)
    if enum:
        return [v.strip() for v in enum[1].split(",") if v.strip()]
    achou = re.search(rf"\b(?:class|record) {tipo}\b", codigo)
    if not achou:
        return []
    nomes, resto = [], achou.end()
    if codigo[resto:].lstrip().startswith("("):
        abre = codigo.index("(", resto)
        resto = fechar(codigo, abre, "(", ")") + 1
        nomes += re.findall(r"[\w>\]?]\s+(\w+)\s*(?:=[^,]*)?(?:,|$)", codigo[abre + 1:resto - 1])
    if codigo[resto:].lstrip().startswith("{"):
        abre = codigo.index("{", resto)
        corpo = codigo[abre:fechar(codigo, abre, "{", "}")]
        nomes += re.findall(r"public (?!static)[\w.<>\[\],? ]+? (\w+) \{ get; (?:set|init);", corpo)
    return nomes


def gravados():
    return {f"{tipo}": nomes_gravados(ler(arquivo), tipo) for arquivo, tipos in GRAVADOS.items() for tipo in tipos}


def dados_quebrados(antes, agora):
    enums = {"Categoria", "Frequencia", "Modelo"}
    for tipo, nomes in antes.items():
        novos = agora.get(tipo, [])
        if tipo in enums:
            if novos[:len(nomes)] != nomes:
                yield f"enum {tipo}: a ordem gravada mudou; valor novo só entra no fim"
        else:
            for nome in nomes:
                if nome not in novos:
                    yield f"{tipo}.{nome} sumiu: os dados já gravados se perdem; leia também o nome antigo"


def main():
    agora = medir()
    if "--lista" in sys.argv:
        for nome, n in sorted(agora["linhas"].items(), key=lambda x: -x[1]):
            print(f"{n:5} {nome}")
        return 0
    if not TETOS.exists():
        gravar({**agora, "gravados": gravados()})
        print("Tetos criados.")
        return 0

    tetos = json.loads(TETOS.read_text(encoding="utf-8"))
    piorou = [f"{nome}: {n} (teto {tetos[tipo].get(nome, padrao)}) {aviso}"
              for tipo, (padrao, aviso) in AVISOS.items()
              for nome, n in agora[tipo].items() if n > tetos[tipo].get(nome, padrao)]
    piorou += dados_quebrados(tetos["gravados"], gravados())
    if piorou:
        print("SAÚDE: piorou\n  " + "\n  ".join(piorou))
        return 1
    if "--baixar" in sys.argv:
        novos = {t: {n: min(v, agora[t][n]) for n, v in tetos[t].items() if n in agora[t]} for t in AVISOS}
        gravar({**novos, "gravados": gravados()})
        print("Tetos apertados.")
        return 0
    print(f"Saúde: ok ({len(agora['linhas'])} arquivos acima de {LIMITE} linhas de código, nenhum cresceu)")
    return 0


def gravar(dados):
    TETOS.write_text(json.dumps(dados, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
