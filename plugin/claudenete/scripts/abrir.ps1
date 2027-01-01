# Abre a Claudenete. Com -Instalar, baixa e instala antes. A primeira palavra da saida diz ao Claude o que houve
# (ver skills/abrir/SKILL.md). Sem acentos: o PowerShell 5.1 le este arquivo na codificacao do Windows.
param(
    [switch]$Instalar,
    [switch]$Progresso,  # mostra o andamento do download, para quem esta olhando
    [string]$Pacote  # um .zip deste PC, no lugar do download
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$info = Get-Content (Join-Path (Split-Path $PSScriptRoot) 'pacote.json') -Raw | ConvertFrom-Json
$casa = Join-Path $env:LOCALAPPDATA 'Programs\Claudenete'
$exe = Join-Path $casa 'Claudenete.exe'
$marca = Join-Path $casa 'versao.txt'  # escrita por ultimo: sem ela, a instalacao parou no meio
$instalada = if ((Test-Path $marca) -and (Test-Path $exe)) { (Get-Content $marca -Raw).Trim() }

# Se a pessoa apagar o da area de trabalho, uma atualizacao nao traz de volta.
function Add-Atalhos {
    $iniciar = Join-Path ([Environment]::GetFolderPath('Programs')) 'Claudenete.lnk'
    $lugares = @($iniciar)
    if (-not (Test-Path $iniciar)) { $lugares += Join-Path ([Environment]::GetFolderPath('Desktop')) 'Claudenete.lnk' }
    $shell = New-Object -ComObject WScript.Shell
    foreach ($lugar in $lugares) {
        $atalho = $shell.CreateShortcut($lugar)
        $atalho.TargetPath = $exe
        $atalho.WorkingDirectory = $casa
        $atalho.Description = 'Claudenete, um rosto para o Claude Code'
        $atalho.Save()
    }
}

# Sem o Get-FileHash: ele some quando este PowerShell herda os modulos do PowerShell 7.
function Get-Soma($arquivo) {
    $dados = [IO.File]::OpenRead($arquivo)
    $conta = [Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($conta.ComputeHash($dados)).Replace('-', '') } finally { $dados.Dispose(); $conta.Dispose() }
}

function Install-Pacote {
    if (-not $info.sha256) { return 'NAO_PUBLICADA' }
    if (Get-Process Claudenete -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) { return 'FECHE_ANTES' }

    $zip = $Pacote
    if (-not $zip) {
        if ($info.url -notlike 'https://*') { return 'NAO_PUBLICADA' }
        $zip = Join-Path $env:TEMP "Claudenete-$($info.sha256.Substring(0, 12)).zip"
        # Se cair no meio, a proxima tentativa continua de onde parou.
        if (-not (Test-Path $zip) -or (Get-Soma $zip) -ne $info.sha256) {
            $jeito = if ($Progresso) { '--progress-bar' } else { '-sS' }
            & "$env:SystemRoot\System32\curl.exe" $jeito -L --fail --proto-redir '=https' -C - -o $zip $info.url
            if ($LASTEXITCODE -ne 0) { return "DOWNLOAD_FALHOU codigo $LASTEXITCODE" }
        }
    }
    if ((Get-Soma $zip) -ne $info.sha256) {
        if (-not $Pacote) { Remove-Item $zip }
        return 'ARQUIVO_ERRADO'
    }

    $nova = "$casa.nova"
    if (Test-Path $nova) { Remove-Item $nova -Recurse -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $nova)
    # Troca so o que esta dentro: um programa aberto por ela pode estar com a pasta em uso. As tentativas dao tempo
    # de o Windows soltar os arquivos de quem acabou de fechar.
    [void](New-Item $casa -ItemType Directory -Force)
    if (Test-Path $marca) { Remove-Item $marca }
    for ($vez = 1; ; $vez++) {
        try { Get-ChildItem $casa -Force | Remove-Item -Recurse -Force; break }
        catch { if ($vez -ge 10) { throw }; Start-Sleep -Milliseconds 500 }
    }
    Get-ChildItem $nova -Force | Move-Item -Destination $casa
    Remove-Item $nova
    Set-Content $marca $info.versao -Encoding ASCII
    if (-not $Pacote) { Remove-Item $zip }
}

try {
    if ($Instalar -and ($Pacote -or $instalada -ne $info.versao)) {
        $problema = Install-Pacote
        if ($problema) { $problema; exit }
        $instalada = $info.versao
        try { Add-Atalhos } catch { "SEM_ATALHO $($_.Exception.Message)" }  # o app funciona sem ele
    }
    if (-not $instalada) { "FALTA_INSTALAR $($info.mb) MB em $casa"; exit }
    # Num PowerShell de administrador ela herdaria isso, e as aberturas seguintes, sem ele, nao a enxergariam. O explorer
    # abre como a pessoa.
    $eu = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
    if ($eu.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { & "$env:SystemRoot\explorer.exe" $exe }
    else { Start-Process $exe -WorkingDirectory $casa }
    if ($instalada -ne $info.versao) { "ABRIU_ANTIGA $instalada, existe a $($info.versao), $($info.mb) MB" } else { "ABRIU $instalada" }
}
catch { "ERRO $($_.Exception.Message)" }
