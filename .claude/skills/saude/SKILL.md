---
name: saude
description: Mantém o código da Claudenete saudável - onde pôr código novo, o que é compartilhado com o Linux, o que fica gravado no disco da pessoa, limite de tamanho e a trava que barra arquivo engordando ou dado salvo renomeado. Use antes de escrever, mudar, revisar ou refatorar qualquer C# deste projeto.
---

# Saúde do código

`Trabalho.cs` passa de 800 linhas de código e `Caderno.cs` de 500. Cada entrega que soma "só mais um pouco" neles aumenta a chance de um conserto quebrar outra página.

## Antes de escrever: onde isto mora?

Pare na primeira que servir:

1. **Já existe?** Procure antes de criar. Botão, campo, seletor, cartão e calendário da Central já têm função pronta.
2. **Decide o momento ou o movimento?** `Humor` e `Atuacao`, sem janela e com a hora vindo de fora.
3. **Lê ou grava registro?** `Caderno` ou `RitosDados`. A página só chama.
4. **É uma página da Central?** Arquivo próprio (`Agenda.cs`, `Daily.cs`, `Armazenamento.cs`), nunca mais um pedaço do `Trabalho.cs`.
5. **Vale nos dois sistemas?** Os arquivos de `app/` usados no Linux estão listados em `linux/Claudenete.csproj`. Mexeu num deles, compile os dois.

## Regras que já custaram bug

Todas de 01/01/2027, com teste em `testes/Trabalho/Revisao.cs`.

- **O que roda sozinho não mexe na mensagem da pessoa.** Relógio e `Activated` usam `Sincronizar`. `Tentar` é só para clique: ele apaga o aviso anterior, e "Backup restaurado" sumia em 2 segundos.
- **Rito sem projeto vale para todos.** Filtro por projeto inclui `Projeto == 0`, senão o rito padrão reaparece e a conta muda.
- **`Origem` é quem criou, não quem mexeu.** Para dizer quem fez, use `UltimoAutor`.
- **Página que troca o título deixa quem vem depois com ele.** Cada lista define o próprio.
- **Edição só prende a pessoa se algo mudou.** O `concluir` compara antes de recusar.
- **Salvar em lote não para num item.** Um rito sem datas impedia trocar a semana inteira.

## Dados da pessoa

Config e registros são JSON. Campo renomeado vira campo vazio, e enum é gravado como número: valor novo só no fim. Mudou a estrutura do banco, suba `user_version`, faça a cópia antes da migração e teste abrindo um banco da versão anterior.

## Desempenho

O `Palco` desenha a 12 quadros por segundo o dia todo: nada de alocar por quadro. `Itens()` lê e interpreta todos os registros, então chame uma vez por atualização e passe a lista adiante.

## A trava

```
python .claude/skills/saude/saude.py            confere; sai com erro se algo piorou
python .claude/skills/saude/saude.py --lista    arquivos acima do limite
python .claude/skills/saude/saude.py --baixar   depois de uma limpeza, aperta os tetos e registra campos novos
```

Ela barra: arquivo acima de 400 linhas **de código** (comentário não conta), relógio lido onde a hora vem de fora, `catch` vazio novo, cor nova escrita no C# e campo gravado que sumiu ou enum fora de ordem.

- Os números de hoje são o teto: quem já passou só pode diminuir. Nunca suba um teto do `tetos.json` sem o ok do Jubs.
- Se o teto barrar um conserto pequeno num arquivo gigante, tire dali um assunto inteiro para um arquivo próprio.

## Conferir

`dotnet run --project testes/Trabalho` (com `base`, `revisao` ou `sugestoes` depois de `--`, roda só aquela parte; as três podem rodar ao mesmo tempo) e os `dotnet run testes/<nome>.cs` (humor, atuacao, chacoalho, piscada, fala, projetos, perfis, figurino). Depois `dotnet build linux`. As fotos das telas saem em `testes/Trabalho/bin/Debug/net10.0-windows`: olhe as que mudaram.

Refatoração não muda comportamento e vai em entrega separada.
