@echo off
rem Compila i passa les proves del lector de calendaris (cal tenir Windows a l'hora de Madrid)
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:proves.exe /r:System.Xml.dll /r:System.Core.dll src\Ical.cs tests\ProvesIcal.cs && proves.exe
pause
