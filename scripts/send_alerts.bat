@echo off
rem ============================================================
rem  GymPro - Gui email nhac het han tu dong mot lan (cho Task Scheduler)
rem  Vi du tao lich chay 08:00 moi ngay (chay trong cmd voi quyen phu hop):
rem    schtasks /Create /SC DAILY /ST 08:00 /TN "GymPro - Nhac het han" /TR "%~f0"
rem  Ket qua ghi vao alert-run.log canh file GymPro.exe
rem ============================================================
setlocal
set "ROOT=%~dp0.."
set "EXE=%ROOT%\src\GymPro.WinForms\bin\Debug\net10.0-windows\GymPro.exe"
if not exist "%EXE%" (
    echo Khong tim thay "%EXE%".
    echo Hay build solution hoac sua duong dan EXE trong scripts\send_alerts.bat.
    exit /b 1
)
"%EXE%" --send-alerts
exit /b %errorlevel%
