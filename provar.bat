@echo off
rem Compila i passa les proves (cal tenir Windows a l'hora de Madrid)
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /main:Proves /out:proves.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll /r:System.Xml.dll /r:System.Core.dll /r:System.Web.Extensions.dll src\*.cs tests\Proves.cs && proves.exe
pause
