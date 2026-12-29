---
name: abrir
description: Abre a Claudenete, o rosto do Claude Code na tela. Na primeira vez, oferece a instalação.
disable-model-invocation: true
allowed-tools:
  - Bash(bash "${CLAUDE_PLUGIN_ROOT}/scripts/abrir.sh")
---

Rode uma vez, exatamente como está:

```
bash "${CLAUDE_PLUGIN_ROOT}/scripts/abrir.sh"
```

Responda em uma ou duas frases, no idioma da pessoa, conforme a primeira palavra da última linha da saída:

- `ABRIU`: ela está na tela e na bandeja do sistema. Depois de instalar, diga também que há um atalho no menu de programas.
- `ABRIU_ANTIGA`: ela abriu, mas existe uma versão nova. Diga o tamanho e pergunte se a pessoa quer atualizar.
- `FALTA_INSTALAR`: diga o tamanho do download, a pasta de instalação, que cria um atalho no menu de programas e que ela passa a abrir junto com o sistema e com o Claude Code (dá para desligar no menu de 3 pontinhos dela), e pergunte se pode baixar e instalar. **Espere o sim: nunca instale sem ele.**
- `FECHE_ANTES`: peça para a pessoa sair da Claudenete pelo ícone da bandeja (Sair) e avisar.
- `NAO_PUBLICADA`: o download ainda não está disponível.
- `DOWNLOAD_FALHOU`: ofereça tentar de novo; continua de onde parou.
- `ARQUIVO_ERRADO`: o arquivo baixado não é o esperado e foi recusado. Não tente contornar.
- `ERRO`: mostre a mensagem.

Depois do sim, para instalar ou atualizar, rode o mesmo comando com `--instalar` no fim e 10 minutos de limite. Ele também abre a Claudenete.
