# Instala ou atualiza a Claudenete: o plugin no Claude Code e o app. Não precisa do Git nem de administrador. No PowerShell:
#   irm https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.ps1 | iex
& {
    $ErrorActionPreference = 'Stop'
    $lista = 'https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/claudenete.json'
    $plugin = 'claudenete@claudenete'

    $minima = [version]'2.1.260'  # as mais antigas recusam os hooks do plugin

    # O instalado pela pessoa, o da extensão do VS Code e parecidos, e o do app do Claude (em três lugares, conforme a versão dele).
    # Quem tem mais de um pode ter esquecido um velho para trás: vale o mais novo.
    function Find-Claude {
        $ErrorActionPreference = 'Continue'
        $lugares = @("$HOME\.local\bin\claude.exe") +
            ('.vscode', '.vscode-insiders', '.cursor', '.windsurf' | ForEach-Object { "$HOME\$_\extensions\anthropic.claude-code-*\resources\native-binary\claude.exe" }) +
            ("$env:LOCALAPPDATA\Claude-Data\claude_*", "$env:APPDATA\Claude", "$env:LOCALAPPDATA\Packages\Claude_*\LocalCache\Roaming\Claude" |
                ForEach-Object { "$_\claude-code\*\claude.exe"; "$_\claude-code\*\*\claude.exe" })
        $achados = @(Get-Command claude -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source)
        foreach ($lugar in $lugares) {
            $achados += Get-ChildItem $lugar -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName
        }
        $achados | Where-Object { $_ } | Select-Object -Unique | ForEach-Object {
            if ("$(& $_ --version 2>$null)" -match '^\s*(\d+\.\d+\.\d+)') { [pscustomobject]@{ Caminho = $_; Versao = [version]$Matches[1] } }
        } | Sort-Object Versao | Select-Object -Last 1
    }

    # Sem --json, que só existe nas versões novas: o que vale é o código de saída.
    function Invoke-Plugin {
        $ErrorActionPreference = 'Continue'  # com Stop, o PowerShell 5.1 para no primeiro aviso escondido
        $texto = (& $claude plugin @args 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -notmatch '^(\s*|System\.Management\.Automation\.RemoteException)$' }) -join "`n"
        [pscustomobject]@{ Deu = $LASTEXITCODE -eq 0; Texto = $texto.Trim() }
    }

    function Assert-Plugin($feito) {
        if (-not $feito.Deu) { throw "O Claude Code não conseguiu instalar o plugin. Ele disse:`n$($feito.Texto)" }
    }

    function Install-Plugin {
        $conhecidos = & $claude plugin marketplace list --json | Out-String | ConvertFrom-Json
        $feito = $null
        if ($conhecidos | Where-Object { $_.name -eq 'claudenete' }) {
            $feito = Invoke-Plugin marketplace update claudenete
            # Quem instalou do jeito antigo depende do Git para atualizar. Se ele falhar, começa de novo pelo endereço.
            if (-not $feito.Deu) { [void](Invoke-Plugin marketplace remove claudenete); $feito = $null }
        }
        if (-not $feito) { Assert-Plugin (Invoke-Plugin marketplace add $lista) }
        foreach ($acao in 'install', 'update') { Assert-Plugin (Invoke-Plugin $acao $plugin) }
        $todos = & $claude plugin list --json | Out-String | ConvertFrom-Json
        $pasta = ($todos | Where-Object { $_.id -eq $plugin -and $_.installPath } | Select-Object -First 1).installPath
        if (-not $pasta) { throw 'O plugin foi instalado, mas não achei a pasta dele. Rode este comando de novo.' }
        $pasta
    }

    $antes = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.Encoding]::UTF8  # o Claude Code escreve assim, e a pasta da pessoa pode ter acento
        Write-Host "`nClaudenete, um rosto para o Claude Code, o Codex e o Copilot`n" -ForegroundColor Cyan
        if (-not [Environment]::Is64BitOperatingSystem) { throw 'Ela precisa do Windows de 64 bits.' }
        $achado = Find-Claude
        if (-not $achado) { throw 'Não achei o Claude Code neste computador. Instale, abra uma conversa nele uma vez e rode este comando de novo.' }
        if ($achado.Versao -lt $minima) {
            throw "O seu Claude Code é o $($achado.Versao), e ela precisa do $minima ou mais novo. Atualize e rode este comando de novo:`n" +
                "  - no terminal: claude update`n" +
                "  - no VS Code: aba Extensões, Claude Code, Atualizar`n" +
                "  - no app do Claude: atualize o app e abra uma conversa do Claude Code nele`n" +
                "Achei esse em $($achado.Caminho)"
        }
        $claude = $achado.Caminho

        Write-Host 'Este instalador vai:'
        Write-Host '  - colocar o plugin da Claudenete no seu Claude Code;'
        Write-Host "  - baixar o app, cerca de 440 MB, para $env:LOCALAPPDATA\Programs\Claudenete;"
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
            'ABRIU*' { Write-Host "`nPronto! Ela já está na sua tela." -ForegroundColor Green
                Write-Host "`nPara ela acompanhar o seu trabalho:"
                Write-Host '  - Claude Code: já está conectado. Comece uma conversa nova.'
                Write-Host '  - Codex e Copilot: conecte na Central dela, em Agentes > Conexões, e depois comece uma conversa nova.' }
            'DOWNLOAD_FALHOU*' { throw 'O download parou no meio. Rode o mesmo comando de novo: ele continua de onde parou.' }
            'ARQUIVO_ERRADO*' { throw 'O arquivo baixado não é o esperado e foi recusado. Rode o mesmo comando de novo.' }
            default { throw "Não consegui instalar o app: $_" }
        }
    }
    catch { Write-Host "`n$($_.Exception.Message)" -ForegroundColor Yellow }
    finally { [Console]::OutputEncoding = $antes }
}
