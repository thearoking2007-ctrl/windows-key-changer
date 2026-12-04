@echo off
echo ========================================================
echo Compiling Key Changer for PC (Low-End PC Remapper)
echo ========================================================
echo.

set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist %CSC% (
    echo ERROR: Could not find C# compiler at %CSC%
    pause
    exit /b 1
)

%CSC% /nologo /optimize /target:winexe /out:KeyChanger.exe /r:System.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Core.dll Program.cs KeyboardHook.cs AutoStartManager.cs ProfileManager.cs MainForm.cs

if %ERRORLEVEL% EQU 0 (
    echo.
    echo SUCCESS: KeyChanger.exe built successfully!
    echo Memory footprint: ~10-15 MB RAM, 0%% CPU.
    echo.
) else (
    echo.
    echo ERROR: Build failed. Check errors above.
    pause
)
