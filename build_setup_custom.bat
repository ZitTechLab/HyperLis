@echo off
setlocal enabledelayedexpansion

echo =======================================================
echo     HyperLis Custom Installer Build Launcher
echo =======================================================

pushd "%~dp0HyperLis-Installer"
call build-installer.bat
popd

