@echo off
setlocal EnableDelayedExpansion

rem ---------------------------------------------------------------------------
rem  Starts the full starter locally: Postgres (docker) -> migrations -> API -> frontend.
rem  Paths are relative to this script, so it works wherever the two repos sit
rem  side by side (dotnet-backend-starter\ and react-admin-starter\).
rem
rem  The starter gets its OWN Postgres container on DB_PORT (default 5440), so it
rem  never connects to another project's database that happens to own 5432.
rem  Anything already running (DB container, API on 7025, frontend on 5173) is
rem  reused instead of started twice.
rem ---------------------------------------------------------------------------

set BACKEND_DIR=%~dp0
if "%BACKEND_DIR:~-1%"=="\" set BACKEND_DIR=%BACKEND_DIR:~0,-1%
for %%I in ("%BACKEND_DIR%\..\react-admin-starter") do set FRONTEND_DIR=%%~fI

set DB_CONTAINER=starter-postgres-demo
set DB_VOLUME=starter-pgdata
set DB_PORT=5440
set DB_NAME=starter-db
set DB_PASSWORD=123
set API_URL=https://localhost:7025
set FRONTEND_PORT=5173

rem Inherited by the API window and by "dotnet ef" below.
set ConnectionStrings__CoreDb=Host=localhost;Port=%DB_PORT%;Database=%DB_NAME%;Username=postgres;Password=%DB_PASSWORD%

echo ============================================
echo  1/4 Postgres (container %DB_CONTAINER% on port %DB_PORT%)
echo ============================================
docker info >nul 2>&1
if errorlevel 1 (
    echo Docker is not running. Start Docker Desktop and run this script again.
    pause
    exit /b 1
)

docker ps --filter "name=^%DB_CONTAINER%$" --format "{{.Names}}" | findstr /C:"%DB_CONTAINER%" >nul
if %errorlevel%==0 (
    echo Already running.
    goto db_wait
)

docker ps -a --filter "name=^%DB_CONTAINER%$" --format "{{.Names}}" | findstr /C:"%DB_CONTAINER%" >nul
if %errorlevel%==0 (
    echo Found a stopped container - starting it.
    docker start %DB_CONTAINER% >nul
) else (
    echo Creating it ^(data kept in docker volume %DB_VOLUME%^).
    docker run -d --name %DB_CONTAINER% -p %DB_PORT%:5432 -e POSTGRES_PASSWORD=%DB_PASSWORD% -e POSTGRES_DB=%DB_NAME% -v %DB_VOLUME%:/var/lib/postgresql/data postgres:17-alpine >nul
)
if errorlevel 1 (
    echo Failed to start the database container.
    pause
    exit /b 1
)

:db_wait
echo Waiting for Postgres to accept connections...
for /L %%i in (1,1,30) do (
    docker exec %DB_CONTAINER% pg_isready -U postgres >nul 2>&1 && goto db_ready
    timeout /t 1 /nobreak >nul
)
echo Postgres did not become ready in 30 seconds.
pause
exit /b 1

:db_ready
rem The database may not exist yet when an older volume is reused.
docker exec %DB_CONTAINER% psql -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname='%DB_NAME%'" | findstr 1 >nul
if errorlevel 1 docker exec %DB_CONTAINER% psql -U postgres -c "CREATE DATABASE \"%DB_NAME%\"" >nul

echo ============================================
echo  2/4 Applying database migrations
echo ============================================
pushd "%BACKEND_DIR%"
dotnet ef database update --project Core.Infrastructure --startup-project Core.Api
if errorlevel 1 (
    popd
    echo Migrations failed. If "dotnet ef" is missing: dotnet tool install --global dotnet-ef
    pause
    exit /b 1
)
popd

echo ============================================
echo  3/4 Backend (Core.Api) on %API_URL%
echo ============================================
netstat -ano | findstr /C:":7025 " | findstr /C:"LISTENING" >nul
if %errorlevel%==0 (
    echo Port 7025 is already in use - assuming the API is already running.
    goto api_wait
)
rem --urls binds 7025 only: the https launch profile also binds :5120, which
rem another project's API may already hold on this machine.
start "dotnet-backend-starter API" cmd /k "cd /d "%BACKEND_DIR%" && dotnet run --project Core.Api --launch-profile https -- --urls %API_URL%"

:api_wait
echo Waiting for the API to report healthy (first build can take a minute)...
for /L %%i in (1,1,120) do (
    curl -sk -o nul -w "%%{http_code}" %API_URL%/health/ready 2>nul | findstr 200 >nul && goto api_ready
    timeout /t 2 /nobreak >nul
)
echo The API did not become healthy within 4 minutes - check its window for errors.
pause
exit /b 1

:api_ready
echo API is healthy.

echo ============================================
echo  4/4 Frontend (react-admin-starter) on port %FRONTEND_PORT%
echo ============================================
netstat -ano | findstr /C:":%FRONTEND_PORT% " | findstr /C:"LISTENING" >nul
if %errorlevel%==0 (
    echo Port %FRONTEND_PORT% is already in use - assuming the frontend is already running.
    goto done
)
if not exist "%FRONTEND_DIR%\node_modules" (
    echo Installing frontend packages ^(first run only, takes a few minutes^)...
    pushd "%FRONTEND_DIR%"
    call npm ci --no-audit --no-fund
    popd
)
start "react-admin-starter" cmd /k "cd /d "%FRONTEND_DIR%" && npm run dev -- --port %FRONTEND_PORT%"
timeout /t 5 /nobreak >nul

:done
echo.
echo Starter is up:
echo   - app      -^> http://localhost:%FRONTEND_PORT%
echo   - API      -^> %API_URL%   (Swagger: %API_URL%/swagger)
echo   - database -^> localhost:%DB_PORT% / %DB_NAME% (docker container %DB_CONTAINER%)
echo.
echo Sign in as admin@example.com / Admin@1234 - on first sign-in you'll be asked
echo to set a new email and password.
echo.
echo Stop the API and frontend by closing their windows (or Ctrl+C in them).
echo Stop the database with: docker stop %DB_CONTAINER%
start "" http://localhost:%FRONTEND_PORT%
endlocal
