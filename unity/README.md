# Pew Pew Squad: o jogo em Unity

MVP do jogo descrito no [README](../README.md) da raiz (estilo "Mob Control"),
com **uma fase de teste**. O jogador é o pintinho amarelo em pixel art, visto de
costas, de boné e com uma pistola laser estilo Flash Gordon na mão
(`art-source/image/chick/chick-back.png`). Feito do mesmo jeito que o Breakitthru: projeto
Unity **6000.6.7f1**, construído em linha de comando pelo `build.ps1`, saída em
APK Android.

## Como se joga

- O jogo abre no **hub**: o pintinho equipado, o botão **JOGAR** e uma barra
  embaixo com **Loja**, **Herói**, o botão de jogar e **Missões**. Na **Loja**
  compra-se pintinhos coloridos e lasers (moedas do bolso, não da partida); no
  **Herói** equipa-se o que já foi comprado; **Missões** pagam moedas uma vez
  quando completadas. Ao fim da partida, **Jogar de novo** ou **Menu**. O botão
  voltar do Android (ou Esc) sai da partida e vai ao hub.
- Arraste o dedo (ou o mouse, ou ← →) para mover o pintinho na base da pista.
- A pistola dispara sem parar **tiros laser azuis**, retos e baixos. Cada
  portão `x2`/`x3` que um raio atravessa o multiplica (uma vez por portão; os
  clones herdam isso).
- Os inimigos são **pintinhos zumbis**, do mesmo tamanho do herói, andando para
  baixo. Raio azul que encosta num zumbi: os dois somem e você ganha 1 moeda.
- Os grandões são o mesmo zumbi, maior na proporção do HP, e perdem 1 HP por raio
  azul: o de **100** tem quase o dobro do tamanho, o de **500** é um gigante quase
  da largura da pista (e anda mais devagar). Valem HP/5 moedas e empurram os
  zumbis pequenos para o lado.
- **Alienígenas** peludos com tentáculos: 40% maiores que o pintinho zumbi,
  aguentam **100 tiros** e andam devagar. Três deles fecham a última onda.
- **Corvos** vêm voando em zigue-zague por cima de tudo: o raio azul passa por
  baixo deles. Segure o **botão vermelho no canto inferior direito** (ou Espaço /
  ↑ no PC) para disparar **raios vermelhos no alto**, que só acertam os corvos
  (passam por cima dos portões e dos zumbis). Enquanto segura, não sai raio
  azul. Corvo vale 3 moedas. Dá para arrastar com um dedo e segurar o botão com outro.
- Se um inimigo ou corvo chegar à linha vermelha, é fim de jogo. Vença as 3
  ondas (a última tem o gigante de 500) para concluir a fase. Toque para jogar de novo.

## Como gerar o APK

Requisitos: **Unity 6000.6.7f1** com o módulo Android (o mesmo do Breakitthru)
e **Node.js 22+**.

No PowerShell, dentro de `unity/`, com o Unity Editor fechado:

| Comando | Resultado |
|---|---|
| `.\build.ps1 test` | testes EditMode, `Builds\test-results.xml` |
| `.\build.ps1 android` | APK de teste (assinado com chave de debug): `Builds\Android\PewPewSquad.apk` |
| `.\build.ps1 install` | instala o APK no celular ligado por USB (depuração USB ativada) e abre o jogo |
| `.\build.ps1 windows` | `Builds\Windows\PewPewSquad.exe`, para testar no PC |

Cada comando copia antes a arte (`node Tools/sync-assets.mjs`). A cena não é
versionada: `Pew Pew Squad > Setup Project` (ou qualquer build) cria
`Assets/PewPewSquad/Scenes/Main.unity`, uma câmera com o `GameView`.

Para abrir no Editor: rode `node unity/Tools/sync-assets.mjs` na raiz, abra a
pasta `unity/` no Unity Hub, rode **Pew Pew Squad > Setup Project** uma vez e aperte ▶
com a cena `Main` aberta.

O app id é `tech.systemware.game.pewpewsquad` (em `Editor/Release.cs`, junto com o
nome e a versão). O build de release assinado para a Google Play ainda não foi
feito; dá para copiar o do Breakitthru (`Release.ReleaseAndroid` e
`Tools/make-android-keystore.ps1`) quando chegar a hora.

