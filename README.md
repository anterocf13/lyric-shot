<div align="center">

# 🍸 LYRIC SHOT ♪

### A letra da **sua** música, dançando bêbada dentro do PUKEY GODDESS SHOT TRICK.

Você bota o Spotify pra tocar, abre o jogo, e a letra aparece no cenário, tremendo, embaralhando e cambaleando junto com a personagem.
Quanto mais shot, pior a letra fica. Do jeito que tem que ser.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white)
![Spotify](https://img.shields.io/badge/Spotify-funciona-1DB954?logo=spotify&logoColor=white)
![YouTube Music](https://img.shields.io/badge/YouTube%20Music-funciona-FF0000?logo=youtubemusic&logoColor=white)
![YouTube](https://img.shields.io/badge/YouTube-funciona-FF0000?logo=youtube&logoColor=white)
![UE4SS](https://img.shields.io/badge/UE4SS-v4.0.0-8A2BE2)
![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-ff2d6f)

**[⬇️ Baixar](../../releases/latest)** · **[Instalar em 1 minuto](#-instalação-1-minuto)** · **[Funciona com quais apps?](#-compatibilidade)** · **[Como funciona](#-como-funciona)** · **[Quando dá ruim](#-quando-dá-ruim-e-vai-dar-às-vezes)**

</div>

> Mod feito por fã, sem ligação nenhuma com os criadores do jogo. Não mexe em nenhum arquivo do jogo e não vem com nenhum arquivo dele.

---

## 🥴 O que ele faz

| | |
|---|---|
| 🎤 **Letra sincronizada** | Pega a música que está tocando no seu PC e mostra a letra no tempo certo, linha por linha. |
| 🍺 **Fica bêbada junto** | A personagem bebe, a letra sente. Treme, troca letra de lugar, escreve errado, perde o equilíbrio. No nível **PUKEY** vem até apagão. |
| 🌍 **Letra no mundo 3D** | Cada frase nasce no ar, presa no cenário. Virou a câmera, ela ficou pra trás. Chegou perto, ela cresce. (Igual aqueles mods de letra do Minecraft.) |
| 🎶 **Dança no ritmo** | O mod escuta a música e decide sozinho a vibe: calma, dançante, pesada ou agitada. |
| 🎙️ **Modo karaokê** | A linha cantada fica grande embaixo e vai se pintando no ritmo, com a próxima já aparecendo e contagem antes da voz voltar. Pra cantar junto (mal, de preferência). |
| 🎨 **Cores da capa do álbum** | A letra pega as cores da capa da música que está tocando. |
| 🔊 **Mixer de volume** | Música do jogo, voz da personagem, efeitos e a sua playlist, cada um no seu controle. Dá até pra abaixar o jogo sozinho enquanto a sua música toca. |
| 🧾 **Resumo da noitada** | Fechou o jogo? Sai um cartão com seus números da noite (shots, pico de bebedeira, vômitos, a trilha do porre), pronto pra postar. Dá pra desligar. |

---

## 📦 Instalação (1 minuto)

1. Baixe o **[zip da versão mais nova](../../releases/latest)** (ou botão verde **Code → Download ZIP**).
2. **Extraia o zip inteiro** numa pasta qualquer (não rode de dentro do zip).
3. Dois cliques em **`Instalar.bat`**.
4. Abra o jogo pela Steam, solte uma música e pronto. 🍻

O que o instalador faz sozinho:

- acha o jogo na Steam (se não achar, abre uma janela pra você escolher a pasta);
- instala o **[UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) v4.0.0**, o carregador de mods, **só se o jogo ainda não tiver**. Ele baixa do GitHub oficial do UE4SS e confere a impressão digital **SHA-256** antes de usar, então não tem como vir arquivo adulterado;
- copia o mod e liga ele.

**Atualizar:** roda o `Instalar.bat` da versão nova por cima. Suas letras `.lrc` e seus ajustes ficam.
**Desinstalar:** dois cliques no `Desinstalar.bat` (detalhes [lá embaixo](#-desinstalar)).

**Precisa de:** Windows 10 ou 11 (o PowerShell e o .NET que o mod usa já vêm no Windows) e internet pra buscar as letras.

> ⚠️ Jogue em **janela sem bordas** (ou janela). Em **tela cheia exclusiva** nenhum programa consegue desenhar por cima do jogo, então a letra some.

---

## ✅ Compatibilidade

O Lyric Shot **não se conecta à conta de nenhum app**. Ele lê o mesmo **controle de mídia do Windows** que aparece quando você aperta a tecla de volume do teclado (aquele quadradinho com nome da música, capa e play/pause).

**A regra é simples: se a música aparece nesse quadradinho do Windows, o Lyric Shot enxerga.**

| App | Funciona? | Observação |
|---|:---:|---|
| **Spotify** (app do Windows) | ✅ | O melhor caso: nome e artista vêm certinhos, a letra quase sempre acha. Conta grátis também funciona. |
| **YouTube Music** (navegador ou app instalado pelo navegador) | ✅ | Funciona muito bem. |
| **YouTube** (vídeo no navegador) | ✅ | Funciona, mas título de vídeo vem bagunçado (`Artista - Música (Clipe Oficial) [4K]`). O mod limpa isso sozinho, mas título muito criativo pode errar. |
| **Deezer, Apple Music, Amazon Music, Tidal, SoundCloud** | 🟡 | Devem funcionar (app ou navegador), porque mandam a música pro controle do Windows. Não foram testados a fundo. |
| **Chrome, Edge, Brave, Firefox, Opera** | ✅ | Qualquer site de música que apareça no controle de mídia do Windows. |
| **Players que não avisam o Windows** (VLC, foobar2000, Winamp sem plugin...) | ❌ | Se a música não aparece no quadradinho do Windows, o mod não tem como saber o que está tocando. Alguns têm plugin pra isso. |

**Tocando dois ao mesmo tempo?** O mod pega o que está **tocando** (não o pausado). Se tiver dois tocando, ele fica com o primeiro que o Windows listar, então deixe só um.

---

## 💥 Quando dá ruim (e vai dar às vezes)

A letra depende de alguém ter cadastrado ela no LRCLIB **e** do nome da música estar limpo. Então já vai preparado:

| O que acontece | Por quê | O que fazer |
|---|---|---|
| **"sem letra pra essa música"** | Música instrumental, muito nova, artista pequeno, remix, ou simplesmente ninguém cadastrou ainda. | Coloque seu `.lrc` na pasta `letras` ou cadastre a letra no [LRCLIB](https://lrclib.net) e ajude todo mundo. 💜 |
| **Letra de outra música** | Título de vídeo muito doido, cover, mashup, "versão funk", música com nome igual de outro artista. | Toque a versão oficial, ou use um `.lrc` seu. |
| **Letra adiantada ou atrasada** | A letra cadastrada é de outra versão (ao vivo, clipe com introdução, remaster). | **Ctrl+Alt+,** (mais cedo) e **Ctrl+Alt+.** (mais tarde). Fica salvo pra essa música. |
| **"tempo estimado" e a letra vai desencontrando** | Só existe o texto da letra, sem os tempos. O mod chuta. | Ajuste com Ctrl+Alt+, e . ou arrume um `.lrc` sincronizado. |
| **Propaganda do Spotify grátis vira "música"** | Pro Windows, propaganda também é algo tocando. | Ignora, passa sozinho quando a música volta. 😅 |
| **Podcast, vídeo de gameplay, áudio aleatório** | Não é música, não tem letra. | Normal, nada aparece. |
| **Nada aparece** | Player que não avisa o Windows, ou jogo em tela cheia exclusiva. | Veja a [compatibilidade](#-compatibilidade) e use janela sem bordas. |

**Colocando sua própria letra:** jogue um arquivo `.lrc` com o nome da música em
`...\Binaries\Win64\ue4ss\Mods\LyricShot\overlay\letras` (tem um `LEIA-ME.txt` lá explicando). O formato é o padrão:

```
[00:12.40]primeira linha da música
[00:15.90]segunda linha
```

---

## ⌨️ Atalhos

Segure **Ctrl + Alt** e aperte:

| Tecla | O que faz |
|---|---|
| **A** (ou **F8** sozinho, dentro do jogo) | abre o painel: fontes, efeitos, volume, resumo |
| **K** | modo karaokê 🎙️ |
| **H** | esconde / mostra a letra |
| **M** | troca a posição da letra |
| **V** | troca a vibe |
| **,** e **.** | letra mais cedo / mais tarde (salvo por música) |
| **Q** | desliga o mod (**Ctrl+R** no jogo liga de novo) |

---

## 🛠️ Problemas comuns

- **A letra não aparece por cima do jogo:** janela sem bordas, sempre. Tela cheia exclusiva não deixa nada desenhar por cima.
- **O antivírus reclamou do `dwmapi.dll` ou do `.bat`:** o `dwmapi.dll` é como o UE4SS entra no jogo, e antivírus costuma desconfiar disso. O código do mod está todo aqui, aberto, pra quem quiser ler linha por linha.
- **"jogo desconectado":** a letra funciona mesmo sem o jogo, mas a bebedeira e o 3D precisam do mod dentro do jogo. Se aparecer com o jogo aberto, aperte **Ctrl+R** no jogo pra recarregar os mods.
- **Clique do mouse não passa pro jogo:** não deveria acontecer (a janela da letra é transparente ao clique). Se acontecer, abra uma issue com a versão do seu Windows.

Achou bug? **[Abre uma issue](../../issues)** com o nome da música e o app que estava tocando. 🐛

---

## 🗑️ Desinstalar

Dois cliques em **`Desinstalar.bat`**. Ele tira o mod e pergunta se você quer tirar também o UE4SS (outros mods podem usar) e os seus ajustes. Se você tinha letras `.lrc` suas, elas são guardadas em `Documentos\Lyric Shot - letras` antes.

---

## 🔒 Privacidade

- **Não tem login, conta, nem telemetria.** O mod não coleta nada sobre você.
- Ele só fala com: o **LRCLIB** (manda o nome da música e do artista pra achar a letra), a **busca do iTunes** (mesma coisa, pra achar a capa) e, no instalador, o **GitHub do UE4SS**.
- O som do PC é analisado na hora, na memória, só pra achar o ritmo. Nada é gravado nem enviado.
- Seus ajustes ficam em `%LOCALAPPDATA%\LyricShot`. O resumo da noitada fica em `Imagens\Lyric Shot` (e dá pra desligar).

---

## 🧠 Como funciona

Duas versões, escolha a sua:

- **[🎭 Versão LARPer](#-versão-larper-entenda-em-30-segundos-e-finja-que-é-dev)**: entenda em 30 segundos e saia falando como se tivesse escrito o código.
- **[🤓 Versão técnica](#-versão-técnica)**: como a letra chega de verdade até o jogo, com API, regex e arquivo por arquivo.

---

### 🎭 Versão LARPer (entenda em 30 segundos e finja que é dev)

O Lyric Shot é basicamente quatro fofocas acontecendo ao mesmo tempo:

1. 🪟 **O Windows fofoca a música.** Todo player que aparece no controle de volume do Windows conta pra ele o nome da música, o artista e em que segundo está. O mod só escuta essa fofoca. Não entra no seu Spotify, não pede login.
2. 🌐 **O mod pergunta na internet.** Ele vai num site aberto de letras (o [LRCLIB](https://lrclib.net)) e pergunta: *"tem a letra dessa aí, com o tempo de cada frase?"*
3. 🕵️ **Ele confere se não é golpe.** Se o site devolver letra de outra música, o mod percebe (nome, artista e duração não batem) e descarta.
4. 🍺 **O jogo dedura a bebedeira.** Um mod pequenininho dentro do jogo conta quanto a personagem bebeu e pra onde a câmera está olhando.

Aí uma **janela invisível** por cima do jogo desenha a letra, deixando ela mais torta quanto mais bêbada a personagem estiver. O mouse atravessa a janela, então você joga normal.

**Frases prontas pra falar na call e parecer sênior:**
> *"Ah, é só um overlay WPF transparente consumindo o SMTC do Windows, com fuzzy match no LRCLIB e IPC por arquivo com um mod Lua do UE4SS. Nada demais."*

> *"A sincronia é client-side, eu extrapolo a posição do player pelo timestamp da última atualização."*

(Tudo isso é verdade. Se alguém perguntar mais, mande ler a versão técnica. 😎)

---

### 🤓 Versão técnica

#### Visão geral

```mermaid
flowchart LR
    subgraph PC["🪟 Windows"]
        SMTC["Controle de mídia<br/>(SMTC)"]
        AUD["Saída de som<br/>(WASAPI loopback)"]
    end
    subgraph NET["🌐 Internet"]
        LRC["LRCLIB<br/>letras"]
        IT["iTunes Search<br/>capa do álbum"]
    end
    subgraph OV["Overlay: PowerShell + C# (WPF)"]
        M["Música e posição"] --> L["Busca e validação<br/>da letra"] --> D["Desenho da letra<br/>(janela transparente)"]
        R["Ritmo e vibe"] --> D
    end
    subgraph GAME["🎮 Jogo (UE5) + UE4SS"]
        LUA["main.lua"]
    end
    SMTC --> M
    AUD --> R
    L <--> LRC
    D <--> IT
    LUA -- "%TEMP%\LyricShot_*.txt<br/>bebedeira, câmera" --> D
    D -- "batida, volume" --> LUA
```

O overlay é um processo separado do jogo. Ele só conversa com o jogo por arquivos de texto pequenos na pasta temporária. Nada é injetado no jogo além do próprio UE4SS.

#### 1. Descobrir a música

- API do WinRT `GlobalSystemMediaTransportControlsSessionManager` (o mesmo controle de mídia da tecla de volume).
- Das sessões abertas, pega a primeira com `PlaybackStatus = Playing`. Se nenhuma estiver tocando, usa a sessão atual.
- Lê título, artista, duração (`EndTime`) e posição (`Position`).
- **Posição extrapolada:** o player só atualiza a posição de vez em quando. O mod soma o tempo passado desde `LastUpdatedTime`.
- **Relógio local:** entre leituras, o mod anda com o próprio relógio. Se ele escorregar mais de 0,35 s do player, pula direto. Se escorregar menos, corrige pela metade, pra letra não dar tranco.

#### 2. Faxina no título

Título de vídeo do YouTube vem sujo. Antes de buscar, o mod:

- tira emoji, hashtag, `| Canal` e o que vier depois;
- tira parênteses e colchetes com palavras-lixo (`Clipe Oficial`, `Lyric Video`, `4K`, `Ao Vivo`, `Remaster`, `Sped Up`, `Nightcore`...). Repete até não sobrar nenhum;
- tira `ft. Fulano`, `feat.`, `part.` do fim, e `- Topic` / `VEVO` do canal;
- separa `Artista - Música`, `Artista: Música` e `Artista "Música"`.

O `" - "` é ambíguo, então o mod decide pelo contexto:

| Caso | Exemplo | Interpretação |
|---|---|---|
| Sufixo de versão | `Música - Ao Vivo`, `Música - Remastered 2011` | a música é o lado esquerdo |
| Canal do próprio artista / VEVO / Topic | `ARTISTA - Música (Clipe Oficial)` | esquerda = artista, direita = música |
| Spotify / YouTube Music | artista já vem certo | o `-` é parte do nome da música |

No fim sai uma **lista de palpites `(artista, música)`**, sem repetidos, do mais provável pro menos. O palpite invertido (`Música - Artista`) também entra.

#### 3. Letra local primeiro

Antes da internet, procura um `.lrc` na pasta `letras`. Compara nomes "normalizados" (só letras e números, minúsculas): nome igual, nome que termina com o título, ou título que contém o nome do arquivo (4 letras ou mais).

#### 4. Busca no LRCLIB

Pra cada palpite, faz até duas buscas:

```
GET https://lrclib.net/api/search?track_name=<música>&artist_name=<artista>
GET https://lrclib.net/api/search?q=<artista música>
```

- No máximo **9 requisições por música**. Para na primeira letra sincronizada válida.
- Roda num `RunspacePool` em segundo plano, então a animação não trava esperando a internet.
- Resultados marcados como `instrumental` são ignorados.

#### 5. Validação (anti-letra-errada)

A busca livre devolve qualquer coisa, então cada resultado passa por um filtro:

- os nomes normalizados da música precisam conter um ao outro, e o menor precisa ter **pelo menos 50% do tamanho** do maior (`rock` não casa com `rockrockremixaovivo`);
- se tem artista, os nomes do artista também precisam conter um ao outro;
- **sem artista:** só aceita nome **exatamente igual** e **duração com até 3 s** de diferença (senão pegaria música homônima de outro artista).

Entre os aprovados, ganha o de **duração mais parecida** com a do player. Se a diferença passar de 4 s, o log avisa que a letra pode atrasar (versão diferente).

#### 6. Montando a linha do tempo

- **Sincronizada (`.lrc`):** lê as marcas `[mm:ss.xx]`. Uma linha pode ter várias marcas, e cada uma vira uma entrada. Acento separado do caractere (`a` + `◌̃`) é juntado com `Normalize()`.
- **Só texto:** espalha as linhas entre `min(12 s, 7%)` e `93%` da duração. Cada linha pesa `1,4 + 0,055 × caracteres`, e estrofe nova ganha uma pausa de 2,5 unidades.
- **Refrão:** linhas que se repetem 3 vezes ou mais (ou 2, se nada repetir 3) viram refrão e ganham destaque.
- **Ajuste por música:** `Ctrl+Alt+,` e `.` mudam a sincronia em 0,25 s. O ajuste fica salvo por `artista|música`.

#### 7. Ritmo e vibe

- Captura o som que **sai** do PC pelo **WASAPI em modo loopback**, no dispositivo padrão.
- Analisa energia e batidas na memória pra escolher a vibe: calma, dançante, pesada ou agitada. Nada é gravado em disco nem enviado.
- A batida vai pro jogo também, pelo arquivo `LyricShot_batida.txt`.

#### 8. A ponte com o jogo (IPC por arquivo)

O `main.lua` roda dentro do jogo pelo UE4SS. Ele lê `pawn.DrinkerStatus.AlcoholCurrentPercent` (de 0 a 1), a câmera e os eventos, e conversa com o overlay por arquivos em `%TEMP%`:

| Arquivo | Quem escreve → quem lê | Conteúdo |
|---|---|---|
| `LyricShot_jogo.txt` | jogo → overlay (~150 ms) | `bebedeira;valor bruto;vomitou;atual;máximo;total` |
| `LyricShot_cam3d.txt` | jogo → overlay (todo quadro) | `seq;x;y;z;pitch;yaw;roll;fov;projeção;largura` |
| `LyricShot_batida.txt` | overlay → jogo (~80×/s) | força da batida atual |
| `LyricShot_volume.txt` | painel → jogo | `seq;música;voz;efeitos` (0 a 1) |
| `LyricShot_som.txt` | jogo → painel | status dos canais de som do jogo |
| `LyricShot_cmd.txt` | jogo (F8) / `Painel.cmd` → overlay | pedidos tipo "abrir o painel" |

Por que arquivo e não socket? Porque é simples, funciona com o Lua do UE4SS sem biblioteca extra e não precisa abrir porta de rede. O jogo é contado como "vivo" por **quadros**, não pelo relógio do jogo (que para nos menus). Assim pausar não dá "desconectado".

O `main.lua` também abre o overlay sozinho quando o jogo inicia (`-ComJogo` faz ele fechar junto com o jogo).

#### 9. Desenho

- Janela WPF sem borda, sempre por cima, do tamanho da tela, desenhada pela GPU (frame do DWM estendido).
- **O clique atravessa:** a janela leva `WS_EX_TRANSPARENT | WS_EX_LAYERED`. O WPF tenta tirar esses estilos, então um `SetWindowSubclass` intercepta `WM_STYLECHANGING` e coloca os dois de volta.
- **Letra 3D:** cada linha é presa num ponto do mundo na frente da câmera, e a cada quadro esse ponto é projetado na tela com a posição, rotação e FOV que vêm do `cam3d.txt`. Virou a câmera, a linha sai da tela.
- **Bebedeira:** acima de certo nível, as letras de cada palavra são embaralhadas e trocadas (sem quebrar emoji nem acento) e o texto treme e balança. No nível PUKEY vem o apagão.
- O C# (`LyricShot.Motor.cs` e `LyricShot.Painel.cs`) é compilado na hora pelo `Add-Type` do PowerShell. **Não tem etapa de build**: editou, abriu, rodou.

#### Estrutura

```
LyricShot/
├─ Scripts/main.lua          mod do UE4SS (bebedeira, câmera, volume, abre o overlay)
└─ overlay/
   ├─ LyricShot.ps1          laço principal: música, letra, atalhos, ponte com o jogo
   ├─ LyricShot.Motor.cs     desenho, efeitos, áudio, 3D, janela
   ├─ LyricShot.Painel.cs    painel de ajustes e resumo da noitada
   ├─ MostrarResumo.ps1      janelinha do cartão no fim da noite
   ├─ fontes/                fontes livres (OFL / CC0)
   └─ letras/                seus .lrc
instalador/                  Instalar.ps1 e Desinstalar.ps1
```

#### Pra desenvolver

- `LyricShot/overlay/Demo.cmd` roda a letra **sem o jogo**, com bebedeira simulada.
- `LyricShot.ps1 -Demo -SairApos 5` abre, roda 5 s e fecha (bom pra testar se compila).
- Log em `%TEMP%\LyricShot_overlay.log`, com qual letra foi achada e por quê.
- No jogo, **F7** tira uma "foto" das variáveis do personagem em `%TEMP%\LyricShot_descobertas.txt`. Foi assim que a bebedeira foi descoberta.
- Instalador com `-PastaJogo <pasta> -SemPausa -IgnorarJogoAberto` pra testar numa pasta falsa.

Pull request é bem-vindo. 💜

---

## 📜 Créditos e licenças

- Código do Lyric Shot: [MIT](LICENSE).
- [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS): MIT, baixado do projeto oficial na hora da instalação (não vem junto).
- Letras: [LRCLIB](https://lrclib.net), feito pela comunidade. Cadastre letras lá!
- Fontes em `overlay/fontes`: Amarante (Sorkin Type) e Oswald (The Oswald Project Authors), SIL Open Font License 1.1; Jupiteroid (GGBotNet), CC0. As licenças estão na mesma pasta.
- PUKEY GODDESS SHOT TRICK pertence aos seus criadores. Este repositório não contém nenhum arquivo do jogo.

<div align="center">

**Beba água. Cante alto. Erre a letra.** 🍸♪

</div>

---

### 🇺🇸 English (short)

**Lyric Shot** is a fan-made mod for **PUKEY GODDESS SHOT TRICK** that shows the synced lyrics of whatever you're playing on Windows, dancing inside the game and getting drunker along with the character. It has 3D world-anchored lines, a karaoke mode, album-cover colors and a volume mixer.

- **Works with** anything that shows up in the Windows media controls: Spotify, YouTube Music, YouTube in the browser, and most web or desktop players. Players that don't report to Windows (VLC, foobar2000...) won't be detected.
- **How lyrics are found:** it reads the title and artist from Windows, cleans up messy video titles, searches [LRCLIB](https://lrclib.net) and only accepts a match when the name, artist and duration agree. Synced lyrics are preferred. Plain lyrics get estimated timing. If nothing is found, it shows "sem letra" (no lyrics). You can also drop your own `.lrc` files in the `letras` folder.
- **Expect misses** on instrumentals, very new or obscure tracks, covers and oddly titled videos.
- **Install:** download the release ZIP, extract it, double-click `Instalar.bat`. It finds the game on Steam, installs the official UE4SS v4.0.0 if it's missing (SHA-256 verified) and enables the mod. **Uninstall:** `Desinstalar.bat`. Use borderless window mode.
- MIT licensed. Not affiliated with the game's developers.
