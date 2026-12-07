@echo off
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
echo SDK=%WindowsSdkDir%
echo VER=%WindowsSDKVersion%
echo INC=%INCLUDE%
where dumpbin
where cl
