# Instala no Windows pelos arquivos publicados, numa maquina descartavel (.github/workflows/instalar.yml).
#   testes/instalar.ps1 nenhum|copilot-vscode|codex-pasta|claude     Sem acentos: o PowerShell 5.1 le na codificacao do Windows.
param([string]$Quem)
if ($env:CI -ne 'true') { 'So para maquina descartavel.'; exit 2 }
$env:CLAUDENETE_SIM = '1'
"no PATH: $((Get-Command claude, copilot, codex -ErrorAction SilentlyContinue).Source)"
'.copilot', '.codex' | Where-Object { Test-Path "$HOME\$_" } | ForEach-Object { "ja existe: $_" }
switch ($Quem) {
    'copilot-vscode' { [void](New-Item "$HOME\.vscode\extensions\github.copilot-chat-0.99.0" -ItemType Directory -Force) }
    'codex-pasta' { [void](New-Item "$HOME\.codex" -ItemType Directory -Force) }
    'claude' {
        [void](New-Item "$HOME\.local\bin" -ItemType Directory -Force)
        curl.exe -fsS -o "$HOME\.local\bin\claude.exe" https://downloads.claude.ai/claude-code-releases/2.1.358/win32-x64/claude.exe
    }
}
$falhas = 0
function Caso($nome, $certo) { if ($certo) { "ok    $nome" } else { "FALHA $nome"; $script:falhas++ } }
# Como o irm | iex, e noutro processo: redirecionada aqui dentro, a barra de progresso do curl viraria erro no PowerShell 5.1.
$env:INSTALADOR = (Resolve-Path "$PSScriptRoot\..\instalar.ps1").Path
$registro = Join-Path $env:RUNNER_TEMP 'saida.txt'
cmd /c "powershell -NoProfile -Command ""[IO.File]::ReadAllText(`$env:INSTALADOR) | iex"" > ""$registro"" 2>&1"
$saida = [IO.File]::ReadAllText($registro) -replace '[#\r]+[ #=O.\d%-]*', ''
$saida
$exe = "$env:LOCALAPPDATA\Programs\Claudenete\Claudenete.exe"
if ($Quem -eq 'nenhum') {
    Caso 'sem nenhum agente, explica e nao instala' ($saida -match 'o Copilot nem o Codex neste computador' -and -not (Test-Path $exe))
    exit $falhas
}
$nome = @{ 'copilot-vscode' = '- Copilot: conecte'; 'codex-pasta' = '- Codex: conecte'; 'claude' = '- Claude Code: .* conectado' }[$Quem]
Caso 'diz que esta pronta' ($saida -match 'Pronto!' -and $saida -match $nome)
Caso 'so fala do plugin para quem tem o Claude Code' (($saida -match 'colocar o plugin') -eq ($Quem -eq 'claude'))
Caso 'o app esta no lugar' ((Test-Path $exe) -and (Get-Content "$env:LOCALAPPDATA\Programs\Claudenete\versao.txt") -eq '1.5.0')
$estado = $null
foreach ($vez in 1..40) {
    $estado = curl.exe -s -m 2 -H X-Claudenete:1 http://127.0.0.1:48217/estado
    if ($estado) { break }
    Start-Sleep -Milliseconds 500
}
"estado: $estado"
Caso 'ela abriu e responde' ($estado -match 'Ociosa')
Caso 'nao deixa rascunho' (-not (Get-ChildItem $env:TEMP -Directory | Where-Object Name -match '^claudenete-[0-9a-f]{8}-'))
exit $falhas
