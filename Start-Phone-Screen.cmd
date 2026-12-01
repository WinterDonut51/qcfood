@echo off
setlocal
title QCFood Phone Screen

rem Double-click this file in WINDOWS EXPLORER to mirror the phone.
rem Double-clicking inside VS Code only opens it in the editor - VS Code
rem never runs files. Use the Run button there, or Explorer here.
rem %~dp0 is this file's own folder, so it works from anywhere.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\screen.ps1" -MaxSize 1200

if errorlevel 1 (
    echo.
    echo scrcpy exited with an error. Read the message above.
    pause
)