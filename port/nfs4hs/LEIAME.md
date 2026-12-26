# Need for Speed: High Stakes (recompilado) no TrimUI Smart Pro

(English: README.md)

Experimental. Testado num Smart Pro com SpruceOS 4.7.0. É um port do jogo de **Windows**: dados da versão de PlayStation não
servem.

O jeito mais fácil é o instalador para Windows, que monta tudo a partir da sua ISO. À mão:

1. Extraia o zip em `Roms/ports` do cartão (ou instale pelo PortMaster, autoinstall). No Spruce, o jogo aparece no
   sistema **PORTS**; as capas entram na lista depois da primeira vez que você abrir um dos dois itens.
2. Rode primeiro **NFS4 Diagnostico**. Ele não precisa do jogo: mostra telas de teste, toca um tom e registra os botões
   por até 30 segundos (a tela mostra quais faltam); depois mede a velocidade em 2 etapas de até 10 segundos. O resultado fica em `nfs4hs/diagnostico/`.
3. Copie para `nfs4hs/gamedata/` as pastas `DATA` e `SAVEDATA` do CD do jogo de PC e, por cima, a pasta `data` e o `nfs4.ini`
   do Modern Patch (https://veg.by/en/projects/nfs4/). Os `.exe` e `.dll` dele não são usados.
4. Abra **NFS4 High Stakes**. O registro fica em `nfs4hs/log.txt` e em `gamedata/nfs4_sdl.log`.

## Imagem

A corrida ocupa a tela inteira, com mais visão para os lados. A resolução se escolhe no jogo, em **Options > Graphics**, e
vale a partir da próxima corrida:

- **1280 x 720** (padrão): a resolução da tela, perto de 60 quadros por segundo no Smart Pro.
- **853 x 480**: menos nítida e mais leve.

Segure **L** e aperte **Select** para mostrar ou esconder os quadros por segundo no canto da tela. Comece pelo L: o Select
sozinho recoloca o carro na pista.

Painéis e textos ficam na faixa 4:3 central por padrão, sem deformar (ou ancorados nos cantos 16:9 se você ativar a opção
abaixo). Os menus (640x480) e a tela dividida ficam em 4:3, com faixas pretas nos lados.

### Opções gráficas do TrimUI (no jogo)

Dentro de **Options > Graphics** (no menu principal ou na pausa), aperte **X** para abrir o painel **TRIMUI** e ajustar
em tempo real (salvo automaticamente em `SaveData/trimui.cfg`):

Filtro, MSAA e HUD 16:9 vêm desligados. Ligue um de cada vez e confira a velocidade com o contador de FPS.

- **Filtro Aniso** (`DESL` / `2x` / `4x`): reduz o cintilar da pista e das faixas ao longe. Vale na hora, também na pausa.
- **MSAA** (`DESL` / `2x` / `4x`): suaviza as bordas de carros e postes. Vale a partir da próxima corrida. Se a placa de vídeo
  recusar, o jogo volta para desligado sozinho.
- **HUD Corrida** (`4:3` / `16:9`): move velocímetro, minimapa e indicadores laterais para os cantos da tela 16:9 sem esticar os mostradores.
- **Vibração** (`DESL` / `25%` / `50%` / `75%` / `100%`): força do motor. Depois de mudada aqui, vale no lugar da linha
  `vibracao` do `controles.txt`.
- **Acelerador analógico** (`SUAVE` / `NORMAL` / `RAPIDO`): quanto empurrar o analógico direito para acelerar tudo: 80%, 60% ou
  40% do curso. Com câmbio automático, o jogo só sobe de marcha com o acelerador acima de 90%.
- **Contador FPS** (`DESL` / `LIG`): mesmo atalho de **L + Select**.

Pacotes de texturas HD em `Data/Textures/` também aceitam texturas comprimidas em **ASTC** (`.ktx` com mipmaps ou `.astc`),
que gastam menos memória. Este recurso é experimental: ainda não foi testado com um pacote real.

## Controles

| Botão | Corrida | Menus |
| --- | --- | --- |
| Analógico esquerdo | direção | setas |
| R2 / L2 | acelera / freia e ré | |
| A | olhar para trás | confirma |
| B | freio de mão | volta |
| X / Y | câmera / buzina e sirene | |
| R / L | marcha acima / abaixo | |
| Direcional | faróis (cima), olhar para os lados, faixa de pregos (baixo) | setas |
| Analógico direito | **para cima acelera, para baixo freia e dá ré**, na medida em que você empurra | |
| L, depois analógico direito | comandos do modo policial | |
| Select | recoloca o carro na pista | |
| Start | pausa | volta |

Para trocar as ações da corrida: **Options > Controllers** no jogo (ou **Controllers** na pausa). Escolha a linha, aperte A
e depois o novo botão. Um botão não serve a duas ações: a que o perdeu fica vazia, e **Done** só acende quando todas têm
um. **Reset To Defaults** volta à tabela acima.

`controles.txt` troca os botões de confirmar, voltar e pausar, e junta L2 e R2 num eixo só, se preferir
(depois de mudar os gatilhos, o jogo volta ao mapa padrão).

L2 e R2 parecem ser só ligado e desligado no Smart Pro: para dosar, use o analógico direito. Os dois jeitos valem juntos.
Com câmbio automático, a ré entra com o carro parado e o analógico além da metade para baixo. `controles.txt` tem a
`zona_morta` e o jeito de desligar isso (`analogico_direito = comandos`). Nos comandos do modo policial, aperte L com o
analógico solto e só então mova.

O jogo **vibra** nas batidas e fora do asfalto. `vibracao` em `controles.txt` vai de 0 (desligada) a 100. Ao colocar o aparelho
para dormir, a corrida pausa sozinha.

Sair à força: Start + Select.

Idioma do painel, das mensagens e do diagnóstico: `idioma.txt` com `pt` ou `en` (sem o arquivo, português). `controls.en.txt` é o
`controles.txt` com os nomes em inglês; os dois jeitos valem.
