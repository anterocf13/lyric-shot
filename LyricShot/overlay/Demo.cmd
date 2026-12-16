@echo off
powershell -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0LyricShot.ps1" -Demo %*
