@echo off
setlocal
pushd "%~dp0.." || exit /b 1
set "sdk=%LOCALAPPDATA%\FtkUi\dotnet-8.0.428\dotnet.exe"
if not exist "%sdk%" set "sdk=dotnet"
set "result=0"
for %%P in (PartyMarkers CombatLog BattleWatch PanelDrag PartyOverview) do (
    echo [%%P]
    "%sdk%" run --project tests\%%P -c Release
    if errorlevel 1 set "result=1"
)
popd
if /i not "%~1"=="--no-pause" pause
exit /b %result%
