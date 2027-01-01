# Pacotes de animação

Cada personagem pode usar uma pasta própria com `busto.zip` e, opcionalmente, `figurino.zip`. O palco recebe o caminho do busto e o provador usa esse mesmo caminho. O figurino é procurado ao lado do busto, só quando necessário. O app inicia com a Claudenete ao lado do executável. O Claudinei vem do `claudinei.zip`, na mesma pasta, e só aparece na Central quando o arquivo existe. Não há instalação remota.

## Gerar

Para a Claudenete, rode os dois comandos na raiz do projeto. Os dois scripts aceitam uma pasta de saída como argumento. Use a mesma para ambos.

```sh
python personagem/busto/gerar.py
python personagem/busto/guardarroupa.py
```

Para o Claudinei, rode depois o gerador dele. Ele usa as mesmas cenas, mãos, objetos e sequências, com corpo, roupas e cortes próprios.

```sh
python personagem/busto/gerar_claudinei.py
python personagem/busto/gerar_claudinei.py moletom/cafe
```

O segundo exemplo refaz só uma sequência de uma roupa e monta o pacote de novo. No `claudinei.zip` cada combinação é uma imagem completa, em `<corte>-<roupa>/<sequência>/liso_00`. Barba, bigode e sobrancelha não são combinações: ficam em `pelos/<cara>`, e o app os pinta sobre a cara com a cor do cabelo.

O gerador usa um arquivo temporário em disco para manter blocos únicos durante a compilação. Reserve cerca de 2 GB livres além dos renders. O aplicativo abre os ZIPs diretamente, sem extração. Para uma nova espécie, o gerador dela pode chamar `blocos.compactar` com suas próprias sequências e imagens compatíveis com o leitor.

## Converter sem renderizar novamente

O conversor lê a pasta antiga e cria os pacotes em uma pasta separada. O segundo comando compara todas as entradas e mede o tempo de desenho no Windows. A referência deve ser do formato original.

```sh
python personagem/busto/blocos.py personagem/pronto/referencia personagem/pronto/compacto
dotnet run -c Release testes/blocos.cs -- personagem/pronto/referencia personagem/pronto/compacto
```

Para testar a reprodução normal com coques e suéter vinho, execute uma vez por pasta. Feche os demais testes e deixe a máquina ociosa durante a medição.

```sh
dotnet run -c Release testes/peso.cs -- 20 think figurino pasta=personagem/pronto/compacto
```

## Formato 1

As fichas e expressões continuam em entradas convencionais. O arquivo `blocos.json` registra a versão, o lado do bloco e o mapa de nomes lógicos para grupos. Sem índice, o leitor usa diretamente as entradas antigas.

- O Blender produz imagens completas dos cortes. A composição do rosto, as cores e as camadas de oclusão são preservadas. Recortar o cabelo apenas pela silhueta perderia diferenças de sombras e antisserrilhamento no resto da imagem.
- A deduplicação ocorre depois da renderização. O empacotador divide cada camada em blocos de 64 × 64, completa as bordas com zeros e omite blocos zerados. Blocos idênticos na mesma posição são compartilhados entre quadros, sequências e cortes do mesmo ZIP.
- Blocos usados pelo mesmo conjunto de imagens formam uma entrada `b/<id>` comprimida com Deflate. Cada registro contém um índice de posição de 16 bits em ordem little-endian seguido de 16.384 bytes de BGRA pré-multiplicado ou 8.192 bytes para as duas máscaras de roupa.
- O leitor limpa o destino e copia os blocos indicados diretamente para suas posições. Cada pacote mantém um único buffer de trabalho de 16.386 bytes além do índice e das estruturas do ZIP. Não há dependência do quadro anterior ou de outro penteado. Isso permite saltar de animação imediatamente.

Para avaliar uma peça nova, compare o tamanho final e a carga de reprodução. Regiões realmente diferentes, inclusive variações de amostragem do Blender, precisam de dados novos. Manter câmera, iluminação e amostragem consistentes entre variantes tende a favorecer o reaproveitamento. A economia medida para a Claudenete não é uma garantia para outros personagens.

## Referência de desempenho do protótipo

Estes números foram coletados antes de retirar as estampas experimentais. Na beta 1.5.0, o figurino contém apenas os cortes adicionais e ocupa 108.124.506 bytes.

Nos 552 quadros das nove sequências, os 1.177 itens originais do busto e os 2.760 do figurino foram reconstruídos byte por byte. O busto passou de 194.558.373 para 88.645.688 bytes e o figurino de 484.768.257 para 126.730.422 bytes.

Medição local no Windows, em Release, com a janela de 700 pixels, expressão `think`, coques e cardigã. Duas rodadas por formato, em ordem alternada, com três segundos de aquecimento e vinte de reprodução por rodada. O mesmo leitor abre ambos os formatos. Os números abaixo medem o processo de teste, sem os hooks e demais integrações.

| Medida | Original | Blocos |
|---|---:|---:|
| Quadros por segundo | 12 | 12 |
| CPU total média | 0,44% | 0,48% |
| Memória residente média | 131,5 MiB | 139 MiB |
| Memória privada média | 90 MiB | 98,5 MiB |
| Memória dedicada da GPU | 15,7 MiB | 15,7 MiB |
| GPU, média de cada rodada | 1,07% e 0,70% | 2,01% e 0,68% |

Para a GPU, foram somados os contadores de utilização dos motores do processo no Windows, com 16 amostras por rodada. A variação entre execuções foi maior que a diferença das médias. Essa medição curta não permite atribuir a diferença ao formato. O desenho continua usando o mesmo bitmap e a reconstrução dos blocos ocorre na CPU.
