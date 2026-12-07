@echo off
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /nologo /O2 "E:\github\melvor2mods\queue-plugin\build\alias_test.c" /Fe:"E:\github\melvor2mods\queue-plugin\build\alias_test.exe" /Fo:"E:\github\melvor2mods\queue-plugin\build\alias_test.obj"
if errorlevel 1 exit /b 1
"E:\github\melvor2mods\queue-plugin\build\alias_test.exe"
exit /b %errorlevel%
