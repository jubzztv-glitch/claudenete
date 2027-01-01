---
name: registrar
description: Cria e edita bugs, anotações, lembretes, ritos personalizados e atividades da Daily na Claudenete para Windows. Use também ao concluir uma tarefa relevante quando o hook da Claudenete solicitar registro automático.
---

Trabalhe na raiz do projeto atual. Não registre conversas, dados pessoais, credenciais nem segredos. Não altere o banco ou as permissões diretamente. Não invente um projeto nem procure outra pasta em caso de bloqueio.

O registro entra no projeto da pasta em que o comando roda. Não pergunte o projeto quando ele estiver claro. Pergunte antes de registrar só se a pessoa citar outro projeto ou se o assunto for de uma pasta diferente da atual. Ao informar o resultado, diga sempre em qual projeto o registro ficou, porque a Central pode estar aberta em outro.

Use a CLI em PowerShell 7 com argumentos separados e texto literal seguro. Escolha uma chave única por operação e reutilize a mesma chave e o mesmo conteúdo nas tentativas repetidas. A Claudenete verifica a pasta e as permissões e pode aguardar confirmação.

- Para criação, use `--registrar Claude <tipo> <chave> <título> <texto>`.
- Para edição, use `--editar Claude <tipo> <chave> <título> <texto> <id>`. Substitui título e texto. Use apenas um ID conhecido do mesmo projeto.
- Os tipos são `bug`, `nota`, `daily`, `lembrete` e `rito`. Para lembretes e ritos personalizados, acrescente dois argumentos ao final, a data local `yyyy-MM-dd HH:mm` e a frequência `unica`, `diaria`, `semanal` ou `mensal`. Confirme a data se estiver ambígua. Use até 25 caracteres no título e 100 na descrição desses avisos. Só agende um rito personalizado a pedido da pessoa. Ele exige permissão em Ritos e Lembretes e não altera os horários globais de Daily, almoço ou fim de expediente.
- Com a instrução de registro automático da Daily ativa, registre uma única atividade por tarefa relevante concluída. Resuma o resultado. Pule perguntas simples, etapas intermediárias e tarefas incompletas. Respeite a preferência da pessoa se pedir para não registrar. As atividades novas usam a data local de hoje.

Exemplo de uma atividade da Daily em PowerShell.

```powershell
$tipo = 'daily'
$chave = 'tarefa-123-entrega'
$titulo = 'Validei a importação de pedidos'
$texto = 'Conferi o tratamento de pedidos duplicados.'
& "$env:LOCALAPPDATA\Programs\Claudenete\Claudenete.exe" --registrar Claude $tipo $chave $titulo $texto | Out-Null
$LASTEXITCODE
```

Aguarde a saída. Código 0 indica registro salvo ou já existente. Código 2 indica entrada inválida, 3 indica bloqueio ou projeto sem cadastro, 4 indica recusa e 5 indica erro ou conflito. Se houver bloqueio ou recusa, pare. Informe o resultado sem alegar sucesso em caso de dúvida. Não solicite permissões adicionais automaticamente.
