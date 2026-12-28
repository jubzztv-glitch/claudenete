# Instala ou atualiza a Claudenete: o plugin no Claude Code e o app. Não precisa do Git nem de administrador. No PowerShell:
#   irm https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.ps1 | iex
& {
    $ErrorActionPreference = 'Stop'
    $lista = 'https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/claudenete.json'
    $plugin = 'claudenete@claudenete'

    # O instalado pela pessoa, o da extensão do VS Code e parecidos, e o do app do Claude (em três lugares, conforme a versão dele).
    function Find-Claude {
        $comando = Get-Command claude -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($comando) { return $comando.Source }
        $lugares = @("$HOME\.local\bin\claude.exe") +
            ('.vscode', '.vscode-insiders', '.cursor', '.windsurf' | ForEach-Object { "$HOME\$_\extensions\anthropic.claude-code-*\resources\native-binary\claude.exe" }) +
            ("$env:LOCALAPPDATA\Claude-Data\claude_*", "$env:APPDATA\Claude", "$env:LOCALAPPDATA\Packages\Claude_*\LocalCache\Roaming\Claude" |
                ForEach-Object { "$_\claude-code\*\claude.exe"; "$_\claude-code\*\*\claude.exe" })
        foreach ($lugar in $lugares) {
            $achado = Get-ChildItem $lugar -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
            if ($achado) { return $achado.FullName }
        }
    }

    # Devolve o resultado que o Claude Code escreve na última linha. A mensagem de erro já vem nele.
    function Invoke-Plugin {
        $ErrorActionPreference = 'Continue'  # com Stop, o PowerShell 5.1 para no primeiro aviso escondido
        $linhas = @(& $claude plugin @args --json 2>$null)
        $linhas[-1] | ConvertFrom-Json
    }

    function Install-Plugin {
        $conhecidos = & $claude plugin marketplace list --json | Out-String | ConvertFrom-Json
        $feito = $null
        if ($conhecidos | Where-Object { $_.name -eq 'claudenete' }) {
            $feito = Invoke-Plugin marketplace update claudenete
            # Quem instalou do jeito antigo depende do Git para atualizar. Se ele falhar, começa de novo pelo endereço.
            if ($feito.outcome -eq 'failed') { [void](Invoke-Plugin marketplace remove claudenete); $feito = $null }
        }
        if (-not $feito) { $feito = Invoke-Plugin marketplace add $lista }
        if ($feito.outcome -eq 'failed') { throw $feito.message }
        foreach ($acao in 'install', 'update') {
            $feito = Invoke-Plugin $acao $plugin
            if ($feito.outcome -eq 'failed') { throw $feito.message }
        }
        $todos = & $claude plugin list --json | Out-String | ConvertFrom-Json
        ($todos | Where-Object { $_.id -eq $plugin -and $_.installPath } | Select-Object -First 1).installPath
    }

    $antes = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.Encoding]::UTF8  # o Claude Code escreve assim, e a pasta da pessoa pode ter acento
        Write-Host "`nClaudenete, um rosto para o Claude Code`n" -ForegroundColor Cyan
        if (-not [Environment]::Is64BitOperatingSystem) { throw 'Ela precisa do Windows de 64 bits.' }
        $claude = Find-Claude
        if (-not $claude) { throw 'Não achei o Claude Code neste computador. Instale, abra uma conversa nele uma vez e rode este comando de novo.' }

        Write-Host 'Este instalador vai:'
        Write-Host '  - colocar o plugin da Claudenete no seu Claude Code;'
        Write-Host "  - baixar o app, cerca de 260 MB, para $env:LOCALAPPDATA\Programs\Claudenete;"
        Write-Host '  - criar atalhos no menu Iniciar e na área de trabalho.'
        Write-Host "`nEla passa a abrir junto com o Windows e com o Claude Code. Dá para desligar no menu de 3 pontinhos dela."
        Write-Host "O programa não tem assinatura digital.`n"
        if ((Read-Host 'Continuar? (S/N)') -notmatch '^\s*s') { Write-Host 'Nada foi instalado.'; return }

        Write-Host "`n1 de 2: plugin..."
        $pasta = Install-Plugin
        $abrir = Join-Path $pasta 'scripts\abrir.ps1'
        Write-Host '2 de 2: app...'
        while ($true) {
            $saida = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $abrir -Instalar -Progresso)
            if ($saida[-1] -notlike 'FECHE_ANTES*') { break }
            [void](Read-Host 'A Claudenete está aberta. Saia dela pelo ícone perto do relógio (botão direito, Sair) e aperte Enter')
        }
        switch -Wildcard ($saida[-1]) {
            'ABRIU*' { Write-Host "`nPronto! Ela já está na sua tela. Comece uma conversa nova no Claude Code para ela acompanhar." -ForegroundColor Green }
            'DOWNLOAD_FALHOU*' { throw 'O download parou no meio. Rode o mesmo comando de novo: ele continua de onde parou.' }
            'ARQUIVO_ERRADO*' { throw 'O arquivo baixado não é o esperado e foi recusado. Rode o mesmo comando de novo.' }
            default { throw "Não consegui instalar o app: $_" }
        }
    }
    catch { Write-Host "`n$($_.Exception.Message)" -ForegroundColor Yellow }
    finally { [Console]::OutputEncoding = $antes }
}
