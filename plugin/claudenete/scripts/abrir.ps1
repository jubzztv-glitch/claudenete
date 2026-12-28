# Abre a Claudenete. Com -Instalar, baixa e instala antes. A primeira palavra da saida diz ao Claude o que houve
# (ver skills/abrir/SKILL.md). Sem acentos: o PowerShell 5.1 le este arquivo na codificacao do Windows.
param(
    [switch]$Instalar,
    [string]$Pacote  # um .zip deste PC, no lugar do download
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$info = Get-Content (Join-Path (Split-Path $PSScriptRoot) 'pacote.json') -Raw | ConvertFrom-Json
$casa = Join-Path $env:LOCALAPPDATA 'Programs\Claudenete'
$exe = Join-Path $casa 'Claudenete.exe'
$marca = Join-Path $casa 'versao.txt'  # escrita por ultimo: sem ela, a instalacao parou no meio
$instalada = if ((Test-Path $marca) -and (Test-Path $exe)) { (Get-Content $marca -Raw).Trim() }

function Install-Pacote {
    if (-not $info.sha256) { return 'NAO_PUBLICADA' }
    if (Get-Process Claudenete -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) { return 'FECHE_ANTES' }

    $zip = $Pacote
    if (-not $zip) {
        if ($info.url -notlike 'https://*') { return 'NAO_PUBLICADA' }
        $zip = Join-Path $env:TEMP "Claudenete-$($info.sha256.Substring(0, 12)).zip"
        # Se cair no meio, a proxima tentativa continua de onde parou.
        if (-not (Test-Path $zip) -or (Get-FileHash $zip -Algorithm SHA256).Hash -ne $info.sha256) {
            & "$env:SystemRoot\System32\curl.exe" -sS -L --fail --proto-redir '=https' -C - -o $zip $info.url
            if ($LASTEXITCODE -ne 0) { return "DOWNLOAD_FALHOU codigo $LASTEXITCODE" }
        }
    }
    if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $info.sha256) {
        if (-not $Pacote) { Remove-Item $zip }
        return 'ARQUIVO_ERRADO'
    }

    $nova = "$casa.nova"
    if (Test-Path $nova) { Remove-Item $nova -Recurse -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $nova)
    if (Test-Path $casa) { Remove-Item $casa -Recurse -Force }
    Move-Item $nova $casa
    Set-Content $marca $info.versao -Encoding ASCII
    if (-not $Pacote) { Remove-Item $zip }
}

try {
    if ($Instalar) {
        $problema = Install-Pacote
        if ($problema) { $problema; exit }
        $instalada = $info.versao
    }
    if (-not $instalada) { "FALTA_INSTALAR $($info.mb) MB em $casa"; exit }
    Start-Process $exe -WorkingDirectory $casa
    if ($instalada -ne $info.versao) { "ABRIU_ANTIGA $instalada, existe a $($info.versao), $($info.mb) MB" } else { "ABRIU $instalada" }
}
catch { "ERRO $($_.Exception.Message)" }
