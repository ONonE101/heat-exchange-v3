@echo off
cd /d "%~dp0App"
HeatExchange.Web.exe
if errorlevel 1 pause
