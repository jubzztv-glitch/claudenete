---
name: claudenete-registrar
description: Cria e edita bugs, anotações, lembretes, ritos personalizados e atividades da Daily na Claudenete, o app de avatar no Windows. Use quando a pessoa pedir para anotar, lembrar ou registrar algo, e ao concluir uma tarefa relevante se o registro automático da Daily estiver ativo.
---

Você é o {AGENTE}. Trabalhe na raiz do projeto atual. Não registre conversas, dados pessoais, credenciais nem segredos. Não altere o banco nem as permissões diretamente. Não invente um projeto nem procure outra pasta em caso de bloqueio.

O registro entra no projeto da pasta em que o comando roda. Não pergunte o projeto quando ele estiver claro. Pergunte antes só se a pessoa citar outro projeto ou se o assunto for de uma pasta diferente da atual. Ao informar o resultado, diga sempre em qual projeto o registro ficou.

Use o PowerShell, com argumentos separados e texto entre aspas simples. Dentro do texto, dobre as aspas simples e não use aspas duplas. Escolha uma chave única por operação e repita a mesma chave e o mesmo conteúdo ao tentar de novo.
{SANDBOX}
- Para criar: `--registrar {AGENTE} <tipo> <chave> <título> <texto>`.
- Para editar: `--editar {AGENTE} <tipo> <chave> <título> <texto> <id>`. Substitui título e texto. Use apenas um ID conhecido do mesmo projeto.
- Os tipos são `bug`, `nota`, `daily`, `lembrete` e `rito`.
- Lembretes e ritos pedem mais dois argumentos no final: a data local `yyyy-MM-dd HH:mm` e a frequência `unica`, `diaria`, `semanal` ou `mensal`. Confirme a data se estiver ambígua. Use até 25 caracteres no título e 100 na descrição. Só agende um rito a pedido da pessoa.
- Na Daily, registre uma única atividade por tarefa relevante concluída, resumindo o resultado. Pule perguntas simples, etapas intermediárias e tarefas incompletas.

Exemplo:

```powershell
& '{PROGRAMA}' --registrar {AGENTE} nota 'tarefa-123-nota' 'Validar a importação' 'Conferir o tratamento de pedidos duplicados.' | Out-Null
$LASTEXITCODE
```

Aguarde a saída: a pessoa pode precisar aprovar no sininho da Claudenete, então dê ao comando um limite de alguns minutos. Código 0 indica registro salvo ou já existente, 2 entrada inválida, 3 bloqueio ou projeto sem cadastro, 4 recusa e 5 erro ou conflito. Com bloqueio ou recusa, pare e avise. Não alegue sucesso em caso de dúvida. Não peça permissões a mais por conta própria.
