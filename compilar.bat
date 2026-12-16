@echo off
rem Torna a crear CalendariBarra.exe amb el compilador que ja porta Windows
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:CalendariBarra.exe /win32res:src\app.res /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll /r:System.Xml.dll /r:System.Core.dll /r:System.Web.Extensions.dll src\*.cs
pause
