@echo off
rem ============================================================
rem  GymPro - Build + kiem thu toan bo (can SQL Server dang chay)
rem  Gom: dotnet build, xUnit (khong can CSDL), smoke + uismoke (can CSDL)
rem ============================================================
chcp 65001 >nul
setlocal
cd /d "%~dp0.."

echo === 1/4 Build solution ===
dotnet build GymPro.sln -v q --nologo
if errorlevel 1 exit /b 1

echo === 2/4 xUnit tests ===
dotnet test tests\GymPro.Tests\GymPro.Tests.csproj --no-build -v q --nologo
if errorlevel 1 exit /b 1

echo === 3/4 Smoke (nghiep vu + stored procedure) ===
"tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe" smoke
if errorlevel 1 exit /b 1

echo === 4/4 UI smoke ===
"tools\GymPro.Shots\bin\Debug\net10.0-windows\GymPro.Shots.exe" uismoke
if errorlevel 1 exit /b 1

echo.
echo TAT CA KIEM THU DA DAT.
exit /b 0
