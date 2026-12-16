@echo off
rem Abre o painel do Lyric Shot (fontes, vibe, volume do jogo x sua musica).
rem Se o mod ja estiver aberto com o jogo, so pede pra ele mostrar o painel.
start "" powershell -NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File "%~dp0LyricShot.ps1" -Painel
