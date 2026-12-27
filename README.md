<div align="center">

[🇧🇷 Português](README.pt-BR.md) · **🇺🇸 English**

# 🍸 LYRIC SHOT ♪

### The lyrics of **your** music, dancing drunk inside PUKEY GODDESS SHOT TRICK.

Put Spotify on, open the game, and the lyrics show up in the scenery, shaking, scrambling and stumbling along with the character.
The more shots, the worse the lyrics get. Exactly as it should be.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white)
![Spotify](https://img.shields.io/badge/Spotify-works-1DB954?logo=spotify&logoColor=white)
![YouTube Music](https://img.shields.io/badge/YouTube%20Music-works-FF0000?logo=youtubemusic&logoColor=white)
![YouTube](https://img.shields.io/badge/YouTube-works-FF0000?logo=youtube&logoColor=white)
![UE4SS](https://img.shields.io/badge/UE4SS-v4.0.0-8A2BE2)
![MIT License](https://img.shields.io/badge/license-MIT-ff2d6f)

**[⬇️ Download](../../releases/latest)** · **[Install in 1 minute](#-install-1-minute)** · **[Which apps work?](#-compatibility)** · **[How it works](#-how-it-works)** · **[When it goes wrong](#-when-it-goes-wrong-and-sometimes-it-will)**

</div>

> Fan-made mod, not affiliated with the game's developers. It does not change any game file and does not ship any game file.

---

## 🥴 What it does

| | |
|---|---|
| 🎤 **Synced lyrics** | Picks up the song playing on your PC and shows the lyrics on time, line by line. |
| 🍺 **Gets drunk with her** | The character drinks, the lyrics feel it. They shake, swap letters, misspell and lose their balance. At **PUKEY** level there are even blackouts. |
| 🌍 **Lyrics in the 3D world** | Each line appears in the air, stuck to the scenery. Turn the camera and it stays behind (don't look back and it reappears in front of you). Walk up to it and it grows. Past lines hang in the air and fade away at the sides. (Like those Minecraft lyrics mods.) |
| 🎶 **Dances to the beat** | The mod listens to the song and picks the vibe by itself: chill, groovy, heavy or hyped. |
| 🎙️ **Karaoke mode** | The current line gets big at the bottom and fills in with the rhythm, with the next one already showing and a countdown before the vocals come back. For singing along (badly, ideally). |
| 🎤 **Sing with your mic** | Optional, in karaoke mode: what you sing on time glows, what you skip fades. Best with a headset. It only notices that there is a voice, it does not check the words. |
| 🎨 **Album cover colors** | The lyrics take the colors of the current song's album cover. |
| 🔊 **Volume mixer** | Game music, character voice, effects and your playlist, each with its own control. It can even lower the game automatically while your music plays. |
| 🌐 **English and Portuguese** | The panel, on-screen messages and recap card come in English or Portuguese. Switch at the top of the panel (**Auto** follows your Windows language). |
| 🧾 **Night recap** | Closed the game? You get a card with your numbers for the night (shots, peak drunkenness, pukes, the hangover playlist), ready to post. Can be turned off. |

---

## 📦 Install (1 minute)

1. Download the **[latest release zip](../../releases/latest)** (or the green **Code → Download ZIP** button).
2. **Extract the whole zip** to any folder (don't run it from inside the zip).
3. Double-click **`Instalar.bat`**.
4. Open the game through Steam, play a song and you're done. 🍻

What the installer does by itself:

- finds the game on Steam (if it can't, it opens a window so you can pick the folder);
- installs **[UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) v4.0.0**, the mod loader, **only if the game doesn't have it yet**. It downloads it from the official UE4SS GitHub and checks the **SHA-256** fingerprint before using it, so a tampered file can't sneak in;
- copies the mod and enables it.

**Update:** run the new version's `Instalar.bat` over the old one. Your `.lrc` lyrics and your settings stay.
**Uninstall:** double-click `Desinstalar.bat` (details [below](#-uninstall)).

**Needs:** Windows 10 or 11 (the PowerShell and .NET the mod uses already come with Windows) and internet to fetch the lyrics.

> ⚠️ Play in **borderless window** (or windowed) mode. In **exclusive fullscreen** no program can draw over the game, so the lyrics disappear.

> 🌐 The panel and on-screen text are in English or Portuguese. The installer window is in Portuguese for now: just follow the green **[ok]** lines.

---

## ✅ Compatibility

Lyric Shot **doesn't connect to any app account**. It reads the same **Windows media controls** that pop up when you press the volume key on your keyboard (the little box with the song name, cover and play/pause).

**The rule is simple: if the song shows up in that Windows box, Lyric Shot can see it.**

| App | Works? | Notes |
|---|:---:|---|
| **Spotify** (Windows app) | ✅ | The best case: title and artist come in clean, lyrics are almost always found. Free accounts work too. |
| **YouTube Music** (browser or app installed from the browser) | ✅ | Works really well. |
| **YouTube** (video in the browser) | ✅ | Works, but video titles are messy (`Artist - Song (Official Video) [4K]`). The mod cleans that up by itself, ignores accents and follows the video speed (1.5x, 2x). Very creative titles can still miss. |
| **Deezer, Apple Music, Amazon Music, Tidal, SoundCloud** | 🟡 | Should work (app or browser), since they send the song to the Windows media controls. Not tested in depth. |
| **Chrome, Edge, Brave, Firefox, Opera** | ✅ | Any music site that shows up in the Windows media controls. |
| **Players that don't report to Windows** (VLC, foobar2000, Winamp without a plugin...) | ❌ | If the song doesn't show up in the Windows box, the mod has no way of knowing what's playing. Some have a plugin for that. |

**Two playing at once?** The mod takes the one that is **playing** (not paused). If two are playing, it stays with the one it was already following, and prefers a music app over a browser tab.

---

## 💥 When it goes wrong (and sometimes it will)

The lyrics depend on someone having added them to LRCLIB **and** on the song title being clean. So go in prepared:

| What happens | Why | What to do |
|---|---|---|
| **"no lyrics for this song"** | Instrumental, very new song, small artist, remix, or simply nobody has added it yet. | Drop your own `.lrc` in the `letras` folder, or add the lyrics on [LRCLIB](https://lrclib.net) and help everyone. 💜 |
| **Lyrics from another song** | Wild video title, cover, mashup, fan remix, or a song with the same name by another artist. | Play the official version, or use your own `.lrc`. |
| **Lyrics early or late** | The lyrics on file are from another version (live, music video with an intro, remaster). | **Ctrl+Alt+,** and **Ctrl+Alt+.** shift them. It's saved for that song. |
| **"estimated timing" and the lyrics drift** | Only the plain text exists, without timings. The mod guesses. | Adjust with Ctrl+Alt+, and . or get a synced `.lrc`. |
| **Spotify Free ads become a "song"** | To Windows, an ad is also something playing. | Ignore it, it goes away when the music comes back. 😅 |
| **Podcast, gameplay video, random audio** | Not music, no lyrics. | Normal, nothing shows up. |
| **Nothing shows up** | Player that doesn't report to Windows, or the game is in exclusive fullscreen. | Check [compatibility](#-compatibility) and use borderless window. |

**Adding your own lyrics:** drop a `.lrc` file named after the song in
`...\Binaries\Win64\ue4ss\Mods\LyricShot\overlay\letras` (there's a `LEIA-ME.txt` there explaining it). It's the standard format:

```
[00:12.40]first line of the song
[00:15.90]second line
```

---

## ⌨️ Shortcuts

Hold **Ctrl + Alt** and press:

| Key | What it does |
|---|---|
| **A** (or **F8** alone, inside the game) | opens the panel: fonts, effects, volume, recap, language |
| **K** | karaoke mode 🎙️ |
| **H** | hides / shows the lyrics |
| **M** | changes the lyrics position |
| **V** | changes the vibe |
| **,** and **.** | lyrics earlier / later (saved per song) |
| **Q** | turns the mod off (**Ctrl+R** in the game turns it back on) |

---

## 🛠️ Common problems

- **The lyrics don't show over the game:** borderless window, always. Exclusive fullscreen doesn't let anything draw on top.
- **The antivirus complained about `dwmapi.dll` or the `.bat`:** `dwmapi.dll` is how UE4SS gets into the game, and antivirus software tends to distrust that. All of the mod's code is right here, open, for anyone who wants to read it line by line.
- **"game disconnected":** the lyrics work even without the game, but drunkenness and 3D need the mod inside the game. If it shows up with the game open, press **Ctrl+R** in the game to reload the mods.
- **Mouse clicks don't reach the game:** this shouldn't happen (the lyrics window lets clicks through). If it does, open an issue with your Windows version.

Found a bug? **[Open an issue](../../issues)** with the song name and the app that was playing. 🐛

---

## 🧹 Uninstall

Double-click **`Desinstalar.bat`**. It removes the mod and asks if you also want to remove UE4SS (other mods may use it) and your settings. If you had your own `.lrc` lyrics, they're saved to `Documents\Lyric Shot - letras` first.

---

## 🔒 Privacy

- **No login, no account, no telemetry.** The mod doesn't collect anything about you.
- It only talks to: **LRCLIB** (sends the song and artist name to find the lyrics), **iTunes Search** (same thing, to find the cover) and, in the installer, **UE4SS's GitHub**.
- The PC's sound is analyzed on the fly, in memory, only to find the rhythm. Nothing is recorded or sent.
- The **microphone** is off by default. If you turn it on, it only opens while karaoke is on screen, and the sound is measured in memory and thrown away: nothing is recorded or sent.
- Your settings live in `%LOCALAPPDATA%\LyricShot`. The night recap goes to `Pictures\Lyric Shot` (and can be turned off).

---

## 🧠 How it works

Two versions, pick yours:

- **[☕ Simple version](#-simple-version)**: the essentials in 30 seconds, no jargon.
- **[🤓 Technical version](#-technical-version)**: how the lyrics get to the game in detail, with APIs, matching rules and every file.

---

### ☕ Simple version

Lyric Shot is basically four pieces of gossip happening at the same time:

1. 🪟 **Windows spills the song.** Every player that shows up in the Windows volume box tells it the song name, the artist and the current second. The mod just listens to that gossip. It doesn't log into your Spotify or ask for a password.
2. 🌐 **The mod asks the internet.** It goes to an open lyrics site ([LRCLIB](https://lrclib.net)) and asks: *"got the lyrics for this one, with the timing of each line?"*
3. 🕵️ **It checks it's not a scam.** If the site sends back lyrics from another song, the mod notices (title, artist and length don't match) and throws them out.
4. 🍺 **The game snitches on the drinking.** A tiny mod inside the game tells how much the character drank and where the camera is looking.

Then an **invisible window** over the game draws the lyrics, making them more crooked the drunker the character gets. The mouse goes right through the window, so you play normally.

In short: no login, no touching the game files. The mod just combines what Windows, the lyrics site and the game already tell it, and draws on top.

---

### 🤓 Technical version

#### Overview

```mermaid
flowchart LR
    subgraph PC["🪟 Windows"]
        SMTC["Media controls<br/>(SMTC)"]
        AUD["Sound output<br/>(WASAPI loopback)"]
    end
    subgraph NET["🌐 Internet"]
        LRC["LRCLIB<br/>lyrics"]
        IT["iTunes Search<br/>album cover"]
    end
    subgraph OV["Overlay: PowerShell + C# (WPF)"]
        M["Song and position"] --> L["Lyrics search<br/>and validation"] --> D["Lyrics rendering<br/>(transparent window)"]
        R["Rhythm and vibe"] --> D
    end
    subgraph GAME["🎮 Game (UE5) + UE4SS"]
        LUA["main.lua"]
    end
    SMTC --> M
    AUD --> R
    L <--> LRC
    D <--> IT
    LUA -- "%TEMP%\LyricShot_*.txt<br/>drunkenness, camera" --> D
    D -- "beat, volume" --> LUA
```

The overlay is a separate process from the game. It only talks to the game through small text files in the temp folder. Nothing is injected into the game besides UE4SS itself.

#### 1. Finding the song

- WinRT API `GlobalSystemMediaTransportControlsSessionManager` (the same media controls as the volume key).
- Out of the open sessions, it takes the first one with `PlaybackStatus = Playing`. If none is playing, it uses the current session.
- Reads title, artist, duration (`EndTime`) and position (`Position`).
- **Extrapolated position:** players only update the position now and then. The mod adds the time elapsed since `LastUpdatedTime`.
- **Local clock:** between reads, the mod runs its own clock. If it drifts more than 0.35 s from the player, it jumps straight there. If it drifts less, it corrects halfway, so the lyrics don't jerk.

#### 2. Cleaning up the title

YouTube video titles are messy. Before searching, the mod:

- strips emoji, hashtags, `| Channel` and anything after it;
- strips parentheses and brackets with junk words (`Official Video`, `Lyric Video`, `4K`, `Live`, `Remaster`, `Sped Up`, `Nightcore`...), repeating until none are left;
- strips `ft. Someone`, `feat.`, `part.` from the end, and `- Topic` / `VEVO` from the channel;
- splits `Artist - Song`, `Artist: Song` and `Artist "Song"`.

The `" - "` is ambiguous, so the mod decides by context:

| Case | Example | Reading |
|---|---|---|
| Version suffix | `Song - Live`, `Song - Remastered 2011` | the song is the left side |
| Artist's own channel / VEVO / Topic | `ARTIST - Song (Official Video)` | left = artist, right = song |
| Spotify / YouTube Music | artist already comes right | the `-` is part of the song title |

The result is a **list of `(artist, song)` guesses**, without duplicates, from most to least likely. The reversed guess (`Song - Artist`) goes in too.

#### 3. Local lyrics first

Before going online, it looks for a `.lrc` in the `letras` folder. It compares "normalized" names (letters and digits only, lowercase): same name, a name ending with the title, or a title containing the file name (4+ characters).

#### 4. LRCLIB search

For each guess, it makes up to two searches:

```
GET https://lrclib.net/api/search?track_name=<song>&artist_name=<artist>
GET https://lrclib.net/api/search?q=<artist song>
```

- At most **9 requests per song**. It stops at the first valid synced lyrics.
- Runs in a background `RunspacePool`, so the animation never freezes waiting for the internet.
- Results flagged `instrumental` are skipped.
- Each request has a 12 s limit. If the site doesn't answer, it tries again by itself (up to 3 times).
- If the player reports the duration late or changes it (common on YouTube), it searches again with the right one.

#### 5. Validation (anti-wrong-lyrics)

Free-text search returns anything, so every result goes through a filter:

- the normalized song names (no accents, spaces or punctuation) must contain each other, and the shorter one must be **at least 50% of the length** of the longer (`rock` doesn't match `rockrockremixlive`);
- if there's an artist, the artist names must also contain each other;
- **no artist:** only accepts an **exactly equal** name and a **duration within 3 s** (otherwise it would grab a same-named song by another artist).

Among the approved ones, the one with the **closest duration** to the player wins. If the difference goes over 4 s, the log warns that the lyrics may lag (different version).

#### 6. Building the timeline

- **Synced (`.lrc`):** reads the `[mm:ss.xx]` tags. A line can have several tags, each one becomes an entry. Accents stored separately from their letter (`a` + `◌̃`) are joined with `Normalize()`.
- **Plain text only:** spreads the lines between `min(12 s, 7%)` and `93%` of the duration. Each line weighs `1.4 + 0.055 × characters`, and a new stanza gets a 2.5-unit pause.
- **Chorus:** lines repeated 3 or more times (or 2, if nothing repeats 3 times) become the chorus and get highlighted.
- **Per-song offset:** `Ctrl+Alt+,` and `.` shift the sync by 0.25 s. The offset is saved per `artist|song`.

#### 7. Rhythm and vibe

- Captures the sound **coming out** of the PC with **WASAPI in loopback mode**, on the default device.
- Analyzes energy and beats in memory to pick the vibe: chill, groovy, heavy or hyped. Nothing is written to disk or sent anywhere.
- The beat also goes to the game, through the `LyricShot_batida.txt` file.

#### 8. The bridge to the game (file IPC)

`main.lua` runs inside the game through UE4SS. It reads `pawn.DrinkerStatus.AlcoholCurrentPercent` (0 to 1), the camera and game events, and talks to the overlay through files in `%TEMP%`:

| File | Writer → reader | Content |
|---|---|---|
| `LyricShot_jogo.txt` | game → overlay (~150 ms) | `drunkenness;raw value;puked;current;max;total` |
| `LyricShot_cam3d.txt` | game → overlay (every frame) | `seq;x;y;z;pitch;yaw;roll;fov;projection;width` |
| `LyricShot_batida.txt` | overlay → game (~80×/s) | current beat strength |
| `LyricShot_volume.txt` | panel → game | `seq;music;voice;effects` (0 to 1) |
| `LyricShot_som.txt` | game → panel | status of the game's sound channels |
| `LyricShot_cmd.txt` | game (F8) / `Painel.cmd` → overlay | requests like "open the panel" |

Why files and not a socket? Because it's simple, works with UE4SS's Lua without extra libraries and doesn't need to open a network port. The game counts as "alive" by **frames**, not by the game clock (which stops in menus), so pausing doesn't trigger "disconnected".

`main.lua` also opens the overlay by itself when the game starts (`-ComJogo` makes it close together with the game).

#### 9. Rendering

- Borderless, always-on-top, full-screen WPF window, drawn by the GPU (extended DWM frame).
- **Clicks go through:** the window carries `WS_EX_TRANSPARENT | WS_EX_LAYERED`. WPF tries to remove those styles, so a `SetWindowSubclass` intercepts `WM_STYLECHANGING` and puts both back.
- **3D lyrics:** each line is pinned to a world point in front of the camera, and every frame that point is projected onto the screen using the position, rotation and FOV from `cam3d.txt`. Turn the camera and the line leaves the screen.
- **Drunkenness:** above a certain level, the letters in each word get scrambled and swapped (without breaking emoji or accents) and the text shakes and sways. At PUKEY level, blackouts kick in.
- **Language:** every on-screen string goes through `L.T("português", "English")`. Switching language in the panel rebuilds it on the spot.
- The C# (`LyricShot.Motor.cs` and `LyricShot.Painel.cs`) is compiled on the fly by PowerShell's `Add-Type`. **There's no build step**: edit, open, run.

#### Layout

```
LyricShot/
├─ Scripts/main.lua          UE4SS mod (drunkenness, camera, volume, opens the overlay)
└─ overlay/
   ├─ LyricShot.ps1          main loop: song, lyrics, shortcuts, game bridge
   ├─ LyricShot.Motor.cs     rendering, effects, audio, 3D, window, language
   ├─ LyricShot.Painel.cs    settings panel and night recap
   ├─ MostrarResumo.ps1      small window with the end-of-night card
   ├─ fontes/                free fonts (OFL / CC0)
   └─ letras/                your .lrc files
instalador/                  Instalar.ps1 and Desinstalar.ps1
```

#### Developing

- `LyricShot/overlay/Demo.cmd` runs the lyrics **without the game**, with simulated drunkenness.
- `LyricShot.ps1 -Demo -SairApos 5` opens, runs for 5 s and closes (good for checking it compiles).
- Log at `%TEMP%\LyricShot_overlay.log`, including which lyrics were found and why.
- In game, **F7** takes a "snapshot" of the character's variables into `%TEMP%\LyricShot_descobertas.txt`. That's how the drunkenness value was found.
- Installer with `-PastaJogo <folder> -SemPausa -IgnorarJogoAberto` to test on a fake folder.

The code comments are in Portuguese. Pull requests are welcome, in either language. 💜

---

## 📜 Credits and licenses

- Lyric Shot code: [MIT](LICENSE).
- [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS): MIT, downloaded from the official project at install time (not bundled).
- Lyrics: [LRCLIB](https://lrclib.net), community-made. Add lyrics there!
- Fonts in `overlay/fontes`: Amarante (Sorkin Type) and Oswald (The Oswald Project Authors), SIL Open Font License 1.1; Jupiteroid (GGBotNet), CC0. Licenses are in the same folder.
- PUKEY GODDESS SHOT TRICK belongs to its creators. This repository contains no game files.

<div align="center">

**Drink water. Sing loud. Get the lyrics wrong.** 🍸♪

</div>