## Organização

```
unity/
├── Assets/PewPewSquad/
│   ├── Scripts/Simulation/   Regras do jogo em C# puro (sem Unity): GameSimulation,
│   │                         SpatialGrid, Level (a fase de teste), Config (ajustes).
│   │                         Pixels lógicos numa tela 540x960, y para baixo.
│   ├── Scripts/Game/         Front end Unity: GameView (câmera, toque, desenho, HUD),
│   │                         Shapes (sprites desenhados em código), SpritePool, SfxSynth
│   ├── Editor/               Setup do projeto, builds, ícone/identidade, importação dos sprites
│   ├── Tests/EditMode/       Testes das regras
│   └── Art/                  Ícones do app (feitos por Tools/make-icon.py)
└── Tools/                    sync-assets.mjs (copia a arte), make-icon.py
```

A pista vai da borda esquerda da tela até os tubos de moedas à direita. A
câmera é inclinada e em perspectiva, como no Mob Control (`GameView.FitCamera`):
o chão, as sombras, os tubos e o botão ficam deitados na pista; o pintinho, os
zumbis, os tiros, os corvos e os portões ficam em pé, virados para a câmera, e o
que está longe fica menor.
Tiros laser, corvos, pista, portões, botão e tubos de moedas são desenhados em código
(`Shapes.cs`). Vêm de imagem o pintinho (`chick-back.png` no jogo; o ícone é um
recorte de uma cena do jogo, em `art-source/icon/action-shot.png`, gerado pelo
`Tools/make-icon.py`; os `*-source.png` são os originais em tamanho cheio e
não vão para o jogo) e o zumbi (`art-source/image/zombie/zombie-walk.png`: 32
quadros 253x274 numa folha 8x4, lidos da esquerda para a direita e de cima para
baixo). A folha do zumbi é o ciclo de caminhada inteiro: 32 quadros seguidos do
vídeo `art-source/video/zombie-chick-source.mp4` (quadros 170 a 201), com o fundo
preto recortado e o corpo levemente "desvirado" (a cabeça e o tronco esticados
na horizontal para o bico ficar no meio), para ele andar de frente, para baixo.
Ao contrário do pintinho, ele usa filtro bilinear (é um render 3D, não pixel
art). O alienígena (`art-source/image/alien/alien-walk.png`, 49 quadros 239x290
em 7x7) saiu do mesmo jeito do vídeo `art-source/video/alien-source.mp4`: o
ciclo inteiro de 49 quadros seguidos (15 a 63), girado para ficar em pé e com o fundo
preto recortado. Ele já vem de frente e um pouco visto de cima, como a câmera
do jogo. As duas folhas tocam a 24 quadros por segundo, como os vídeos (os
zumbis grandes a 18), e cada quadro se funde no seguinte (`GameView.DrawZombie`).
Os sons também são sintetizados (`SfxSynth.cs`).

## Ajustes

- Dificuldade e números: `Scripts/Simulation/Config.cs` (velocidades, cadência de
  tiro azul e vermelho, raio das unidades, corvos, tamanho e velocidade dos
  grandões por HP, limite de 900 raios, moedas por abate).
- A fase: `Scripts/Simulation/Level.cs` (portões e ondas: quantos inimigos, em
  quantas colunas, quando entram, HP dos grandões, quantos corvos).

## Testes

`Tests/EditMode/SimulationTests.cs` roda as regras sem a Unity: portão multiplica
uma vez só e clones não repetem, portões em cadeia (x3 e depois x2 = 6), portões
oscilam, raio e inimigo se destroem e pagam a moeda, grandão perde 1 HP por raio
e some em 0, raio vermelho derruba corvo, azul não acerta corvo e vermelho não
acerta inimigo, portão não multiplica raio vermelho, o botão troca azul por
vermelho, corvo na linha encerra o jogo, o de 500 é bem maior que o de 100 e
empurra os zumbis pequenos, inimigo na linha encerra o jogo, a multidão se espalha sem
sair da pista, pico de lag é limitado a 33 ms, limite de raios, e a própria fase
de teste: um bot que atira nos corvos e segue o inimigo mais perto vence em 3
sementes, e ficar parado num canto perde.
