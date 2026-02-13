set WORKSPACE=..\Assets
set LUBAN_DLL=Tools\Luban\Luban.dll

dotnet %LUBAN_DLL% ^
    -t client ^
    -c cs-bin ^
    -d bin  ^
    --conf luban.conf ^
    -x outputCodeDir=%WORKSPACE%\GameLogic\Config ^
    -x outputDataDir=%WORKSPACE%\Resources\Config

pause