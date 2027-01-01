"""Faz o pacote que o plugin instala: o app completo, com o .NET e as animações.

    python plugin/empacotar.py

Sai em plugin/pronto, fora do git, e anota tamanho, SHA-256 e endereço em plugin/claudenete/pacote.json. A versão vem do
app/Claudenete.csproj. Compila numa pasta temporária, então a Claudenete pode ficar aberta.
"""
import hashlib, json, os, re, shutil, subprocess, tempfile, zipfile
from pathlib import Path

raiz = Path(__file__).resolve().parent.parent
projeto = raiz / "app" / "Claudenete.csproj"
versao = re.search(r"<Version>(.+?)</Version>", projeto.read_text(encoding="utf-8"))[1]
destino = raiz / "plugin" / "pronto" / f"Claudenete-{versao}.zip"
destino.parent.mkdir(exist_ok=True)

with tempfile.TemporaryDirectory() as temp:
    pasta = Path(temp) / "app"
    subprocess.run(["dotnet", "publish", projeto, "-c", "Release", "-r", "win-x64", "--self-contained", "-p:DebugType=none",
                    "--artifacts-path", Path(temp) / "obra", "-o", pasta], check=True)
    for nome in ("busto.zip", "claudinei.zip"):
        if not (pasta / nome).exists():
            raise SystemExit(f"O {nome} não entrou no pacote.")
    # O .NET vai junto, e a licença dele pede que o aviso acompanhe.
    nuget = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))
    (pasta / "licencas").mkdir()
    for parte in json.loads((pasta / "Claudenete.runtimeconfig.json").read_text(encoding="utf-8"))["runtimeOptions"]["includedFrameworks"]:
        origem = nuget / f"{parte['name']}.runtime.win-x64".lower() / parte["version"]
        avisos = [a for a in origem.iterdir() if a.name.upper().startswith(("LICENSE", "THIRD-PARTY"))]
        if not avisos:
            raise SystemExit(f"Faltou a licença de {parte['name']}.")
        for aviso in avisos:
            shutil.copyfile(aviso, pasta / "licencas" / f"{parte['name']}-{aviso.stem}.txt")
    for nome in ("LICENSE", "PERSONAGEM.md"):
        shutil.copyfile(next(p for p in (raiz / "publico" / nome, raiz / nome) if p.exists()), pasta / "licencas" / f"Claudenete-{nome}")
    with zipfile.ZipFile(destino, "w", zipfile.ZIP_DEFLATED) as pacote:
        for arquivo in sorted(p for p in pasta.rglob("*") if p.is_file()):
            jeito = zipfile.ZIP_STORED if arquivo.suffix == ".zip" else zipfile.ZIP_DEFLATED
            pacote.write(arquivo, arquivo.relative_to(pasta), jeito)

with destino.open("rb") as f:
    soma = hashlib.file_digest(f, "sha256").hexdigest()
ficha = raiz / "plugin" / "claudenete" / "pacote.json"
dados = json.loads(ficha.read_text(encoding="utf-8"))
dados |= {"versao": versao, "mb": round(destino.stat().st_size / 1e6), "sha256": soma,
          "url": f"https://github.com/jubzztv-glitch/claudenete/releases/download/v{versao}/{destino.name}"}
ficha.write_text(json.dumps(dados, indent=2) + "\n", encoding="utf-8", newline="\n")
print(destino, dados)
