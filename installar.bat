@echo off
rem Compila CalendariBarra.exe i l'installa a %LOCALAPPDATA%\Programs\G2WCalendar (no cal ser administrador)
setlocal
chcp 65001 >nul
cd /d "%~dp0"
set "DEST=%LOCALAPPDATA%\Programs\G2WCalendar"
set "G2W_EXE=%DEST%\CalendariBarra.exe"
set "OBRA=%TEMP%\G2WCalendar-installar"

rem 1. Compila a part: si falla, la versio installada queda com estava
if exist "%OBRA%" rd /s /q "%OBRA%"
mkdir "%OBRA%" || goto :no_compila
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:"%OBRA%\CalendariBarra.exe" /win32res:src\app.res /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll /r:System.Xml.dll /r:System.Core.dll /r:System.Web.Extensions.dll src\*.cs
if errorlevel 1 goto :no_compila
if not exist "%OBRA%\CalendariBarra.exe" goto :no_compila

rem 2. Tanca l'app nomes si s'executa des de la carpeta fixa (les versions de prova no es toquen)
if not exist "%DEST%" mkdir "%DEST%" || goto :no_copia
powershell -NoProfile -NonInteractive -Command "Get-Process -Name CalendariBarra -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $env:G2W_EXE } | ForEach-Object { $_.Kill(); [void]$_.WaitForExit(5000) }"

rem 3. Hi copia l'exe nou: primer al costat i despres el substitueix d'un sol cop
copy /y "%OBRA%\CalendariBarra.exe" "%G2W_EXE%.nou" >nul || goto :no_copia
move /y "%G2W_EXE%.nou" "%G2W_EXE%" >nul || goto :no_copia
rd /s /q "%OBRA%"

rem 4. L'obre
start "" "%G2W_EXE%"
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
if exist "%G2W_EXE%.nou" del "%G2W_EXE%.nou"
rem Si s'havia tancat, es torna a obrir la versio que hi havia
if exist "%G2W_EXE%" start "" "%G2W_EXE%"
pause
exit /b 1
