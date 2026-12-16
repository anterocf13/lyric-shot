# Desinstalador do Lyric Shot. Rode pelo Desinstalar.bat.
# Tira o mod LyricShot do jogo. O UE4SS só sai se você pedir (outros mods podem usar ele).
param(
    [string]$PastaJogo = '',
    [switch]$IgnorarJogoAberto,   # só para testes
    [switch]$SemPausa,
    [switch]$TirarUE4SS,     # para testes: responde "sim" sem perguntar
    [switch]$ApagarAjustes   # para testes: responde "sim" sem perguntar
)
$ErrorActionPreference = 'Stop'
try { $Host.UI.RawUI.WindowTitle = 'Lyric Shot · desinstalador' } catch {}

# usa as mesmas funções de achar o jogo do instalador
$Exe  = 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe'
$Proc = 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping'
$ModNome = 'LyricShot'
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Instalar.ps1'))
foreach ($fn in 'Find-Win64', 'Find-Jogo', 'Ask-Pasta') {
    $m = [regex]::Match($src, "(?ms)^function $fn\b.*?^\}")
    if ($m.Success) { . ([scriptblock]::Create($m.Value)) }
}

function Passo($t) { Write-Host ''; Write-Host "> $t" -ForegroundColor Magenta }
function Ok($t)    { Write-Host "  [ok] $t" -ForegroundColor Green }
function Info($t)  { Write-Host "  $t" -ForegroundColor Gray }
function Fim([int]$codigo) { if (-not $SemPausa) { Write-Host ''; [void](Read-Host 'Aperte Enter para fechar') }; exit $codigo }
function Falha($t) { Write-Host ''; Write-Host "  [erro] $t" -ForegroundColor Red; Fim 1 }
function Pergunta($t, [switch]$Sim) { if ($SemPausa) { return [bool]$Sim }; $r = Read-Host "  $t (s/N)"; return $r -match '^\s*s' }

Write-Host ''
Write-Host '  LYRIC SHOT  ·  desinstalador' -ForegroundColor Magenta

Passo 'Procurando o jogo'
$Win64 = if ($PastaJogo) { Find-Win64 $PastaJogo } else { Find-Jogo }
if (-not $Win64) { $Win64 = Find-Win64 (Ask-Pasta) }
if (-not $Win64) { Falha 'Não achei o jogo.' }
Ok $Win64
while (-not $IgnorarJogoAberto -and (Get-Process -Name $Proc -ErrorAction SilentlyContinue)) {
    Write-Host '  O jogo está aberto. Feche o jogo e aperte Enter para continuar.' -ForegroundColor Yellow
    if ($SemPausa) { Falha 'o jogo está aberto' }
    [void](Read-Host)
}

$Ue4ssDir = if (Test-Path -LiteralPath (Join-Path $Win64 'ue4ss\UE4SS.dll')) { Join-Path $Win64 'ue4ss' } else { $Win64 }
$ModsDir = Join-Path $Ue4ssDir 'Mods'
$mod = Join-Path $ModsDir $ModNome

Passo 'Tirando o mod'
$velho = Join-Path $ModsDir 'LetraBebadaBridge'   # versão antiga (Letra Bêbada)
if (Test-Path -LiteralPath $velho) { try { Remove-Item -LiteralPath $velho -Recurse -Force } catch { Falha "Não consegui apagar $velho. Feche a letra (Ctrl+Alt+Q) e o jogo, e rode de novo." }; Ok 'versão antiga (Letra Bêbada) removida' }
if (Test-Path -LiteralPath $mod) {
    # letras .lrc que você colocou: guarda em Documentos antes de apagar
    $lrc = @(Get-ChildItem -LiteralPath (Join-Path $mod 'overlay\letras') -Filter *.lrc -File -ErrorAction SilentlyContinue)
    if ($lrc.Count -gt 0) {
        $guarda = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Lyric Shot - letras'
        New-Item -ItemType Directory -Force -Path $guarda | Out-Null
        $lrc | Copy-Item -Destination $guarda -Force
        Ok "suas $($lrc.Count) letras .lrc foram guardadas em $guarda"
    }
    try { Remove-Item -LiteralPath $mod -Recurse -Force }
    catch { Falha "Não consegui apagar $mod. Feche a letra (Ctrl+Alt+Q) e o jogo, e rode de novo." }
    Ok 'pasta do mod removida'
} else { Info 'o mod não estava instalado' }
$modsTxt = Join-Path $ModsDir 'mods.txt'
if (Test-Path -LiteralPath $modsTxt) {
    $linhas = @(Get-Content -LiteralPath $modsTxt | Where-Object { $_ -notmatch "^\s*($ModNome|LetraBebadaBridge)\s*:" })
    Set-Content -LiteralPath $modsTxt -Value $linhas -Encoding Ascii
}

$outros = @(Get-ChildItem -LiteralPath $ModsDir -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -notin 'shared', 'Keybinds', 'BPModLoaderMod', 'BPML_GenericFunctions', 'CheatManagerEnablerMod', 'ConsoleCommandsMod', 'ConsoleEnablerMod', 'SplitScreenMod', 'LineTraceMod', 'jsbLuaProfilerMod' })
if ($outros.Count -gt 0) { Info ("outros mods usam o UE4SS: " + (($outros | ForEach-Object Name) -join ', ')) }
if (Pergunta 'Tirar também o UE4SS (o carregador de mods)?' -Sim:$TirarUE4SS) {
    foreach ($p in 'ue4ss', 'dwmapi.dll', 'UE4SS.dll', 'UE4SS-settings.ini', 'Mods') {
        $alvo = Join-Path $Win64 $p
        if ($p -eq 'Mods' -and $Ue4ssDir -ne $Win64) { continue }
        if (Test-Path -LiteralPath $alvo) { Remove-Item -LiteralPath $alvo -Recurse -Force }
    }
    Ok 'UE4SS removido: o jogo volta a ser exatamente o original'
}

$dados = Join-Path $env:LOCALAPPDATA 'LyricShot'
if (Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'LetraBebada')) { $dados = @($dados, (Join-Path $env:LOCALAPPDATA 'LetraBebada')) | Where-Object { Test-Path -LiteralPath $_ } }
if ((Test-Path -LiteralPath $dados) -and (Pergunta 'Apagar também seus ajustes (fonte, volume, sincronia das músicas)?' -Sim:$ApagarAjustes)) {
    Remove-Item -LiteralPath $dados -Recurse -Force
    Ok 'ajustes apagados'
}
Info 'As imagens de resumo que já foram salvas continuam em Imagens\Lyric Shot.'

Write-Host ''
Write-Host '  Pronto, o Lyric Shot saiu do jogo.' -ForegroundColor Green
Fim 0
