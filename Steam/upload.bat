@echo off
REM Uploads a build to Steam : upload.bat [debug|demo|release] [steam login]
REM   demo    - Builds\SteamDemo,    lands unset : set it live on the default branch in Steamworks
REM   debug   - Builds\SteamDebug,   set live on the "debug" branch
REM   release - Builds\SteamRelease, set live on the "release" branch
REM Needs steamcmd.exe from the Steamworks SDK (sdk\tools\ContentBuilder\builder) on PATH.
REM steamcmd asks for your password and Steam Guard code itself.
set TYPE=%1
if "%TYPE%"=="" set TYPE=demo
set STEAMUSER=%2
if "%STEAMUSER%"=="" set /p STEAMUSER=Steamworks login: 
cd /d "%~dp0"
echo Uploading %TYPE% build...
steamcmd +login %STEAMUSER% +run_app_build "%~dp0app_build_%TYPE%.vdf" +quit
pause
