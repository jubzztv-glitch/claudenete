---
name: abrir
description: Abre a Claudenete, o rosto do Claude Code na tela. Na primeira vez, oferece a instalação.
disable-model-invocation: true
allowed-tools:
  - Bash(powershell -NoProfile -ExecutionPolicy Bypass -File "${CLAUDE_PLUGIN_ROOT}/scripts/abrir.ps1")
  - PowerShell(& "${CLAUDE_PLUGIN_ROOT}/scripts/abrir.ps1")
---

Rode uma vez, exatamente como está, o comando da ferramenta que você tiver. Com as duas, use a Bash.

Bash:

```
powershell -NoProfile -ExecutionPolicy Bypass -File "${CLAUDE_PLUGIN_ROOT}/scripts/abrir.ps1"
```

PowerShell:

```
& "${CLAUDE_PLUGIN_ROOT}/scripts/abrir.ps1"
```

Responda em uma ou duas frases, no idioma da pessoa, conforme a primeira palavra da saída:

- `ABRIU`: ela está na tela e na bandeja do Windows.
- `ABRIU_ANTIGA`: ela abriu, mas existe uma versão nova. Diga o tamanho e pergunte se a pessoa quer atualizar.
- `FALTA_INSTALAR`: diga o tamanho do download, a pasta de instalação e que o programa não tem assinatura digital, e pergunte se pode baixar e instalar. **Espere o sim: nunca instale sem ele.**
- `FECHE_ANTES`: peça para a pessoa sair da Claudenete pelo ícone da bandeja (botão direito, Sair) e avisar.
- `NAO_PUBLICADA`: o download ainda não está disponível.
- `DOWNLOAD_FALHOU`: ofereça tentar de novo; continua de onde parou.
- `ARQUIVO_ERRADO`: o arquivo baixado não é o esperado e foi recusado. Não tente contornar.
- `ERRO`: mostre a mensagem.

Depois do sim, para instalar ou atualizar, rode o mesmo comando com `-Instalar` no fim e 10 minutos de limite. Ele também abre a Claudenete.
