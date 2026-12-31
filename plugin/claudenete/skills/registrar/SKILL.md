---
name: registrar
description: Registra um bug ou uma anotação do projeto na Central da Claudenete para Windows quando a pessoa solicita ou quer manter um registro de trabalho.
---

Use somente para criar um item concreto no projeto atual. Não registre toda a conversa, dados pessoais, credenciais nem segredos. Não altere o banco ou as permissões diretamente. Não invente um projeto nem procure outra pasta se houver bloqueio.

Na raiz do projeto em PowerShell 7 no Windows, use o executável local com seis argumentos separados. Substitua as variáveis por texto literal seguro, sem executar o conteúdo. Use uma chave estável por solicitação, preservada em tentativas repetidas. Escolha bug ou nota. A Claudenete controla a autorização e, se configurada, mostra a confirmação ao usuário.

```powershell
$tipo = 'bug'
$chave = 'pedido-123'
$titulo = 'Título curto'
$texto = 'Descrição'
& "$env:LOCALAPPDATA\Programs\Claudenete\Claudenete.exe" --registrar Claude $tipo $chave $titulo $texto | Out-Null
$LASTEXITCODE
```

Aguarde a saída. Código 0 indica registro salvo ou já existente. Código 2 indica entrada inválida, 3 indica bloqueio ou projeto sem cadastro, 4 indica recusa e 5 indica erro ou conflito. Se houver bloqueio ou recusa, pare. Informe o resultado sem alegar sucesso em caso de dúvida. Não solicite permissões adicionais automaticamente.
