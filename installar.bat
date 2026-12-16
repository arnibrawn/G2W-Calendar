@echo off
rem Compila TaskbarCal.exe i l'installa a %LOCALAPPDATA%\Programs\TaskbarCal (no cal ser administrador)
setlocal
chcp 65001 >nul
cd /d "%~dp0"
set "DEST=%LOCALAPPDATA%\Programs\TaskbarCal"
set "TASKBARCAL_EXE=%DEST%\TaskbarCal.exe"
set "OBRA=%TEMP%\TaskbarCal-installar"

rem 1. Compila a part: si falla, la versio installada queda com estava
if exist "%OBRA%" rd /s /q "%OBRA%"
mkdir "%OBRA%" || goto :no_compila
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:"%OBRA%\TaskbarCal.exe" /win32res:src\app.res /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll /r:System.Xml.dll /r:System.Core.dll /r:System.Web.Extensions.dll src\*.cs
if errorlevel 1 goto :no_compila
if not exist "%OBRA%\TaskbarCal.exe" goto :no_compila

rem 2. Tanca l'app nomes si s'executa des de la carpeta fixa (les versions de prova no es toquen),
rem    i la versio antiga (CalendariBarra.exe) d'aquesta sessio, si el nom de producte del fitxer confirma que ho es
if not exist "%DEST%" mkdir "%DEST%" || goto :no_copia
powershell -NoProfile -NonInteractive -Command "$s = (Get-Process -Id $PID).SessionId; Get-Process -Name TaskbarCal,CalendariBarra -ErrorAction SilentlyContinue | ForEach-Object { try { $p = $_.Path; if (($_.Name -eq 'TaskbarCal' -and $p -eq $env:TASKBARCAL_EXE) -or ($_.Name -eq 'CalendariBarra' -and $_.SessionId -eq $s -and [Diagnostics.FileVersionInfo]::GetVersionInfo($p).ProductName -eq 'Calendari a la barra')) { $_.Kill(); [void]$_.WaitForExit(5000) } } catch { } }"

rem 3. Hi copia l'exe nou: primer al costat i despres el substitueix d'un sol cop
copy /y "%OBRA%\TaskbarCal.exe" "%TASKBARCAL_EXE%.nou" >nul || goto :no_copia
move /y "%TASKBARCAL_EXE%.nou" "%TASKBARCAL_EXE%" >nul || goto :no_copia
rd /s /q "%OBRA%"

rem 4. L'obre
start "" "%TASKBARCAL_EXE%"
echo Instal·lat a %DEST%
pause
exit /b 0

:no_compila
echo.
echo No s'ha pogut compilar. La versió instal·lada no s'ha tocat.
pause
exit /b 1

:no_copia
echo.
echo No s'ha pogut copiar l'exe nou a %DEST%.
if exist "%TASKBARCAL_EXE%.nou" del "%TASKBARCAL_EXE%.nou"
rem Si s'havia tancat, es torna a obrir la versio que hi havia
if exist "%TASKBARCAL_EXE%" start "" "%TASKBARCAL_EXE%"
pause
exit /b 1
