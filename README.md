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

**[⬇️ Baixar](../../releases/latest)** · **[Instalar em 1 minuto](#-instalação-1-minuto)** · **[Funciona com quais apps?](#-compatibilidade)** · **[Como a letra é achada](#-como-a-letra-chega-até-o-jogo)** · **[Quando dá ruim](#-quando-dá-ruim-e-vai-dar-às-vezes)**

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

## 🔍 Como a letra chega até o jogo

Nada de mágica, nada de login. É assim:

```mermaid
flowchart LR
    A["🎧 Seu player<br/>(Spotify, YouTube...)"] -->|nome, artista,<br/>tempo da música| B["🪟 Controle de mídia<br/>do Windows"]
    B --> C["🧹 Limpa o título<br/>(tira 'Clipe Oficial', '4K', 'ft.'...)"]
    C --> D{"📁 Tem .lrc seu<br/>na pasta letras?"}
    D -->|sim| G["🎤 Letra na tela"]
    D -->|não| E["🌐 Busca no LRCLIB<br/>(até 9 tentativas)"]
    E --> F{"✔️ É a mesma música?<br/>nome + artista + duração"}
    F -->|letra sincronizada| G
    F -->|só texto, sem tempo| H["⏱️ Tempo estimado<br/>pela duração"] --> G
    F -->|nada| I["🤐 'sem letra pra essa música'"]
```

Passo a passo:

1. **Que música é essa?** O mod pergunta pro Windows o que está tocando: nome, artista, duração e em que segundo a música está. Ele relê isso o tempo todo pra letra não escorregar.
2. **Faxina no título.** Spotify manda certinho, mas YouTube manda `ARTISTA - Música (Clipe Oficial) [4K] | Canal VEVO ft. Fulano`. O mod tira o lixo e monta uma lista de palpites (`artista + música`, `música + artista` invertido, só a música...), do mais provável pro menos.
3. **Letra sua primeiro.** Se você colocou um `.lrc` com o nome da música na pasta `letras`, ele usa o seu e nem vai na internet.
4. **Busca no [LRCLIB](https://lrclib.net)**, um banco de letras sincronizadas aberto e gratuito, feito pela comunidade. Ele testa os palpites um por um (no máximo 9 buscas por música).
5. **Confere se não é furada.** A busca às vezes devolve qualquer coisa, então o mod só aceita se o **nome bate**, o **artista bate** e, quando dá, a **duração bate** (até 3 segundos de diferença). Se tem várias versões, pega a de duração mais parecida com a sua.
6. **Escolhe o melhor que achou:**
   - **Letra sincronizada (`.lrc`)**: cada linha com o segundo exato. É o ideal.
   - **Só o texto, sem tempo**: o mod espalha as linhas pela duração da música (linha maior ganha mais tempo, estrofe nova ganha uma pausa). Acompanha, mas não fica perfeito. Aparece o aviso *"tempo estimado"*.
   - **Nada**: aparece *"sem letra pra essa música"* e a tela fica limpa.
7. **Capa do álbum:** pra pegar as cores, ele procura a capa pelo nome da música na busca pública do iTunes.
8. **O ritmo:** o mod escuta o **som que sai do seu PC** (só o volume e as batidas, nada é gravado nem enviado) pra saber quando a música bate forte e qual a vibe.
9. **A bebedeira:** um mod Lua dentro do jogo (via UE4SS) lê o nível de álcool da personagem, a câmera e quando ela vomita, e passa isso pra letra.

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

## 🧠 Por dentro (pra quem quer mexer)

- `LyricShot/Scripts/main.lua`: mod Lua do UE4SS. Lê a bebedeira, a câmera e os eventos do jogo e escreve em arquivos pequenos na pasta temporária do Windows. Também abre a letra quando o jogo inicia.
- `LyricShot/overlay/`: a letra em si, uma janela transparente por cima do jogo, feita em PowerShell + C# (WPF). Lê a música do Windows, busca a letra, escuta o ritmo e desenha tudo.
- `instalador/`: o instalador e o desinstalador.

Pull request é bem-vindo. Testa com o `Demo.cmd` (roda a letra sem o jogo).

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
