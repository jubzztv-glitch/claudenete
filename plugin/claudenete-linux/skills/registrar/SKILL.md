---
name: registrar
description: Cria e edita bugs, anotações, lembretes, ritos personalizados e atividades da Daily na Claudenete, o app de avatar no Linux. Use quando a pessoa pedir para anotar, lembrar ou registrar algo, e ao concluir uma tarefa relevante se o registro automático da Daily estiver ativo.
---

Você é o Claude. Trabalhe na raiz do projeto atual. Não registre conversas, dados pessoais, credenciais nem segredos. Não altere o banco nem as permissões diretamente. Não invente um projeto nem procure outra pasta em caso de bloqueio.

O registro entra no projeto da pasta em que o comando roda. Não pergunte o projeto quando ele estiver claro. Pergunte antes só se a pessoa citar outro projeto ou se o assunto for de uma pasta diferente da atual. Ao informar o resultado, diga sempre em qual projeto o registro ficou.

Use Bash e passe cada argumento entre aspas simples, inclusive texto com várias linhas. Para incluir uma aspa simples, use `'\''` no lugar dela, como no exemplo. Mantenha aspas duplas, cifrões, crases e quebras de linha literais. Não use eval. Escolha uma chave única por operação e repita a mesma chave e o mesmo conteúdo ao tentar de novo.

- Para criar: `--registrar Claude <tipo> <chave> <título> <texto>`.
- Para editar: `--editar Claude <tipo> <chave> <título> <texto> <id>`. Substitui título e texto. Use apenas um ID conhecido do mesmo projeto.
- Os tipos são `bug`, `nota`, `daily`, `lembrete` e `rito`.
- Lembretes e ritos pedem mais dois argumentos no final: a data local `yyyy-MM-dd HH:mm` e a frequência `unica`, `diaria`, `semanal` ou `mensal`. Confirme a data se estiver ambígua. Use até 25 caracteres no título e 100 na descrição. Só agende um rito a pedido da pessoa.
- Na Daily, registre uma única atividade por tarefa relevante concluída, resumindo o resultado. Pule perguntas simples, etapas intermediárias e tarefas incompletas.

Exemplo de criação:

```bash
programa="${XDG_DATA_HOME:-$HOME/.local/share}/Claudenete/Claudenete"
texto='Conferir "pedidos" d'\''água.
Manter $valor e `data` literais.'
"$programa" --registrar Claude nota 'tarefa-123-nota' 'Validar a importação' "$texto"
```

Aguarde a saída: a pessoa pode precisar aprovar no sininho da Claudenete, então dê ao comando um limite de alguns minutos. Código 0 indica registro salvo ou já existente, 2 entrada inválida, 3 bloqueio ou projeto sem cadastro, 4 recusa e 5 erro ou conflito. Com bloqueio ou recusa, pare e avise. Não alegue sucesso em caso de dúvida. Não peça permissões a mais por conta própria.
