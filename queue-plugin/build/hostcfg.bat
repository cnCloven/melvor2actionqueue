@echo off
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /nologo /O2 "E:\github\melvor2mods\queue-plugin\build\hostcfg.c" /Fe:"E:\github\melvor2mods\queue-plugin\build\hostcfg.exe" /Fo:"E:\github\melvor2mods\queue-plugin\build\hostcfg.obj"
if errorlevel 1 exit /b 1
"E:\github\melvor2mods\queue-plugin\build\hostcfg.exe"
exit /b %errorlevel%
