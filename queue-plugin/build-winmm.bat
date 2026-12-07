@echo off
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
if not exist "E:\github\melvor2mods\queue-plugin\build" mkdir "E:\github\melvor2mods\queue-plugin\build"
ml64 /nologo /c /Fo "E:\github\melvor2mods\queue-plugin\build\stubs.obj" "E:\github\melvor2mods\queue-plugin\src\winmm-proxy\stubs.asm"
if errorlevel 1 exit /b 1
cl /nologo /O2 /LD /W3 "E:\github\melvor2mods\queue-plugin\src\winmm-proxy\proxy.c" "E:\github\melvor2mods\queue-plugin\build\stubs.obj" /Fe:"E:\github\melvor2mods\queue-plugin\build\winmm.dll" /Fo:"E:\github\melvor2mods\queue-plugin\build\proxy.obj" /link /NOIMPLIB
if errorlevel 1 exit /b 1
cl /nologo /O2 "E:\github\melvor2mods\queue-plugin\src\winmm-proxy\loadtest.c" /Fe:"E:\github\melvor2mods\queue-plugin\build\loadtest.exe" /Fo:"E:\github\melvor2mods\queue-plugin\build\loadtest.obj"
exit /b %errorlevel%
