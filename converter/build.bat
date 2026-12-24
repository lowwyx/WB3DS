@echo off
rem First build the game (make and make cia), it goes into the converter. Builds Converter.exe with the C# compiler that is part of every Windows. Nothing has to be installed.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /target:winexe /out:..\Converter.exe /win32icon:icon.ico /resource:own_icons.png,own_icons.png /resource:..\build\game.3dsx,game.3dsx /resource:..\build\game.cia,game.cia /r:System.Xml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
