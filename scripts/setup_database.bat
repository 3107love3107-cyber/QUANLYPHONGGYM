@echo off
chcp 65001 >nul
setlocal
set "SERVER=%~1"
if "%SERVER%"=="" set "SERVER=.\SQLEXPRESS"
set "ROOT=%~dp0.."
set "SQLCMD=sqlcmd"
where sqlcmd >nul 2>nul
if errorlevel 1 set "SQLCMD=C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\sqlcmd.exe"

echo ==^> Khoi tao CSDL GymProDB tren server "%SERVER%" ...
for %%F in (00_CreateDatabase.sql 01_Schema.sql 02_Views.sql 03_StoredProcedures.sql 04_SeedData.sql) do (
    echo   - Dang chay %%F
    "%SQLCMD%" -S "%SERVER%" -E -C -b -I -f 65001 -i "%ROOT%\Database\%%F"
    if errorlevel 1 goto :error
)
echo ==^> Hoan tat. CSDL GymProDB da san sang.
if /i not "%~2"=="nopause" pause
exit /b 0

:error
echo.
echo [LOI] Khoi tao CSDL that bai. Kiem tra SQL Server va ten instance.
if /i not "%~2"=="nopause" pause
exit /b 1
