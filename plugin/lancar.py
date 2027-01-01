"""Prepara o lançamento: confere se não vai nada pessoal, faz o zip de cada plugin e atualiza o claudenete.json.

    python plugin/lancar.py            só confere e faz os zips em plugin/pronto
    python plugin/lancar.py --gravar   também escreve o claudenete.json

Rode depois do empacotar.py. Não envia nada. Os zips precisam estar na release antes de o claudenete.json subir: é por ele
que instala quem não tem o Git.
"""
import getpass, hashlib, json, re, subprocess, sys, zipfile
from pathlib import Path

raiz = Path(__file__).resolve().parent.parent
sys.stdout.reconfigure(encoding="utf-8")


def git(*args):
    return subprocess.run(["git", *args], cwd=raiz, capture_output=True, text=True, encoding="utf-8", check=True).stdout


# Também os novos que ainda não entraram no git: é o que um "git add" levaria.
arquivos = sorted({a for a in git("ls-files", "-z", "--cached", "--others", "--exclude-standard").split("\0") if a and (raiz / a).is_file()})

email = subprocess.run(["git", "config", "user.email"], cwd=raiz, capture_output=True, text=True).stdout.strip()
pessoal = [re.escape(t) for t in {email, email.split("@")[0] + "@", getpass.getuser()} if len(t) > 3 and "noreply" not in t]
suspeito = re.compile("|".join(pessoal + [r"gmail\.com(?!\|)", r"[A-Z]:[\\/]++Users[\\/]++(?!eu\b|\[|\()", r"sk-[\w-]{20}", r"gh[pousr]_\w{20}", r"github_pat_\w",
                                          r"BEGIN [A-Z ]*PRIVATE KEY-", r"(?:senha|password|secret|api_?key)\s*[:=]\s*[\"']\w"]), re.I)
achados = []
for nome in arquivos:
    if nome == "plugin/lancar.py" or nome.startswith(".claude/skills/blender-"):  # as do Blender são de terceiros e citam caminhos de exemplo
        continue
    dados = (raiz / nome).read_bytes()
    for texto in {dados.decode("latin-1"), dados.decode("utf-16-le", "ignore")}:
        achados += [f"{nome}: {m[0]}" for m in suspeito.finditer(texto)]
    if nome.endswith(".png") and re.search(rb"tEXt|iTXt|zTXt|eXIf", dados):
        achados.append(f"{nome}: texto escondido na imagem")
if achados:
    sys.exit("NÃO LANCE:\n" + "\n".join(achados))

# O nome do zip sai do conteúdo, e o conteúdo não depende da data nem da quebra de linha deste computador.
lista = json.loads((raiz / ".claude-plugin/marketplace.json").read_text(encoding="utf-8"))
pronto = raiz / "plugin/pronto"
pronto.mkdir(exist_ok=True)
for item in lista["plugins"]:
    nome = item["name"]
    rascunho = pronto / "plugin.zip"
    with zipfile.ZipFile(rascunho, "w", zipfile.ZIP_DEFLATED) as pacote:
        for arquivo in (a for a in arquivos if a.startswith(f"plugin/{nome}/")):
            pacote.writestr(zipfile.ZipInfo(arquivo.removeprefix("plugin/")), (raiz / arquivo).read_bytes().replace(b"\r\n", b"\n"), zipfile.ZIP_DEFLATED)
    soma = hashlib.sha256(rascunho.read_bytes()).hexdigest()
    zip_do_plugin = rascunho.replace(pronto / f"{nome.replace('claudenete', 'plugin')}-{soma[:12]}.zip")
    release = json.loads((raiz / f"plugin/{nome}/pacote.json").read_text(encoding="utf-8"))["url"].rpartition("/")[0]
    item["source"] = {"source": "archive", "sha256": soma, "url": f"{release}/{zip_do_plugin.name}"}
    print(f"{nome}: {item['source']['url']}")
if "--gravar" in sys.argv:
    (raiz / "claudenete.json").write_text(json.dumps(lista, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
    print("claudenete.json atualizado.")
print(f"{len(arquivos)} arquivos conferidos, nada pessoal.")
