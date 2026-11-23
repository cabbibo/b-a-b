@echo off
REM Uploads Builds\SteamDemo to Steam. Needs steamcmd.exe from the Steamworks SDK
REM (sdk\tools\ContentBuilder\builder) on PATH, and APP_ID_HERE / DEPOT_ID_HERE
REM filled in app_build.vdf and depot_build.vdf.
REM steamcmd asks for your password and Steam Guard code itself.
set /p STEAMUSER=Steamworks login: 
cd /d "%~dp0"
steamcmd +login %STEAMUSER% +run_app_build "%~dp0app_build.vdf" +quit
pause
