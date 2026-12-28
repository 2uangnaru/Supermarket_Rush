@echo off
title Supermarket Rush - Endless Rush Prototype
echo Starting Endless Rush local server on http://localhost:8765 ...
start "" "http://localhost:8765/prototype/endless-rush/index.html"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0serve.ps1" -Port 8765
