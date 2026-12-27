#requires -Version 5.1
<#
  LYRIC SHOT 1.3 — overlay de letras para PUKEY GODDESS SHOT TRICK
  -------------------------------------------------------------------
  - Lê a música do Spotify / YouTube Music / qualquer player do controle de mídia do Windows
  - Busca a letra sincronizada (LRCLIB) ou usa .lrc da pasta "letras"
  - Bebedeira vem do jogo (mod LyricShot do UE4SS) ou dos atalhos
  - O mod ESCUTA o som do PC (batida, graves, BPM) e escolhe a VIBE da música:
      CALMA     letra flutua devagar, fontes cursivas, tons suaves, fica no arco
      DANÇANTE  palavras pulam no tempo, arco-íris, passeia arco/esquerda/direita
      PESADA    batidão: letras caem com impacto, tremem no grave, palavras espalhadas
      AGITADA   rápida: letras entram deslizando, vibram, trocam de lugar a cada linha
  - A bebedeira embaralha / balança / duplica tudo por cima

  Atalhos (Ctrl+Alt + tecla, funcionam com o jogo em foco):
    A painel           H esconder/mostrar letra    K modo karaokê    M posição (Vivo/Arco/Esquerda/Direita/Baixo/Espalhado/Onda/Escada/Pilha/Adesivos/Manchete)
    V vibe (Auto/Calma/Dançante/Pesada/Agitada)
    B shot (manual)    N menos bebedeira           0 ficar sóbrio
    , / .  sincronia da letra (-/+ 0,25 s)
    C calibrar arco  ->  I/K/J/L move o centro, U/O raio, C de novo salva
    Q sair
#>
param(
    [switch]$Teste,        # sem janela: mostra a música atual, busca a letra e imprime exemplos
    [switch]$Demo,         # letra de demonstração, sem precisar de música
    [switch]$ComJogo,      # fecha sozinho quando o jogo fechar (usado quando o mod abre o overlay)
    [int]$SairApos = 0,    # fecha depois de N segundos (testes)
    [double]$Bebedeira = 0,
    [string]$Modo = '',    # Vivo, Arco, Esquerda, Direita, Baixo, Espalhado, Onda, Escada, Pilha, Adesivos, Manchete
    [string]$Vibe = '',    # Auto, Calma, Dancante, Pesada, Agitada
    [switch]$Ajuda,       # abre o painel de atalhos ao iniciar (testes)
    [switch]$Painel,      # abre o painel (fontes / volume); se o mod já estiver aberto, só pede pra ele abrir
    [string]$Aba = ''     # aba inicial do painel (Fontes, Letra, Volume, Atalhos)
)

# ================= CONFIGURAÇÃO =================
$Config = @{
    PassoShot      = 0.12
    SoberPorMinuto = 0.04
    TamanhoFonte   = 42
    PastaLetras    = (Join-Path $PSScriptRoot 'letras')
    ProcessoJogo   = 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping'
}
# ================================================

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$PastaDados    = Join-Path $env:LOCALAPPDATA 'LyricShot'
# o mod se chamava "Letra Bêbada": traz os ajustes antigos (fonte, volume, sincronia) na primeira vez
$PastaAntiga = Join-Path $env:LOCALAPPDATA 'LetraBebada'
if (-not (Test-Path $PastaDados) -and (Test-Path $PastaAntiga)) { try { Copy-Item $PastaAntiga $PastaDados -Recurse -ErrorAction Stop } catch {} }
$ArquivoConfig = Join-Path $PastaDados 'config.json'
# ajuste de sincronia de cada música (Ctrl+Alt+ , .), lembrado pra próxima vez que ela tocar
$ArquivoSync = Join-Path $PastaDados 'sincronia.json'
$SyncPorMusica = @{}
if (Test-Path $ArquivoSync) { try { (Get-Content $ArquivoSync -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $SyncPorMusica[$_.Name] = [double]$_.Value } } catch {} }
function Save-Sync { try { New-Object PSObject -Property $SyncPorMusica | ConvertTo-Json | Set-Content $ArquivoSync -Encoding UTF8 } catch {} }
$ArquivoLog    = Join-Path $env:TEMP 'LyricShot_overlay.log'
$ArquivoJogo   = Join-Path $env:TEMP 'LyricShot_jogo.txt'
$ArquivoCmd    = Join-Path $env:TEMP 'LyricShot_cmd.txt'     # pedidos de fora (F8 no jogo, Painel.cmd)
$ModoNomes     = @('Vivo', 'Arco', 'Esquerda', 'Direita', 'Baixo', 'Espalhado', 'Onda', 'Escada', 'Pilha', 'Adesivos', 'Manchete')
$VibeNomes     = @('Auto', 'Calma', 'Dancante', 'Pesada', 'Agitada')

function Write-Log([string]$msg) {
    try { Add-Content -Path $ArquivoLog -Value ("[{0:yyyy-MM-dd HH:mm:ss}] {1}" -f (Get-Date), $msg) -Encoding UTF8 } catch {}
    Write-Host $msg
}

# ---------- uma instância só ----------
if (-not $Teste -and -not $Demo) {
    $criado = $false
    $Mutex = New-Object System.Threading.Mutex($true, 'Local\LyricShotOverlay', [ref]$criado)
    if (-not $criado) {
        if ($Painel) { Set-Content -Path $ArquivoCmd -Value 'painel' -Encoding ASCII; Write-Log 'Pedi pro overlay aberto mostrar o painel.' }
        else { Write-Log 'Overlay já está aberto; saindo.' }
        return
    }
}
Remove-Item $ArquivoCmd -ErrorAction SilentlyContinue

# ---------- motor (C#) ----------
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml, System.Runtime.WindowsRuntime
$refs = @([System.Windows.Window].Assembly.Location, [System.Windows.Media.Visual].Assembly.Location,
          [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlType].Assembly.Location,
          [System.Diagnostics.Stopwatch].Assembly.Location) | Select-Object -Unique
$codigo = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'LyricShot.Motor.cs'), [Text.Encoding]::UTF8) + "`n" +
          [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'LyricShot.Painel.cs'), [Text.Encoding]::UTF8)
Add-Type -TypeDefinition $codigo -ReferencedAssemblies $refs -IgnoreWarnings
[LB.U]::FontDir = Join-Path $PSScriptRoot 'fontes'   # fontes do jogo que vêm com o mod
if ($Demo) { [LB.Overlay]::FpsFile = Join-Path $env:TEMP 'LyricShot_fps_demo.txt' }
if ($env:LB_JANELA_ANTIGA) { [LB.Overlay]::GpuMode = $false }   # janela no modo antigo (mais lento), para testes
[LB.U]::IconPath = Join-Path $PSScriptRoot 'icone.png'
$null = [LB.Native]::SetCurrentProcessExplicitAppUserModelID('LyricShot.Mod')   # barra de tarefas: "Lyric Shot", não PowerShell

# ---------- ajustes salvos ----------
$Ajustes = New-Object LB.Prefs
if (Test-Path $ArquivoConfig) {
    try {
        $j = Get-Content $ArquivoConfig -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($p in $j.PSObject.Properties) { if ($null -ne $p.Value) { try { $Ajustes.($p.Name) = $p.Value } catch {} } }
    } catch {}
}
if ($Modo -and $ModoNomes -contains $Modo) { $Ajustes.Modo = $Modo }
if (-not ($ModoNomes -contains [string]$Ajustes.Modo)) { $Ajustes.Modo = 'Vivo' }
if ($Vibe -and $VibeNomes -contains $Vibe) { $Ajustes.Vibe = $Vibe }
if (-not ($VibeNomes -contains [string]$Ajustes.Vibe)) { $Ajustes.Vibe = 'Auto' }
[LB.L]::Set([string]$Ajustes.Idioma)
# texto no idioma escolhido no painel (português ou inglês)
function Tr([string]$pt, [string]$en) { if ([LB.L]::En) { $en } else { $pt } }
function Save-Ajustes {
    try { New-Item -ItemType Directory -Force $PastaDados | Out-Null; ($Ajustes | ConvertTo-Json) | Set-Content -Path $ArquivoConfig -Encoding UTF8 } catch {}
}

# ---------- controle de mídia do Windows ----------
$null = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType = WindowsRuntime]
$null = [Windows.Storage.Streams.IRandomAccessStreamWithContentType, Windows.Storage.Streams, ContentType = WindowsRuntime]
$AsTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
} | Select-Object -First 1
function Wait-Async($Operation, [Type]$ResultType) {
    $task = $AsTask.MakeGenericMethod($ResultType).Invoke($null, @($Operation))
    # o Windows às vezes demora: em vez de travar a letra esperando, desiste e tenta de novo na próxima leitura
    if (-not $task.Wait(3000)) { throw 'o controle de mídia do Windows não respondeu' }
    $task.Result
}
$MediaMgr = $null
for ($tentativa = 1; -not $MediaMgr; $tentativa++) {
    try { $MediaMgr = Wait-Async ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]) }
    catch { if ($tentativa -ge 3) { throw } }
}

