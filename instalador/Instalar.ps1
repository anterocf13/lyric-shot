# Instalador do Lyric Shot para PUKEY GODDESS SHOT TRICK.
# Rode pelo Instalar.bat (dois cliques). O que ele faz:
#   1. acha o jogo na Steam (ou pede a pasta);
#   2. instala o UE4SS v4.0.0 oficial (baixado do GitHub do projeto, conferido pela impressão digital SHA-256),
#      só se o jogo ainda não tiver o UE4SS;
#   3. copia o mod LyricShot para ue4ss\Mods e liga ele.
# Nenhum arquivo do jogo é alterado: o UE4SS e o mod ficam em pastas próprias dentro de Binaries\Win64.
param(
    [string]$PastaJogo = '',     # opcional: pasta do jogo (qualquer nível: raiz, Binaries ou Win64)
    [string]$ZipUE4SS  = '',     # opcional: usar um zip do UE4SS já baixado em vez de baixar
    [switch]$IgnorarJogoAberto,   # só para testes
    [switch]$SemPausa            # não espera o Enter no fim (para testes)
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
try { $Host.UI.RawUI.WindowTitle = 'Lyric Shot · instalador' } catch {}

$Raiz      = Split-Path $PSScriptRoot -Parent
$ModOrigem = Join-Path $Raiz 'LyricShot'
$ModNome   = 'LyricShot'
$Exe       = 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe'
$Proc      = 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping'
$UE4SS_URL = 'https://github.com/UE4SS-RE/RE-UE4SS/releases/download/v4.0.0/UE4SS_v4.0.0.zip'
$UE4SS_SHA = '251ad0d1381a241750e036f5918cbf2b5d7ec58ebc608cb2dd09d459d0c81e45'

function Passo($t) { Write-Host ''; Write-Host "> $t" -ForegroundColor Magenta }
function Ok($t)    { Write-Host "  [ok] $t" -ForegroundColor Green }
function Info($t)  { Write-Host "  $t" -ForegroundColor Gray }
function Fim([int]$codigo) {
    if (-not $SemPausa) { Write-Host ''; [void](Read-Host 'Aperte Enter para fechar') }
    exit $codigo
}
function Falha($t) { Write-Host ''; Write-Host "  [erro] $t" -ForegroundColor Red; Fim 1 }

# ---------------------------------------------------------------- achar o jogo
function Find-Win64([string]$pasta) {
    if (-not $pasta -or -not (Test-Path -LiteralPath $pasta)) { return $null }
    if (Test-Path -LiteralPath (Join-Path $pasta $Exe)) { return (Resolve-Path -LiteralPath $pasta).Path }
    $hit = Get-ChildItem -LiteralPath $pasta -Recurse -Depth 6 -Filter $Exe -File -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($hit) { return $hit.DirectoryName }
    return $null
}

function Find-Jogo {
    $libs = New-Object System.Collections.Generic.List[string]
    foreach ($k in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
        try {
            $v = Get-ItemProperty -Path $k -ErrorAction Stop
            foreach ($campo in 'SteamPath', 'InstallPath') { if ($v.$campo) { $libs.Add(($v.$campo -replace '/', '\')) } }
        } catch {}
    }
    foreach ($s in @($libs)) {
        $vdf = Join-Path $s 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) { $libs.Add(($m.Groups[1].Value -replace '\\\\', '\')) }
        }
    }
    foreach ($d in [IO.DriveInfo]::GetDrives()) {
        if ($d.DriveType -eq 'Fixed' -and $d.IsReady) {
            $libs.Add((Join-Path $d.Name 'SteamLibrary')); $libs.Add((Join-Path $d.Name 'Steam'))
            $libs.Add((Join-Path $d.Name 'Program Files (x86)\Steam')); $libs.Add((Join-Path $d.Name 'Program Files\Steam'))
        }
    }
    foreach ($l in ($libs | Select-Object -Unique)) {
        $p = Join-Path $l 'steamapps\common\PUKEY_GODDESS_SHOT_TRICK\PUKEY_GODDESS_SHOT_TRICK\Binaries\Win64'
        if (Test-Path -LiteralPath (Join-Path $p $Exe)) { return $p }
    }
    return $null
}

function Ask-Pasta {
    Add-Type -AssemblyName System.Windows.Forms
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = 'Não achei o PUKEY GODDESS SHOT TRICK. Escolha a pasta do jogo (na Steam: botão direito no jogo > Gerenciar > Ver arquivos locais).'
    $dlg.ShowNewFolderButton = $false
    if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { return $dlg.SelectedPath }
    return $null
}

# ---------------------------------------------------------------- cópia que junta pastas (mantém as letras .lrc que você já colocou)
function Copy-Pasta([string]$de, [string]$para) {
    $n = 0
    foreach ($f in Get-ChildItem -LiteralPath $de -Recurse -File) {
        $rel = $f.FullName.Substring($de.Length).TrimStart('\')
        $alvo = Join-Path $para $rel
        $dir = Split-Path $alvo -Parent
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        Copy-Item -LiteralPath $f.FullName -Destination $alvo -Force
        try { Unblock-File -LiteralPath $alvo } catch {}
        $n++
    }
    return $n
}

function Set-Ini([string]$arq, [hashtable]$valores) {
    $txt = [IO.File]::ReadAllText($arq)
    foreach ($k in $valores.Keys) {
        $re = "(?m)^(\s*$([regex]::Escape($k))\s*=)[^\r\n]*"
        if ([regex]::IsMatch($txt, $re)) { $txt = [regex]::Replace($txt, $re, "`${1} $($valores[$k])") }
    }
    [IO.File]::WriteAllText($arq, $txt)
}

# ================================================================= começo
Write-Host ''
Write-Host '  LYRIC SHOT  ·  instalador' -ForegroundColor Magenta
Write-Host '  letra das suas músicas dançando dentro do PUKEY GODDESS SHOT TRICK' -ForegroundColor Gray

if (-not (Test-Path -LiteralPath (Join-Path $ModOrigem 'Scripts\main.lua'))) {
    Falha "Não achei a pasta '$ModNome' ao lado do instalador. Extraia o zip inteiro antes de rodar o Instalar.bat."
}

Passo 'Procurando o jogo'
$Win64 = if ($PastaJogo) { Find-Win64 $PastaJogo } else { Find-Jogo }
if (-not $Win64) {
    Info 'Não achei sozinho. Escolha a pasta do jogo na janela que abriu.'
    $Win64 = Find-Win64 (Ask-Pasta)
}
if (-not $Win64) { Falha "Não achei o $Exe nessa pasta. Confira se o jogo está instalado." }
Ok $Win64

while (-not $IgnorarJogoAberto -and (Get-Process -Name $Proc -ErrorAction SilentlyContinue)) {
    Write-Host '  O jogo está aberto. Feche o jogo e aperte Enter para continuar.' -ForegroundColor Yellow
    if ($SemPausa) { Falha 'o jogo está aberto' }
    [void](Read-Host)
}

# ---------------------------------------------------------------- UE4SS
Passo 'UE4SS (o carregador de mods)'
$dllNova   = Join-Path $Win64 'ue4ss\UE4SS.dll'
$dllAntiga = Join-Path $Win64 'UE4SS.dll'
$instalouAgora = $false
if ((Test-Path -LiteralPath $dllNova) -or (Test-Path -LiteralPath $dllAntiga)) {
    Ok 'já estava instalado, mantive o seu'
} else {
    $zip = $ZipUE4SS
    if (-not $zip) {
        $zip = Join-Path $env:TEMP 'LyricShot_UE4SS_v4.0.0.zip'
        Info 'baixando o UE4SS v4.0.0 do GitHub oficial (github.com/UE4SS-RE/RE-UE4SS)...'
        try {
            [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -Uri $UE4SS_URL -OutFile $zip -UseBasicParsing
        } catch { Falha "Não consegui baixar o UE4SS ($($_.Exception.Message)). Confira a internet e tente de novo." }
        $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($hash -ne $UE4SS_SHA) { Remove-Item -LiteralPath $zip -Force; Falha 'O arquivo baixado não bate com a impressão digital oficial do UE4SS v4.0.0. Nada foi instalado.' }
        Ok 'baixado e conferido (SHA-256 confere com o oficial)'
    }
    $tmp = Join-Path $env:TEMP ('LyricShot_UE4SS_' + [guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $zip -DestinationPath $tmp -Force
    # o zip pode vir com uma pasta por fora: usa a pasta onde está o proxy (dwmapi.dll)
    $proxy = Get-ChildItem -LiteralPath $tmp -Recurse -File | Where-Object { $_.Name -in 'dwmapi.dll', 'xinput1_3.dll' } | Select-Object -First 1
    if (-not $proxy) { Falha 'O zip do UE4SS não tem o arquivo dwmapi.dll. Nada foi instalado.' }
    [void](Copy-Pasta $proxy.DirectoryName $Win64)
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
    if (-not ((Test-Path -LiteralPath $dllNova) -or (Test-Path -LiteralPath $dllAntiga))) { Falha 'O UE4SS não ficou no lugar certo depois de extrair.' }
    $instalouAgora = $true
    Ok 'instalado'
}
$Ue4ssDir = if (Test-Path -LiteralPath $dllNova) { Join-Path $Win64 'ue4ss' } else { $Win64 }
$ini = Join-Path $Ue4ssDir 'UE4SS-settings.ini'
if ($instalouAgora -and (Test-Path -LiteralPath $ini)) {
    # sem as janelas de console de desenvolvedor; Ctrl+R recarrega os mods (reabre a letra)
    Set-Ini $ini @{ ConsoleEnabled = 0; GuiConsoleEnabled = 0; GuiConsoleVisible = 0; EnableHotReloadSystem = 1 }
    Ok 'ajustes do UE4SS: sem janelas de console'
}

# ---------------------------------------------------------------- o mod
Passo 'Lyric Shot'
$ModsDir = Join-Path $Ue4ssDir 'Mods'
if (-not (Test-Path -LiteralPath $ModsDir)) { New-Item -ItemType Directory -Force -Path $ModsDir | Out-Null }
$destino = Join-Path $ModsDir $ModNome
# versão antiga, de quando o mod se chamava "Letra Bêbada": sai, mas as letras .lrc vêm junto
$velho = Join-Path $ModsDir 'LetraBebadaBridge'
if (Test-Path -LiteralPath $velho) {
    $lrcVelhas = @(Get-ChildItem -LiteralPath (Join-Path $velho 'overlay\letras') -Filter *.lrc -File -ErrorAction SilentlyContinue)
    if ($lrcVelhas.Count -gt 0) {
        $dirLetras = Join-Path $destino 'overlay\letras'
        New-Item -ItemType Directory -Force -Path $dirLetras | Out-Null
        $lrcVelhas | Copy-Item -Destination $dirLetras -Force
    }
    try { Remove-Item -LiteralPath $velho -Recurse -Force }
    catch { Falha "Não consegui apagar a versão antiga em $velho. Feche a letra (Ctrl+Alt+Q) e o jogo, e rode o instalador de novo." }
    Ok ("versão antiga (Letra Bêbada) trocada pela nova{0}" -f $(if ($lrcVelhas.Count) { ", com suas $($lrcVelhas.Count) letras .lrc" } else { '' }))
}
$jaTinha = Test-Path -LiteralPath $destino
$n = Copy-Pasta $ModOrigem $destino
Ok ("{0} arquivos copiados{1}" -f $n, $(if ($jaTinha) { ' (atualizado; suas letras .lrc foram mantidas)' } else { '' }))

$modsTxt = Join-Path $ModsDir 'mods.txt'
if (Test-Path -LiteralPath $modsTxt) {
    $linhas = @(Get-Content -LiteralPath $modsTxt | Where-Object { $_ -notmatch "^\s*($ModNome|LetraBebadaBridge)\s*:" })
    $i = -1
    for ($k = 0; $k -lt $linhas.Count; $k++) { if ($linhas[$k] -match '^\s*;\s*Built-in keybinds' -or $linhas[$k] -match '^\s*Keybinds\s*:') { $i = $k; break } }
    $nova = "$ModNome : 1"
    # entra antes dos atalhos embutidos do UE4SS (que precisam ficar por último)
    # (Select-Object em vez de "if" que devolve lista: com 1 linha só, o PowerShell virava texto e grudava as linhas)
    if ($i -ge 0) { $linhas = @($linhas | Select-Object -First $i) + @($nova) + @($linhas | Select-Object -Skip $i) }
    else { $linhas = @($linhas) + @($nova) }
    Set-Content -LiteralPath $modsTxt -Value $linhas -Encoding Ascii
}
Ok 'mod ligado'

Write-Host ''
Write-Host '  Pronto! Abra o jogo pela Steam: a letra aparece sozinha quando uma música tocar' -ForegroundColor Green
Write-Host '  no Spotify, YouTube, YouTube Music ou outro player do Windows.' -ForegroundColor Green
Write-Host ''
Info 'Ctrl+Alt+A (ou F8 no jogo) abre o painel  ·  Ctrl+Alt+K karaokê  ·  Ctrl+Alt+H esconde a letra'
Info 'Para tirar o mod: Desinstalar.bat'
Fim 0
