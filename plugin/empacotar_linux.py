"""Faz o pacote que o plugin de Linux instala: o app completo, com o .NET e as animações.

    python plugin/empacotar_linux.py

Roda no Windows ou no Linux. Sai em plugin/pronto, fora do git, e anota tamanho, SHA-256 e endereço em
plugin/claudenete-linux/pacote.json. A versão vem do linux/Claudenete.csproj.
"""
import gzip, hashlib, json, os, re, shutil, subprocess, tarfile, tempfile
from pathlib import Path

raiz = Path(__file__).resolve().parent.parent
projeto = raiz / "linux" / "Claudenete.csproj"
versao = re.search(r"<Version>(.+?)</Version>", projeto.read_text(encoding="utf-8"))[1]
destino = raiz / "plugin" / "pronto" / f"Claudenete-linux-{versao}.tar.gz"
destino.parent.mkdir(exist_ok=True)

with tempfile.TemporaryDirectory() as temp:
    pasta = Path(temp) / "app"
    subprocess.run(["dotnet", "publish", projeto, "-c", "Release", "-r", "linux-x64", "--self-contained", "-p:DebugType=none",
                    "--artifacts-path", Path(temp) / "obra", "-o", pasta], check=True)
    for nome in ("busto.zip", "claudinei.zip"):
        if not (pasta / nome).exists():
            raise SystemExit(f"O {nome} não entrou no pacote.")
    shutil.copyfile(raiz / "linux" / "claudenete.png", pasta / "claudenete.png")
    # O .NET vai junto, e a licença dele pede que o aviso acompanhe.
    nuget = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))
    (pasta / "licencas").mkdir()
    for parte in json.loads((pasta / "Claudenete.runtimeconfig.json").read_text(encoding="utf-8"))["runtimeOptions"]["includedFrameworks"]:
        origem = nuget / f"{parte['name']}.runtime.linux-x64".lower() / parte["version"]
        avisos = [a for a in origem.iterdir() if a.name.upper().startswith(("LICENSE", "THIRD-PARTY"))]
        if not avisos:
            raise SystemExit(f"Faltou a licença de {parte['name']}.")
        for aviso in avisos:
            shutil.copyfile(aviso, pasta / "licencas" / f"{parte['name']}-{aviso.stem}.txt")
    for nome in ("LICENSE", "PERSONAGEM.md"):
        shutil.copyfile(next(p for p in (raiz / "publico" / nome, raiz / nome) if p.exists()), pasta / "licencas" / f"Claudenete-{nome}")

    def arrumar(ficha):
        # Feito no Windows, o arquivo não sabe quem é programa; e a data e o dono não interessam.
        ficha.mode = 0o755 if ficha.isdir() or Path(ficha.name).name in ("Claudenete", "createdump") else 0o644
        ficha.uid = ficha.gid = ficha.mtime = 0
        ficha.uname = ficha.gname = ""
        return ficha

    with destino.open("wb") as cru, gzip.GzipFile(fileobj=cru, mode="wb", filename="", mtime=0, compresslevel=6) as aperto, tarfile.open(fileobj=aperto, mode="w") as pacote:
        for arquivo in sorted(p for p in pasta.rglob("*") if p.is_file()):
            pacote.add(arquivo, arquivo.relative_to(pasta).as_posix(), filter=arrumar)

with destino.open("rb") as f:
    soma = hashlib.file_digest(f, "sha256").hexdigest()
ficha = raiz / "plugin" / "claudenete-linux" / "pacote.json"
dados = {"versao": versao, "mb": round(destino.stat().st_size / 1e6), "sha256": soma,
         "url": f"https://github.com/jubzztv-glitch/claudenete/releases/download/linux-v{versao}/{destino.name}"}
ficha.write_text(json.dumps(dados, indent=2) + "\n", encoding="utf-8", newline="\n")
print(destino, dados)