function Get-AppName([string]$aumid) {
    if ($aumid -match 'spotify') { return 'Spotify' }
    if ($aumid -match 'brave|chrome|msedge|firefox|opera') { return 'Navegador' }
    return ($aumid -split '[!\\.]')[0]
}

function Get-NowPlaying {
    $sessions = @()
    foreach ($s in $MediaMgr.GetSessions()) { $sessions += $s }
    $tocando = @($sessions | Where-Object { $_.GetPlaybackInfo().PlaybackStatus -eq 'Playing' })
    # dois tocando ao mesmo tempo: continua no que já estava seguindo; senão prefere app de música a uma aba qualquer
    $pick = $tocando | Where-Object { $_.SourceAppUserModelId -eq $script:UltimoApp } | Select-Object -First 1
    if (-not $pick) { $pick = $tocando | Where-Object { $_.SourceAppUserModelId -match 'spotify|deezer|tidal|applemusic|amazonmusic' } | Select-Object -First 1 }
    if (-not $pick) { $pick = $tocando | Select-Object -First 1 }
    if (-not $pick) { $pick = $MediaMgr.GetCurrentSession() }
    if (-not $pick) { return $null }
    $script:UltimoApp = $pick.SourceAppUserModelId
    $props   = Wait-Async ($pick.TryGetMediaPropertiesAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
    $tl      = $pick.GetTimelineProperties()
    $info    = $pick.GetPlaybackInfo()
    $playing = $info.PlaybackStatus -eq 'Playing'
    # vídeo em 1,5x / 2x (YouTube): a letra anda na mesma velocidade
    $vel     = if ($info.PlaybackRate) { [math]::Max([double]0.25, [math]::Min([double]4, [double]$info.PlaybackRate)) } else { 1.0 }
    $pos     = $tl.Position.TotalSeconds
    $updated = $tl.LastUpdatedTime.UtcDateTime
    if ($playing -and $updated.Year -gt 2000) {
        $delta = ([DateTime]::UtcNow - $updated).TotalSeconds
        if ($delta -gt 0 -and $delta -lt 3600) { $pos += $delta * $vel }
    }
    if (-not $props.Title) { return $null }
    @{ App = Get-AppName $pick.SourceAppUserModelId; Artist = [string]$props.Artist; Title = [string]$props.Title
       Duration = $tl.EndTime.TotalSeconds; Position = $pos; Playing = $playing; Vel = $vel }
}

# capa do álbum: busca pelo nome da música na pesquisa pública do iTunes (serve pra Spotify e YouTube Music)
$CoverScript = {
    param($Cands)
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    foreach ($c in $Cands) {
        $wc = New-Object Net.WebClient
        $wc.Encoding = [Text.Encoding]::UTF8
        $wc.Headers.Add('User-Agent', 'LyricShot/1.3 (overlay de letras)')
        try {
            $q = ("$($c[0]) $($c[1])").Trim()
            $r = $wc.DownloadString('https://itunes.apple.com/search?media=music&entity=song&limit=1&term=' + [uri]::EscapeDataString($q)) | ConvertFrom-Json
            $art = @($r.results)[0].artworkUrl100
            if ($art) { return , $wc.DownloadData(($art -replace '100x100bb', '200x200bb')) }
        } catch {} finally { $wc.Dispose() }
    }
    return $null
}
function Get-CoverPalette([byte[]]$bytes) {
    if (-not $bytes -or $bytes.Length -lt 100) { return $null }
    try { return [LB.U]::CoverPalette((New-Object IO.MemoryStream(, $bytes))) } catch { return $null }
}

# ---------- letras ----------
# Títulos de vídeo do YouTube vêm sujos: "Artista - Música (Clipe Oficial) [4K] | Canal". Aqui vira uma lista
# de tentativas (artista, música), da mais provável pra menos provável.
$JunkWords = 'official|oficial|video|vídeo|videoclipe|clipe|clip|lyric|lyrics|letra|legendad|tradu|audio|áudio|visuali[sz]er|\bhd\b|\b4k\b|\b8k\b|\bmv\b|\bm/v\b|remaster|color coded|sub español|subtitulad|performance video|music video|dance video|1 hour|1 hora|\bloop\b|ao vivo|live|acústic|acoustic|sped up|slowed|reverb|nightcore|8d audio|prod\.|explicit|clean version'
$SobraFrases = 'official\s+(music\s+|lyrics?\s+|hd\s+)?(video|audio|visuali[sz]er)|lyrics?\s+video|v[ií]deo\s*clipe(\s+oficial)?|v[ií]deo\s+oficial|clipe\s+oficial|[áa]udio\s+oficial'
function Get-CleanTitle([string]$s, [switch]$AllBrackets) {
    if (-not $s) { return '' }
    $s = [regex]::Replace($s, '[←-⯿☀-➿]|[\uD800-\uDBFF][\uDC00-\uDFFF]|️', '')   # emojis e símbolos
    $s = $s -replace '#\S+', ''                                       # hashtags
    $s = ($s -split '\s+[|｜]\s+')[0]                                  # "Música | Canal"
    $s = $s -replace '\s+(//|•|·)\s+', ' - '                          # "Artista // Música"
    $prev = ''
    while ($prev -ne $s) {                                            # tira (Clipe Oficial) [4K] etc., até não sobrar
        $prev = $s
        if ($AllBrackets) { $s = $s -replace '\s*[\(\[\{【][^\)\]\}】]*[\)\]\}】]', '' }
        else { $s = [regex]::Replace($s, "\s*[\(\[\{【][^\)\]\}】]*($JunkWords)[^\)\]\}】]*[\)\]\}】]", '', 'IgnoreCase') }
    }
    # sobras sem parênteses: "Música - Vídeo Oficial do DVD", "Música LETRA", "Música Lyrics", "Música Clipe Oficial".
    # Só frases que nunca são nome de música ("Video Games" e "Official Girl" ficam inteiras)
    $s = [regex]::Replace($s, "\s+[-–—]\s+($SobraFrases|com letra|legendad[oa]|dvd)\b.*$", '', 'IgnoreCase')
    $s = [regex]::Replace($s, "(?<=\S)\s+($SobraFrases|(com|with|e)\s+(letra|lyrics?)|letra|lyrics?|legendad[oa]|tradu[çc][ãa]o)(\s+(hd|hq|4k))?\s*$", '', 'IgnoreCase')
    $s = [regex]::Replace($s, '\s+(ft\.?|feat\.?|featuring|part\.?|participação( especial)?)\s+.+$', '', 'IgnoreCase')   # "ft. Fulano" no fim
    $s = $s -replace '[“”"]', '' -replace '\s{2,}', ' '
    return $s.Trim(" -–—:,.'".ToCharArray())
}
function Get-CleanArtist([string]$a) {
    if (-not $a) { return '' }
    $a = $a -replace '\s*-\s*Topic$', '' -replace '\s*-\s*Tópico$', '' -replace 'VEVO$', '' -replace '\s+(Official|Oficial|Music|Channel|Canal)$', ''
    $a = [regex]::Replace($a, '\s*(,|\bft\.?|\bfeat\.?|\bfeaturing)\s+.+$', '', 'IgnoreCase')    # só o artista principal (duplas tipo "Jorge & Mateus" ficam inteiras)
    return $a.Trim()
}
function Get-SearchCandidates([string]$artist, [string]$title, [string]$App = '') {
    $list = New-Object System.Collections.Generic.List[object]
    $seen = @{}
    $add = { param($a, $t) $a = Get-CleanArtist $a; if (-not $t) { return }; $k = ("$a|$t").ToLowerInvariant(); if (-not $seen.ContainsKey($k)) { $seen[$k] = 1; $list.Add(@($a, $t)) } }
    $art = Get-CleanArtist $artist
    $tt  = Get-CleanTitle $title
    $tt0 = Get-CleanTitle $title -AllBrackets
    # "Artista - Música", "Artista – Música", "Artista: Música", 'Artista "Música"'
    $split = $null
    foreach ($src in @($tt, $tt0)) {
        if ($src -match '^(.+?)\s+[-–—~]\s+(.+)$') { $split = @($matches[1], $matches[2]); break }
        if ($src -match '^([^:]{2,40}):\s+(.+)$') { $split = @($matches[1], $matches[2]); break }
    }
    if (-not $split -and $title -match '^(.+?)\s+["“](.+?)["”]') { $split = @($matches[1], $matches[2]) }
    if ($split) {
        $sa = Get-CleanArtist $split[0]; $st = Get-CleanTitle $split[1]; $st0 = Get-CleanTitle $split[1] -AllBrackets
        $na = ($art.ToLowerInvariant() -replace '[^\p{L}\p{N}]+', ''); $nl = ($sa.ToLowerInvariant() -replace '[^\p{L}\p{N}]+', '')
        $sufixo = -not ($na -and $na -eq $nl) -and $split[1] -match "^($JunkWords|remix|edit|version|versão|mix|bonus|demo|radio)"   # "Música - Ao Vivo" / "Música - Remastered 2011"
        $canal  = -not $art -or $artist -match 'VEVO$|-\s*T[oó]pic' -or ($na -and $nl -and ($na.Contains($nl) -or $nl.Contains($na)))
        if ($sufixo) {
            # Spotify: "Música - Ao Vivo" → a música é o lado esquerdo
            & $add $art (Get-CleanTitle $split[0]); & $add $art $tt; & $add $art $tt0
        } elseif ($canal) {
            # YouTube: "Artista - Música (Clipe Oficial)" num canal do próprio artista
            & $add $sa $st; & $add $sa $st0; & $add $art $st
        } elseif ($App -eq 'Navegador') {
            # vídeo num canal que não é do artista ("Letras BR"): o título é que manda; o nome do canal fica por último
            & $add $sa $st; & $add $sa $st0; & $add (Get-CleanArtist $split[1]) (Get-CleanTitle $split[0]); & $add $art $tt
        } else {
            # Spotify/YouTube Music: o artista já vem certo; o " - " é parte do nome da música
            & $add $art $tt; & $add $art $tt0; & $add $sa $st; & $add $sa $st0
        }
        & $add (Get-CleanArtist $split[1]) (Get-CleanTitle $split[0])   # às vezes é "Música - Artista"
    } else {
        & $add $art $tt; & $add $art $tt0
        & $add '' $tt0
    }
    return , $list.ToArray()
}

$FetchScript = {
    param($Cands, [double]$Duration)
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    function Get-Json([string]$url) {
        # com limite de tempo: o WebClient espera até 100 s calado, e a música acaba antes de a letra chegar
        $rq = [Net.HttpWebRequest]::Create($url)
        $rq.UserAgent = 'LyricShot/1.3 (overlay de letras)'; $rq.Timeout = 12000; $rq.ReadWriteTimeout = 12000
        $rs = $rq.GetResponse()
        try { $rd = New-Object IO.StreamReader($rs.GetResponseStream(), [Text.Encoding]::UTF8); $rd.ReadToEnd() | ConvertFrom-Json } finally { $rs.Close() }
    }
    # compara sem acento, espaço e pontuação: "Legiao" = "Legião"
    function N([string]$s) { if (-not $s) { return '' }; (($s.Normalize([Text.NormalizationForm]::FormD) -replace '\p{Mn}+', '').ToLowerInvariant() -replace '[^\p{L}\p{N}]+', '') }
    # achou uma versão com a duração da que está tocando? (senão vale procurar mais um pouco)
    function Serve($l) { foreach ($r in $l) { if ($Duration -le 0 -or [math]::Abs([double]$r.duration - $Duration) -le 6) { return $true } }; return $false }
    # o resultado tem que ser a mesma música (a busca livre às vezes devolve qualquer coisa)
    function Confere($r, $c) {
        $a = N $r.trackName; $b = N $c[1]
        if (-not $a -or -not $b) { return $false }
        if (-not $c[0]) {
            # sem artista: só aceita o nome exato E a mesma duração (senão pega música homônima de outro artista)
            if ($a -ne $b) { return $false }
            return $Duration -gt 0 -and $r.duration -and [math]::Abs([double]$r.duration - $Duration) -le 3
        }
        if (-not ($a.Contains($b) -or $b.Contains($a))) { return $false }
        if ([math]::Min($a.Length, $b.Length) / [math]::Max($a.Length, $b.Length) -lt 0.5) { return $false }   # "rock" não é "rockrock remix ao vivo"
        if ($c[0]) { $x = N $r.artistName; $y = N $c[0]; if ($x -and $y -and -not ($x.Contains($y) -or $y.Contains($x))) { return $false } }
        return $true
    }
    $sync = New-Object System.Collections.Generic.List[object]; $plain = New-Object System.Collections.Generic.List[object]
    $n = 0; $falhas = 0
    foreach ($c in $Cands) {
        if ($n -ge 9 -or ($sync.Count -gt 0 -and $n -ge 4)) { break }
        $urls = @()
        $u = 'https://lrclib.net/api/search?track_name=' + [uri]::EscapeDataString($c[1])
        if ($c[0]) { $u += '&artist_name=' + [uri]::EscapeDataString($c[0]) }
        $urls += $u
        $urls += 'https://lrclib.net/api/search?q=' + [uri]::EscapeDataString(("$($c[0]) $($c[1])").Trim())
        foreach ($url in $urls) {
            $n++
            try {
                $res = Get-Json $url   # no PowerShell 5 a lista do JSON chega como um objeto só: o foreach abaixo é que abre
                foreach ($r in $res) {
                    if (-not $r -or $r.instrumental) { continue }
                    if (-not (Confere $r $c)) { continue }
                    if ($r.syncedLyrics) { $sync.Add($r) } elseif ($r.plainLyrics) { $plain.Add($r) }
                }
            } catch { $falhas++ }
            if (Serve $sync) { break }
        }
        if ((Serve $sync) -or $falhas -ge 3) { break }
    }
    $pickBest = {
        param($l)
        $arr = $l.ToArray()
        if ($Duration -gt 0) { $arr = @($arr | Sort-Object { [math]::Abs([double]$_.duration - $Duration) }) }
        $arr[0]
    }
    if ($sync.Count -gt 0) { $b = & $pickBest $sync; return @{ Kind = 'sync'; Text = [string]$b.syncedLyrics; Name = "$($b.artistName) - $($b.trackName)"; Dur = [double]$b.duration } }
    if ($plain.Count -gt 0) { $b = & $pickBest $plain; return @{ Kind = 'plain'; Text = [string]$b.plainLyrics; Name = "$($b.artistName) - $($b.trackName)"; Dur = [double]$b.duration } }
    if ($falhas -gt 0) { return @{ Kind = 'erro' } }     # não é "sem letra": a internet ou o site falhou, dá pra tentar de novo
    return $null
}

function Get-Normalized([string]$s) { (($s.Normalize([Text.NormalizationForm]::FormD) -replace '\p{Mn}+', '').ToLowerInvariant() -replace '[^\p{L}\p{N}]+', '') }

function Find-LocalLrc($np) {
    if (-not (Test-Path $Config.PastaLetras)) { return $null }
    $want = Get-Normalized $np.Title
    if (-not $want) { return $null }
    foreach ($f in Get-ChildItem -Path $Config.PastaLetras -Filter *.lrc -ErrorAction SilentlyContinue) {
        $n = Get-Normalized $f.BaseName
        if ($n -eq $want -or $n.EndsWith($want) -or ($n.Length -ge 4 -and $want.Contains($n))) {
            return [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
        }
    }
    return $null
}

function ConvertFrom-Lrc([string]$text) {
    $inv = [Globalization.CultureInfo]::InvariantCulture
    $lines = New-Object System.Collections.Generic.List[object]
    foreach ($raw in ($text -split "`r?`n")) {
        $ms = [regex]::Matches($raw, '\[(\d+):(\d+(?:[.:]\d+)?)\]')
        if ($ms.Count -eq 0) { continue }
        $txt = ([regex]::Replace($raw, '\[[^\]]*\]', '')).Trim().Normalize()   # Normalize: acento grudado na letra (vem separado em alguns .lrc)
        foreach ($m in $ms) {
            $sec = [int]$m.Groups[1].Value * 60 + [double]::Parse(($m.Groups[2].Value -replace ':', '.'), $inv)
            $lines.Add([pscustomobject]@{ T = $sec; Text = $txt; Refrao = $false })
        }
    }
    $sorted = @($lines | Sort-Object T)
    Set-Refrao $sorted
    return , $sorted
}

# linhas que se repetem bastante = refrão
function Set-Refrao($sorted) {
    $count = @{}
    foreach ($l in $sorted) { if ($l.Text) { $count[$l.Text] = 1 + [int]$count[$l.Text] } }
    $min = 3
    if (-not ($count.Values | Where-Object { $_ -ge 3 })) { $min = 2 }
    foreach ($l in $sorted) { if ($l.Text -and $count[$l.Text] -ge $min) { $l.Refrao = $true } }
}

# letra SEM tempo (só o texto): espalha as linhas pela duração da música, linhas maiores ganham mais tempo,
# e cada estrofe nova ganha uma pausa. Não fica perfeito, mas acompanha a música (dá pra ajustar com Ctrl+Alt+, e .)
function ConvertFrom-Plain([string]$text, [double]$dur, [double]$durLetra) {
    $raw = @($text -split "`r?`n" | ForEach-Object { $_.Trim().Normalize() })
    $items = New-Object System.Collections.Generic.List[object]
    $pausa = $false
    foreach ($r in $raw) {
        if (-not $r) { $pausa = $true; continue }
        if ($r -match '^\[.*\]$') { $pausa = $true; continue }     # [Refrão], [Verse 1]...
        $items.Add(@{ Text = $r; W = 1.4 + $r.Length * 0.055; Gap = $(if ($pausa -and $items.Count -gt 0) { 2.5 } else { 0 }) })
        $pausa = $false
    }
    if ($items.Count -eq 0) { return , @() }
    if ($dur -le 0) { $dur = $(if ($durLetra -gt 0) { $durLetra } else { $items.Count * 3.2 + 20 }) }
    $ini = [math]::Min(12, $dur * 0.07); $fim = $dur * 0.93
    $total = 0.0; foreach ($it in $items) { $total += $it.W + $it.Gap }
    $k = ($fim - $ini) / $total
    $lines = New-Object System.Collections.Generic.List[object]
    $pos = $ini
    foreach ($it in $items) {
        $pos += $it.Gap * $k
        $lines.Add([pscustomobject]@{ T = $pos; Text = $it.Text; Refrao = $false })
        $pos += $it.W * $k
    }
    $sorted = $lines.ToArray()
    Set-Refrao $sorted
    return , $sorted
}

# palavras por segundo cantadas (plano B para a vibe quando não dá para ouvir o som)
function Get-LyricRate($lyr) {
    $words = 0.0; $secs = 0.0
    for ($i = 0; $i -lt $lyr.Count - 1; $i++) {
        $gap = $lyr[$i + 1].T - $lyr[$i].T
        if ($lyr[$i].Text -and $gap -gt 0.3 -and $gap -lt 12) { $words += @($lyr[$i].Text -split '\s+' | Where-Object { $_ }).Count; $secs += $gap }
    }
    if ($secs -lt 5) { return 0.0 }
    return $words / $secs
}

function Get-NivelNome([double]$d) {
    [LB.L]::Nivel($d)
}

# letra de demonstração (texto original do mod)
$DemoLrc = @"
[00:01.00] Lyric Shot ligado no talo
[00:04.20] a deusa levanta o copo e sorri
[00:07.60] mais um shot e a cabeça gira
[00:10.80] mais um shot e a cabeça gira
[00:14.00] as palavras dançam pelo cenário
[00:17.40] da esquerda pra direita sem parar
[00:20.80] mais um shot e a cabeça gira
[00:24.00] e o mundo inteiro vira um arco
[00:27.40] segura a letra que ela vai fugir
[00:30.80] mais um shot e a cabeça gira
[00:34.00]
[00:38.00] fim do demo
"@

# =================== MODO TESTE (sem janela) ===================
if ($Teste) {
    $np = Get-NowPlaying
    if (-not $np) { Write-Host 'Nada tocando no controle de mídia do Windows.'; return }
    Write-Host ("Tocando agora: {0} - {1}  [{2}]  {3:n1}s / {4:n1}s  ({5})" -f $np.Artist, $np.Title, $np.App, $np.Position, $np.Duration, $(if ($np.Playing) { 'tocando' } else { 'pausado' }))
    $pal = Get-CoverPalette (& $CoverScript (Get-SearchCandidates $np.Artist $np.Title $np.App))
    Write-Host ("Cores da capa: {0}" -f $(if ($pal) { ($pal | ForEach-Object { $_.ToString() }) -join '  ' } else { '(sem capa colorida / não achou)' }))
    $lrc = Find-LocalLrc $np
    if ($lrc) { $lyr = ConvertFrom-Lrc $lrc; Write-Host 'Letra local (.lrc)' }
    else {
        $cands = Get-SearchCandidates $np.Artist $np.Title $np.App
        Write-Host ("Buscando como: {0}" -f (($cands | ForEach-Object { "[$($_[0])] $($_[1])" }) -join '  ·  '))
        $r = & $FetchScript $cands $np.Duration
        if (-not $r) { Write-Host 'Sem letra para essa música.'; return }
        Write-Host ("Achou: {0} ({1})" -f $r.Name, $(if ($r.Kind -eq 'sync') { 'sincronizada' } else { 'sem tempo: vai ser estimada' }))
        $lyr = if ($r.Kind -eq 'sync') { ConvertFrom-Lrc $r.Text } else { ConvertFrom-Plain $r.Text $np.Duration $r.Dur }
    }
    Write-Host ("Letra: {0} linhas, {1} de refrão" -f $lyr.Count, @($lyr | Where-Object Refrao).Count)
    $sample = ($lyr | Where-Object { $_.Text.Length -gt 15 } | Select-Object -First 1).Text
    foreach ($lv in 0, 0.3, 0.5, 0.7, 0.9) { Write-Host ("{0,-10} {1}" -f (Get-NivelNome $lv), [LB.Drunk]::Scramble($sample, $lv, 42)) }
    $am = New-Object LB.AudioMeter
    $am.LyricRate = Get-LyricRate $lyr
    $am.Start()
    Write-Host ("Letra: {0:n2} palavras/s. Escutando o som por 12 s..." -f $am.LyricRate)
    for ($k = 1; $k -le 6; $k++) {
        Start-Sleep -Seconds 2
        $v = $am.Classify([LB.U]::Now)
        Write-Host ("  {0,2}s  ativo={1}  BPM={2,5:n0}  batidas/s={3:n2}  volume={4:n2}  graves={5:n2}  -> {6}  {7}" -f ($k * 2), $am.Active([LB.U]::Now), $am.Bpm, $am.OnsetRate, $am.Loud, $am.BassShare, [LB.AudioMeter]::VibeNames[$am.Vibe], $am.Error)
    }
    $am.Stop()
    return
}

# =================== OVERLAY ===================
$ov    = New-Object LB.Overlay
$win   = $ov.Window
$stage = $ov.Stage
$hud   = $ov.Hud
$audio = $ov.Audio
function Set-VibeForced { $audio.Forced = [array]::IndexOf($VibeNomes, [string]$Ajustes.Vibe) - 1 }
Set-VibeForced
if ($Demo) { $audio.Synthetic = $true }
$audio.Start()
$stage.BaseSize = $Config.TamanhoFonte
function Set-StageGeometry { $stage.HeadX = [double]$Ajustes.HeadX; $stage.HeadY = [double]$Ajustes.HeadY; $stage.Radius = [double]$Ajustes.Raio }
Set-StageGeometry

$S = @{
    Bebedeira = [math]::Max([double]0, [math]::Min([double]1, $(if ($Bebedeira -gt 1) { $Bebedeira / 100 } else { $Bebedeira })))
    EffD = 0.0; Offset = 0.0; Hidden = $false; DoJogo = $false; JogoVisto = $false; JogoUltimo = -1.0
    Track = $null; TrackKey = ''; TrackSeed = 0; Lyrics = $null; Status = (Tr 'nenhuma música tocando' 'no song playing'); Fetch = $null
    LocalPos = 0.0; Playing = $false; Vel = 1.0; FetchDur = 0.0; Refeitas = 0; DurVista = 0.0; Falhas = 0; TentarEm = [DateTime]::MaxValue
    LastPoll = [DateTime]::MinValue; LastFrame = [DateTime]::UtcNow; LastTop = [DateTime]::UtcNow; LastGameCheck = [DateTime]::UtcNow
    GameMissing = 0; Keys = @{}; LastError = ''
    LastId = [int]::MinValue; CurMode = 0; VerseMode = 0; ChorusMode = 0; ModeLeft = 0; WasChorus = $false; LastSig = ''; LastPreview = $null
    Calib = $false; LastVibe = -1; LastCmd = [DateTime]::UtcNow
    Cover = $null; NextApagao = 0.0; VoltaToast = -1.0
    Hist = (New-Object 'System.Collections.Generic.Queue[object]'); BustedAntes = $false; VomitoEm = -100.0; ResumoFeito = $false
}

# resumo da noitada: salva o cartão e mostra numa janelinha na frente de tudo (uma vez só por noite)
function Show-Resumo {
    if ($S.ResumoFeito -or -not $Ajustes.ResumoAuto -or $Demo -or -not $ov.Sessao.TemConteudo) { return }
    $S.ResumoFeito = $true
    try {
        $cartao = $ov.Sessao.SalvarCartao(); Write-Log "resumo salvo: $cartao"
        $mostrar = Join-Path $PSScriptRoot 'MostrarResumo.ps1'
        if (Test-Path $mostrar) {
            Start-Process powershell -WindowStyle Hidden -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-STA', '-File', "`"$mostrar`"", '-Imagem', "`"$cartao`"", '-Idioma', $(if ([LB.L]::En) { 'en' } else { 'pt' }))
        } else { Start-Process $cartao }
    } catch { Write-Log "erro no resumo: $($_.Exception.Message)" }
}
# apagão: tela escura por um instante, a letra some por uns segundos e volta pulada
function Start-Apagao {
    if ($ov.InBlackout) { return }
    $ov.Apagao(); $ov.Sessao.Apagou()
    $S.VoltaToast = $stage.ForgetUntil + 0.3
}
$Rand = New-Object System.Random

# ---------- painel (fontes, letra, volume) ----------
$PainelUI = New-Object LB.Painel($ov, $Ajustes)
$PainelUI.add_Changed({
    Save-Ajustes; Set-VibeForced
    $S.LastId = [int]::MinValue; $S.LastSig = ''; $S.ModeLeft = 0     # redesenha a linha com o visual novo
})
function Switch-Painel {
    $PainelUI.Toggle()
    if ($PainelUI.IsOpen) { $hud.Toast((Tr 'PAINEL ABERTO  ·  Esc fecha' 'PANEL OPEN  ·  Esc closes'), 1.4, $false) }
}

$Pool =[runspacefactory]::CreateRunspacePool(1, 2); $Pool.Open()

if ($Demo) {
    $S.Lyrics = ConvertFrom-Lrc $DemoLrc
    $S.Track = @{ App = 'demo'; Artist = 'Mod'; Title = 'Demo do Lyric Shot'; Playing = $true; Position = 0; Duration = 40 }
    $S.TrackKey = 'demo'; $S.TrackSeed = 7; $S.Status = ''; $S.Playing = $true
    $ov.Sessao.Musica('Demo do Lyric Shot', 'Mod')
    if ($Ajustes.AvisoMusica) { $hud.NowPlaying('Demo do Lyric Shot', 'Mod', 6) }
    $audio.LyricRate = Get-LyricRate $S.Lyrics
}

function Test-Combo([int]$vk) {
    $down = [LB.Native]::Down(0x11) -and [LB.Native]::Down(0x12) -and [LB.Native]::Down($vk)
    $was = [bool]$S.Keys[$vk]
    $S.Keys[$vk] = $down
    return ($down -and -not $was)
}

function Start-LyricsFetch($np) {
    if ($S.Fetch) { try { $S.Fetch.PS.Stop(); $S.Fetch.PS.Dispose() } catch {} }
    $ps = [powershell]::Create(); $ps.RunspacePool = $Pool
    $null = $ps.AddScript($FetchScript).AddArgument((Get-SearchCandidates $np.Artist $np.Title $np.App)).AddArgument([double]$np.Duration)
    $S.Fetch = @{ PS = $ps; Handle = $ps.BeginInvoke(); Key = $S.TrackKey }; $S.FetchDur = [double]$np.Duration; $S.TentarEm = [DateTime]::MaxValue
}

function Receive-Lyrics {
    if (-not $S.Fetch -or -not $S.Fetch.Handle.IsCompleted) { return }
    $f = $S.Fetch; $S.Fetch = $null
    $result = $null
    try { $result = @($f.PS.EndInvoke($f.Handle)) | Where-Object { $_ -is [hashtable] } | Select-Object -First 1 } catch {}
    $f.PS.Dispose()
    if ($f.Key -ne $S.TrackKey) { return }
    if ($result -and $result.Kind -eq 'sync') {
        $S.Lyrics = ConvertFrom-Lrc ([string]$result.Text); $S.Status = ''; $audio.LyricRate = Get-LyricRate $S.Lyrics
        $durM = if ($S.Track) { [double]$S.Track.Duration } else { 0 }
        $aviso = if ($durM -gt 0 -and [math]::Abs([double]$result.Dur - $durM) -gt 4) { ' · DURAÇÕES DIFERENTES, pode atrasar' } else { '' }
        Write-Log ("letra: {0} (sincronizada · letra {1:0}s, música {2:0}s{3})" -f $result.Name, [double]$result.Dur, $durM, $aviso)
    } elseif ($result -and $result.Kind -eq 'plain') {
        $dur = if ($S.Track) { [double]$S.Track.Duration } else { 0 }
        $S.Lyrics = ConvertFrom-Plain ([string]$result.Text) $dur ([double]$result.Dur); $S.Status = (Tr 'letra com tempo estimado' 'lyrics with estimated timing')
        $audio.LyricRate = Get-LyricRate $S.Lyrics
        $hud.Toast((Tr 'letra sem sincronia  ·  tempo estimado (Ctrl+Alt+ , . ajusta)' 'lyrics not synced  ·  estimated timing (Ctrl+Alt+ , . adjusts)'), 3, $false)
        Write-Log "letra: $($result.Name) (sem tempo, estimada)"
    } elseif ($S.Lyrics) {
        return      # era só uma segunda busca e ela não achou nada melhor: fica com a letra que já tinha
    } elseif ($result -and $result.Kind -eq 'erro' -and $S.Falhas -lt 3) {
        $S.Falhas++; $S.TentarEm = [DateTime]::UtcNow.AddSeconds(6 * $S.Falhas)
        $S.Status = (Tr 'site de letras não respondeu, tentando de novo...' 'lyrics site did not answer, trying again...')
        Write-Log "busca falhou (tentativa $($S.Falhas)): $($S.TrackKey)"
    } else {
        $S.Lyrics = $null; $S.Status = (Tr 'sem letra pra essa música' 'no lyrics for this song'); $hud.Toast($S.Status, 2.2, $false)
        if ($S.Track) { Write-Log "sem letra: $($S.Track.Artist) | $($S.Track.Title)" }
    }
}

function Update-Media {
    $np = $null
    # erro passageiro do Windows: mantém a música que já estava (antes ela era esquecida e a letra buscada de novo)
    try { $np = Get-NowPlaying } catch { return }
    if (-not $np) {
        $S.Track = $null; $S.TrackKey = ''; $S.Lyrics = $null; $S.Status = (Tr 'nenhuma música tocando' 'no song playing'); $S.Playing = $false
        $ov.Sessao.Musica($null, $null); $stage.CoverPal = $null
        return
    }
    $key = "$($np.Artist)|$($np.Title)"
    if ($key -ne $S.TrackKey) {
        $S.TrackKey = $key; $S.TrackSeed = $key.GetHashCode() -band 0xFFFF
        $S.Lyrics = $null; $S.LocalPos = $np.Position; $S.LastId = [int]::MinValue
        # cada música com o seu ajuste (antes o ajuste de uma música passava pras outras e desregulava tudo)
        $S.Offset = if ($SyncPorMusica.ContainsKey($key)) { $SyncPorMusica[$key] } else { 0.0 }
        $ov.Sessao.Musica($np.Title, $np.Artist)
        $stage.CoverPal = $null
        if ($Ajustes.CoresCapa) { Start-CoverFetch $np }
        if ($Ajustes.AvisoMusica) { $hud.NowPlaying([string]$np.Title, [string]$np.Artist, 6) }
        $local = Find-LocalLrc $np
        $audio.LyricRate = 0
        if ($local) { $S.Lyrics = ConvertFrom-Lrc $local; $S.Status = (Tr 'letra local' 'local lyrics'); $audio.LyricRate = Get-LyricRate $S.Lyrics }
        else { $S.Status = (Tr 'procurando letra...' 'looking for lyrics...'); Start-LyricsFetch $np }
        $S.LetraLocal = [bool]$local; $S.Refeitas = 0; $S.DurVista = 0.0; $S.Falhas = 0
    } elseif (-not $S.LetraLocal) {
        # o navegador às vezes informa a duração atrasada (ou a de um anúncio): se ela mudou e firmou, procura de novo
        $mudou = $np.Duration -gt 0 -and [math]::Abs($np.Duration - $S.FetchDur) -gt 4
        $firme = [math]::Abs($np.Duration - $S.DurVista) -lt 0.5
        $S.DurVista = [double]$np.Duration
        if ($mudou -and $firme -and $S.Refeitas -lt 2 -and -not $S.Fetch) { $S.Refeitas++; Start-LyricsFetch $np }
        elseif ([DateTime]::UtcNow -ge $S.TentarEm -and -not $S.Fetch) { Start-LyricsFetch $np }
    }
    $S.Track = $np; $S.Playing = $np.Playing; $S.Vel = [double]$np.Vel
    # o relógio local anda sozinho entre as leituras; se escorregou do player, corrige
    $dif = $np.Position - $S.LocalPos
    if ([math]::Abs($dif) -gt 0.35) { $S.LocalPos = $np.Position } elseif ($np.Playing) { $S.LocalPos += $dif * 0.5 }
}

function Start-CoverFetch($np) {
    if ($S.Cover) { try { $S.Cover.PS.Stop(); $S.Cover.PS.Dispose() } catch {} }
    $ps = [powershell]::Create(); $ps.RunspacePool = $Pool
    $null = $ps.AddScript($CoverScript).AddArgument((Get-SearchCandidates $np.Artist $np.Title $np.App))
    $S.Cover = @{ PS = $ps; Handle = $ps.BeginInvoke(); Key = $S.TrackKey }
}

function Receive-Cover {
    if (-not $S.Cover -or -not $S.Cover.Handle.IsCompleted) { return }
    $f = $S.Cover; $S.Cover = $null
    $bytes = $null
    try { $out = $f.PS.EndInvoke($f.Handle); if ($out.Count -gt 0) { $bytes = [byte[]]$out[0] } } catch {}
    $f.PS.Dispose()
    if ($f.Key -ne $S.TrackKey) { return }
    $pal = Get-CoverPalette $bytes
    if ($pal) { $stage.CoverPal = $pal; $ov.Sessao.Cor($pal[1]); $hud.NowPlayingColor($pal[1]); $S.LastSig = '' }
}

function Update-Bridge($now, [double]$t) {
    $was = $S.DoJogo
    $S.DoJogo = $false
    if (Test-Path $ArquivoJogo) {
        $fi = Get-Item $ArquivoJogo
        if (($now - $fi.LastWriteTimeUtc).TotalSeconds -lt 20) {   # 20 s de folga: em loading/menus o jogo pode demorar pra mandar
            try {
                # bebedeira;bruto;busted;alcoolAtual;alcoolMax;totalConsumido  (os 4 últimos vêm do mod novo)
                $p = ([IO.File]::ReadAllText($ArquivoJogo).Trim()) -split ';'
                $inv = [Globalization.CultureInfo]::InvariantCulture
                $v = [double]::Parse($p[0], $inv)
                $v = [math]::Max([double]0, [math]::Min([double]1, $v))
                $busted = $p.Count -ge 3 -and $p[2] -eq '1'
                $cur = if ($p.Count -ge 4) { [double]::Parse($p[3], $inv) } else { -1 }
                $mx  = if ($p.Count -ge 5) { [double]::Parse($p[4], $inv) } else { -1 }
                # guarda os últimos 2 s pra pegar quedas que acontecem aos poucos
                $S.Hist.Enqueue(@($t, $v, $cur)); while ($S.Hist.Count -gt 0 -and $t - $S.Hist.Peek()[0] -gt 2.0) { $null = $S.Hist.Dequeue() }
                if ($S.JogoUltimo -ge 0) {
                    if ($v - $S.JogoUltimo -gt 0.004) { if ($ov.Sessao.Shot()) { $stage.Shot($t, $false); $hud.Pulse($t) } }
                    $picoV = 0.0; $picoC = -1.0
                    foreach ($h in $S.Hist) { if ($h[1] -gt $picoV) { $picoV = $h[1] }; if ($h[2] -gt $picoC) { $picoC = $h[2] } }
                    $vomitou = ($busted -and -not $S.BustedAntes) -or ($picoV - $v -gt 0.25) -or
                               ($cur -ge 0 -and $mx -gt 0 -and $picoC - $cur -ge [math]::Max(2, $mx * 0.3))
                    if ($vomitou -and $t -gt $S.VomitoEm + 4) {
                        $S.VomitoEm = $t; $S.Hist.Clear()
                        Write-Log ("vômito detectado (busted={0}, bebedeira {1:0.00}->{2:0.00}, álcool {3}->{4})" -f $busted, $picoV, $v, $picoC, $cur)
                        $stage.Shot($t, $true); $hud.Pulse($t); $ov.Sessao.Vomito()
                        if ($Ajustes.Apagao) { Start-Apagao }
                    }
                }
                $S.BustedAntes = $busted
                $S.JogoUltimo = $v; $S.Bebedeira = $v; $S.DoJogo = $true
            } catch {}
        }
    }
    # a câmera do jogo chega a cada quadro, até em menus e na parte 3D (onde a personagem com a bebedeira não existe):
    # se ela está chegando, o jogo está vivo. Aí só fica sem a bebedeira nova, sem aviso de "desconectado".
    if (-not $S.DoJogo) {
        $fc = [IO.Path]::Combine($env:TEMP, 'LyricShot_cam3d.txt')
        try { if ([IO.File]::Exists($fc) -and ($now - [IO.File]::GetLastWriteTimeUtc($fc)).TotalSeconds -lt 5) { $S.DoJogo = $true } } catch {}
    }
    if ($S.DoJogo -and -not $was) { if (-not $S.JogoVisto) { $hud.Toast((Tr 'JOGO CONECTADO  ·  bebedeira ao vivo' 'GAME CONNECTED  ·  live drunkenness'), 2.4, $false) }; $S.JogoVisto = $true }
    if ($was -and -not $S.DoJogo) { $hud.Toast((Tr 'jogo desconectado  ·  modo manual' 'game disconnected  ·  manual mode'), 2.4, $false); $S.JogoUltimo = -1.0 }
}

function Invoke-Hotkeys([double]$t) {
    if (Test-Combo 0x42) { $S.Bebedeira = [math]::Min([double]1, $S.Bebedeira + $Config.PassoShot); $stage.Shot($t, $false); $null = $ov.Sessao.Shot() }
    if (Test-Combo 0x4E) { $S.Bebedeira = [math]::Max([double]0, $S.Bebedeira - $Config.PassoShot); $hud.Toast((Tr 'água...' 'water...'), 1.2, $false) }
    if (Test-Combo 0x30) { $S.Bebedeira = 0; $hud.Toast((Tr 'sóbrio de novo' 'sober again'), 1.4, $false) }
    if (Test-Combo 0xBC) { $S.Offset -= 0.25; if ($S.TrackKey) { $SyncPorMusica[$S.TrackKey] = $S.Offset; Save-Sync }; $hud.Toast(((Tr 'sincronia desta música {0:+0.00;-0.00;0} s' 'sync for this song {0:+0.00;-0.00;0} s') -f $S.Offset), 1.2, $false) }
    if (Test-Combo 0xBE) { $S.Offset += 0.25; if ($S.TrackKey) { $SyncPorMusica[$S.TrackKey] = $S.Offset; Save-Sync }; $hud.Toast(((Tr 'sincronia desta música {0:+0.00;-0.00;0} s' 'sync for this song {0:+0.00;-0.00;0} s') -f $S.Offset), 1.2, $false) }
    if (Test-Combo 0x48) {
        $S.Hidden = -not $S.Hidden
        $hud.Toast($(if ($S.Hidden) { Tr 'letra escondida  (Ctrl+Alt+H volta)' 'lyrics hidden  (Ctrl+Alt+H brings them back)' } else { Tr 'letra de volta!' 'lyrics are back!' }), 1.6, $false)
    }
    if (-not $S.Calib -and (Test-Combo 0x4B)) {
        $Ajustes.Karaoke = -not $Ajustes.Karaoke; Save-Ajustes; $PainelUI.Refresh()
        $hud.Toast($(if ($Ajustes.Karaoke) { Tr 'MODO KARAOKÊ  ·  canta junto!' 'KARAOKE MODE  ·  sing along!' } else { Tr 'karaokê desligado' 'karaoke off' }), 1.6, $false)
    }
    if (Test-Combo 0x4D) {
        $i = [array]::IndexOf($ModoNomes, [string]$Ajustes.Modo)
        $Ajustes.Modo = $ModoNomes[($i + 1) % $ModoNomes.Count]; Save-Ajustes; $S.LastId = [int]::MinValue
        $hud.Toast("$(Tr 'POSIÇÃO' 'POSITION'): $(([LB.L]::Modo([string]$Ajustes.Modo)).ToUpper())", 1.6, $false); $PainelUI.Refresh()
    }
    if (Test-Combo 0x56) {
        $i = [array]::IndexOf($VibeNomes, [string]$Ajustes.Vibe)
        $Ajustes.Vibe = $VibeNomes[($i + 1) % $VibeNomes.Count]; Save-Ajustes; Set-VibeForced; $PainelUI.Refresh()
        $hud.Toast("VIBE: $(([LB.L]::Vibe([string]$Ajustes.Vibe)).ToUpper())$(if ($Ajustes.Vibe -eq 'Auto') { Tr '  (escutando a música)' '  (listening to the song)' })", 1.8, $false)
    }
    if (Test-Combo 0x50) { Switch-Painel }
    if (Test-Combo 0x41) { Switch-Painel }
    if (Test-Combo 0x43) {
        $S.Calib = -not $S.Calib; $stage.Calibrating = $S.Calib
        if ($S.Calib) { $hud.Toast((Tr "CALIBRAR ARCO`nI K J L move · U O raio · C salva" "CALIBRATE ARC`nI K J L move · U O radius · C saves"), 4, $false) }
        else { Save-Ajustes; $hud.Toast((Tr 'arco salvo!' 'arc saved!'), 1.4, $false) }
    }
    if ($S.Calib) {
        $step = 0.01
        if (Test-Combo 0x49) { $Ajustes.HeadY = [double]$Ajustes.HeadY - $step }
        if (Test-Combo 0x4B) { $Ajustes.HeadY = [double]$Ajustes.HeadY + $step }
        if (Test-Combo 0x4A) { $Ajustes.HeadX = [double]$Ajustes.HeadX - $step }
        if (Test-Combo 0x4C) { $Ajustes.HeadX = [double]$Ajustes.HeadX + $step }
        if (Test-Combo 0x55) { $Ajustes.Raio = [math]::Max([double]0.06, [double]$Ajustes.Raio - $step) }
        if (Test-Combo 0x4F) { $Ajustes.Raio = [math]::Min([double]0.45, [double]$Ajustes.Raio + $step) }
        Set-StageGeometry
    }
    if (Test-Combo 0x51) { $hud.Toast((Tr 'até a próxima rodada!' 'see you next round!'), 0.6, $false); $win.Close() }
}

# onde a linha aparece: depende da vibe (números em Stage: Arco=0 ... Manchete=9)
function Get-ModeForLine([int]$id, [bool]$chorus, [int]$vibe) {
    $fixed = [array]::IndexOf($ModoNomes, [string]$Ajustes.Modo) - 1
    if ($fixed -ge 0) { return $fixed }
    if ($id -eq -3) { return 0 }                                # título no arco
    if ($id -ge 100000 -or $id -lt 0) { return $S.CurMode }     # instrumental: fica onde está
    # cada vibe tem um "baralho" de jeitos (repetir um número = mais chance), sorteia sem repetir o último
    # 0 Arco 1 Esquerda 2 Direita 3 Baixo 4 Espalhado 5 Onda 6 Escada 7 Pilha 8 Adesivos 9 Manchete
    switch ($vibe) {
        0 { $verso = @(5, 5, 6, 3, 7, 0);             $refrao = @(5, 9, 0);    $min = 2; $max = 4 }  # CALMA: onda, escada, devagar
        1 { $verso = @(5, 6, 7, 8, 1, 2, 0, 3);       $refrao = @(9, 8, 5, 0); $min = 1; $max = 3 }  # DANÇANTE: passeia por tudo
        2 { $verso = @(1, 2, 7, 6, 9, 4);             $refrao = @(4, 9, 8);    $min = 1; $max = 3 }  # PESADA: lados, pilha, manchete
        default { $verso = @(8, 6, 7, 5, 1, 2, 3, 4, 9, 0); $refrao = @(8, 4, 9); $min = 1; $max = 2 }  # AGITADA: troca sempre
    }
    if ($chorus) {
        # o refrão inteiro fica no mesmo jeito (e troca na próxima vez que o refrão voltar)
        if (-not $S.WasChorus) { $S.ChorusMode = Get-Sorteio $refrao $S.CurMode; $S.WasChorus = $true }
        return $S.ChorusMode
    }
    if ($S.WasChorus -or $S.ModeLeft -le 0) {
        $S.VerseMode = Get-Sorteio $verso $S.CurMode
        $S.ModeLeft = $Rand.Next($min, $max + 1)
        $S.WasChorus = $false
    }
    $S.ModeLeft--
    return $S.VerseMode
}

function Get-Sorteio($baralho, [int]$evitar) {
    $ok = @($baralho | Where-Object { $_ -ne $evitar })
    if ($ok.Count -eq 0) { $ok = @($baralho) }
    return [int]$ok[$Rand.Next($ok.Count)]
}

$timer = New-Object System.Windows.Threading.DispatcherTimer
$timer.Interval = [TimeSpan]::FromMilliseconds(33)
$timer.add_Tick({
    try {
        $now = [DateTime]::UtcNow
        $dt  = [math]::Min([double]0.5, ($now - $S.LastFrame).TotalSeconds); $S.LastFrame = $now
        $t   = $ov.Now
        if ($SairApos -gt 0 -and $t -gt $SairApos) { $win.Close(); return }

        Invoke-Hotkeys $t
        if (-not $Demo) { Update-Bridge $now $t }
        if (-not $S.DoJogo) { $S.Bebedeira = [math]::Max([double]0, $S.Bebedeira - $Config.SoberPorMinuto / 60 * $dt) }

        # ----- música -----
        if ($Demo) {
            $S.LocalPos = $t % 40
            # o demo mostra uma vibe por volta (ou a vibe fixa escolhida)
            $audio.SynthVibe = if ($audio.Forced -ge 0) { $audio.Forced } else { [int][math]::Floor($t / 40) % 4 }
        }
        else {
            if (($now - $S.LastPoll).TotalSeconds -ge 0.7) { $S.LastPoll = $now; Update-Media }
            if ($S.Playing) { $S.LocalPos += $dt * $S.Vel }
            Receive-Lyrics
            Receive-Cover
        }

        # ----- pedidos de fora (F8 no jogo / Painel.cmd) -----
        if (($now - $S.LastCmd).TotalSeconds -ge 0.25) {
            $S.LastCmd = $now
            if (Test-Path $ArquivoCmd) {
                $cmd = ''
                try { $cmd = ([IO.File]::ReadAllText($ArquivoCmd)).Trim(); Remove-Item $ArquivoCmd -Force } catch {}
                if ($cmd -eq 'painel') { Switch-Painel }
                elseif ($cmd -eq 'apagao') { Start-Apagao }
                elseif ($cmd -eq 'resumo') { Write-Log 'jogo pediu o resumo (botão Sair)'; Show-Resumo }
            }
        }

        # ----- fecha junto com o jogo -----
        if ($ComJogo -and ($now - $S.LastGameCheck).TotalSeconds -ge 1) {
            $S.LastGameCheck = $now
            if (Get-Process -Name $Config.ProcessoJogo -ErrorAction SilentlyContinue) { $S.GameMissing = 0 }
            elseif (++$S.GameMissing -ge 2) { Write-Log 'Jogo fechado; encerrando overlay.'; $win.Close(); return }
        }
        if (($now - $S.LastTop).TotalSeconds -ge 5) {
            $S.LastTop = $now; $win.Topmost = $false; $win.Topmost = $true
            if ($PainelUI.IsOpen) { $PainelUI.Win.Topmost = $false; $PainelUI.Win.Topmost = $true }   # painel fica por cima da letra
        }

        # ----- linha atual -----
        # "letra lerda": bêbada, a letra atrasa um pouquinho de propósito. Agora é opcional (vinha ligado e parecia bug)
        $lag = if ($Ajustes.LetraLerda) { [math]::Min([double]0.5, [math]::Max([double]0, $S.EffD - 0.65) * 1.5) } else { 0.0 }
        $lp  = $S.LocalPos + $S.Offset - $lag
        $idx = -1; $line = $null; $nextLine = $null
        if ($S.Lyrics) {
            for ($i = 0; $i -lt $S.Lyrics.Count; $i++) { if ($S.Lyrics[$i].T -le $lp) { $idx = $i } else { break } }
            if ($idx -ge 0) { $line = $S.Lyrics[$idx] }
            if ($idx + 1 -lt $S.Lyrics.Count) { $nextLine = $S.Lyrics[$idx + 1] }
        }

        $target = $S.Bebedeira
        if ($line -and $line.Refrao) { $target *= 0.35 }           # momento de lucidez no refrão
        $S.EffD += ($target - $S.EffD) * [math]::Min([double]1, $dt * 2.5)

        # ----- apagão aleatório no nível PUKEY -----
        # NextApagao = segundos de nível PUKEY que faltam pro próximo apagão. Só desconta enquanto ela está
        # acima de 80%, e não zera quando a bebedeira cai um pouco (antes zerava e o apagão nunca chegava).
        if ($S.NextApagao -le 0) { $S.NextApagao = 5 + $Rand.NextDouble() * 7 }
        if ($Ajustes.Apagao -and $S.Bebedeira -ge 0.8 -and -not $S.Hidden) {
            $S.NextApagao -= $dt
            if ($S.NextApagao -le 0) { Start-Apagao; $S.NextApagao = 20 + $Rand.NextDouble() * 25 }
        }
        if ($S.VoltaToast -gt 0 -and $t -ge $S.VoltaToast) {
            $S.VoltaToast = -1
            $hud.Toast($(if ([LB.L]::En) { @('... where was I?', '... what song is this?', '... I lost the plot', '... I blacked out, huh?') } else { @('... onde eu tava?', '... que música é essa?', '... perdi o fio da meada', '... apaguei, né?') })[$Rand.Next(4)], 1.6, $false)
        }
        $d  = $S.EffD
        $dq = [math]::Round($d * 20) / 20

        $id = -1; $text = ''; $chorus = $false; $tStart = -1000.0; $tDur = 1.0
        if ($S.Lyrics -and $S.Lyrics.Count -gt 0) {
            if ($idx -lt 0) {
                if ($lp -gt 0.3 -and $S.Track) { $id = -3; $text = "♪ $($S.Track.Title) ♪" }
            } else {
                $est = 0.6 + $line.Text.Length * 0.07
                $longe = ($lp - $line.T) -gt ($est + 4)
                if ($longe -and -not $nextLine) { $id = -1 }
                elseif ($longe -and ($nextLine.T - $lp) -gt 1.5) { $id = 100000 + $idx; $text = '♪ ♫ ♪' }
                elseif (-not $line.Text) { $id = $idx; $text = '♪ ♫ ♪' }
                else {
                    $id = $idx; $text = $line.Text; $chorus = [bool]$line.Refrao
                    $tStart = $line.T
                    $gap = if ($nextLine) { $nextLine.T - $line.T } else { $est }
                    $tDur = [math]::Max([double]0.3, [math]::Min($gap, $est))
                }
            }
        }

        $vibe = $ov.Vibe
        if ($vibe -ne $S.LastVibe) {
            if ($S.LastVibe -ge 0) { $hud.Toast("vibe: $($ov.VibeName)", 1.6, $false) }
            $S.LastVibe = $vibe; $S.ModeLeft = 0; $S.LastId = [int]::MinValue
        }
        if ($id -ne $S.LastId) { $S.LastId = $id; $S.CurMode = Get-ModeForLine $id $chorus $vibe }
        $epoch = if ($dq -ge 0.6) { [int][math]::Floor($t / (2.2 - 1.6 * $dq)) } else { 0 }
        $shown = if ($id -ge 0 -and $id -lt 100000) { [LB.Drunk]::Scramble($text, $dq, $id * 7919 + $epoch) } else { $text }
        $sig = "$id|$($S.CurMode)|$vibe|$shown"
        if ($sig -ne $S.LastSig) {
            $S.LastSig = $sig
            $stage.SetLine($id, $shown, $S.CurMode, $S.TrackSeed * 131 + $id * 31, $chorus, $dq, $t, $vibe)
        }
        $ov.SetTiming($tStart, $tDur, $lp, $S.Playing)

        # ----- karaokê: linha atual (pinta no tempo dela), a próxima e a anterior -----
        $karaOn = [bool]$Ajustes.Karaoke
        $ov.Kara.On = $karaOn -and -not $S.Hidden
        $stage.Visible = -not $S.Hidden -and -not $karaOn
        if ($karaOn) {
            $kPrev = ''; $kCur = ''; $kNext = ''; $kS = 0.0; $kE = 1.0; $kN = -1.0
            if ($S.Lyrics -and $S.Lyrics.Count -gt 0) {
                if ($idx -ge 0 -and $line.Text) {
                    $kS = [double]$line.T
                    $gap = if ($nextLine) { $nextLine.T - $line.T } else { 4.0 }
                    # quanto tempo a linha leva pra ser cantada: pelo tamanho do texto, sem passar do começo da próxima
                    $dur = [math]::Min($gap * 0.92, [math]::Max([double]1.2, 0.6 + $line.Text.Length * 0.11))
                    $kE = $kS + [math]::Max([double]0.5, $dur)
                    $kCur = [string]$line.Text
                    if ($lp -gt $kE + 1.2) { $kCur = '' }      # já foi cantada: sobe e deixa a contagem pra próxima
                }
                for ($j = $idx; $j -ge 0; $j--) { if ($S.Lyrics[$j].Text -and ($j -lt $idx -or -not $kCur)) { $kPrev = [string]$S.Lyrics[$j].Text; break } }
                $j = $idx + 1
                while ($j -lt $S.Lyrics.Count -and -not $S.Lyrics[$j].Text) { $j++ }
                if ($j -lt $S.Lyrics.Count) { $kNext = [string]$S.Lyrics[$j].Text; $kN = [double]$S.Lyrics[$j].T }
            }
            $ksig = "$kPrev|$kCur|$kNext|$kS"
            if ($ksig -ne $S.KaraSig) { $S.KaraSig = $ksig; $ov.Kara.Set($kPrev, $kCur, $kNext, $kS, $kE, $kN) }
        }
        $ov.Drunk = $d

        $prev = if ($nextLine -and $nextLine.Text -and $id -ge 0 -and $id -lt 100000) { [LB.Drunk]::Scramble($nextLine.Text, $dq * 0.8, $idx * 31 + 1) } else { '' }
        if ($prev -ne $S.LastPreview) { $S.LastPreview = $prev; $stage.SetPreview($prev) }

        # ----- selo -----
        $pct = [int][math]::Round($S.Bebedeira * 100)
        $l1 = if ($Demo) { "$(Tr 'demonstração' 'demo') · $(Get-NivelNome $S.Bebedeira) $pct%" }
              elseif ($S.DoJogo) { "$(Tr 'jogo conectado' 'game connected') · $(Get-NivelNome $S.Bebedeira) $pct%" }
              else { "$(Tr 'jogo não detectado' 'game not detected') · manual $pct%" }
        $l2 = if ($S.Track) { "♪ $($S.Track.Title) — $($S.Track.Artist)" } else { Tr 'nenhuma música tocando' 'no song playing' }
        if ($S.Status) { $l2 += "  ($($S.Status))" }
        if ($l2.Length -gt 62) { $l2 = $l2.Substring(0, 60) + '…' }
        $ouvindo = $audio.Active($t)
        $bpm = if ($ouvindo -and $audio.Bpm -gt 0) { " $([int]$audio.Bpm) bpm" } else { '' }
        $fonte = if ($Ajustes.Vibe -ne 'Auto') { Tr 'fixa' 'fixed' } elseif ($ouvindo) { Tr 'ouvindo' 'listening' } elseif ($audio.LyricRate -gt 0) { Tr 'pela letra' 'from lyrics' } else { Tr 'sem som' 'no sound' }
        $l3 = "vibe $($ov.VibeName)$bpm ($fonte) · $(Tr 'posição' 'position') $([LB.L]::Modo([string]$Ajustes.Modo))$(if ($stage.WorldLive($t)) { ' 3D' }) · F8 $(Tr 'painel' 'panel')"
        $state = if ($S.DoJogo -or $Demo) { 2 } elseif ($S.Track) { 1 } else { 0 }
        $hud.SetStatus("$l1`n$l2`n$l3", $state, $S.Bebedeira, $S.Hidden)
    }
    catch {
        $msg = $_.Exception.Message
        if ($msg -ne $S.LastError) { $S.LastError = $msg; Write-Log "erro: $msg" }
    }
})

$win.add_Closed({
    $timer.Stop(); try { $PainelUI.Win.Hide() } catch {}
    # resumo da noitada: cartão salvo em Imagens\Lyric Shot e aberto na tela
    Show-Resumo

    try { $Pool.Close() } catch {}; try { $Mutex.ReleaseMutex() } catch {}
    $win.Dispatcher.InvokeShutdown()
})

Write-Log "LYRIC SHOT 1.3 iniciado (idioma $(if ([LB.L]::En) { 'en' } else { 'pt' }), posição $($Ajustes.Modo), vibe $($Ajustes.Vibe)$(if ($ComJogo) { ', aberto pelo jogo' })$(if ($Demo) { ', demo' }))"
Write-Host '  Ctrl+Alt+A (ou F8 no jogo) abre o painel.  Ctrl+Alt+Q sai.'
$hud.Toast((Tr 'MOD LYRIC SHOT ATIVADO' 'LYRIC SHOT MOD ON'), 3.2, $true)
$hud.Toast((Tr 'F8  ou  Ctrl+Alt+A  =  painel do Lyric Shot' 'F8  or  Ctrl+Alt+A  =  Lyric Shot panel'), 2.4, $false)
if ($Ajuda) { $hud.ToggleHelp(0, [LB.L]::Modo([string]$Ajustes.Modo), [LB.L]::Vibe([string]$Ajustes.Vibe), $false) }
$timer.Start()
$win.Show()
if ($Painel) { $PainelUI.Show(); if ($Aba) { $PainelUI.Select($Aba) } }
[System.Windows.Threading.Dispatcher]::Run()     # (Show + Run em vez de ShowDialog: o painel precisa ficar clicável)
