@echo off
setlocal EnableDelayedExpansion

rem ---------------------------------------------------------------------------
rem  Starts mono-reactnet-starter locally: Postgres (docker) -> migrations -> API + client.
rem  One dotnet run starts both: Core.Api's SpaProxy launches the React dev server from Core.Client.
rem  Paths are relative to this script (repository root; the client is Core.Client\).
rem
rem  The project gets its OWN Postgres container on DB_PORT (default 5450), so it
rem  never connects to another project's database that happens to own 5432 or 5440.
rem  Anything already running (DB container; API on 7125 stops the script) is
rem  reused instead of started twice.
rem ---------------------------------------------------------------------------

set BACKEND_DIR=%~dp0
if "%BACKEND_DIR:~-1%"=="\" set BACKEND_DIR=%BACKEND_DIR:~0,-1%

set DB_CONTAINER=mono-reactnet-postgres
set DB_VOLUME=mono-reactnet-pgdata
set DB_PORT=5450
set DB_NAME=mono-reactnet-db
set DB_PASSWORD=123
set API_URL=https://localhost:7125
set FRONTEND_PORT=5273

rem Inherited by the API window and by "dotnet ef" below.
set ConnectionStrings__CoreDb=Host=localhost;Port=%DB_PORT%;Database=%DB_NAME%;Username=postgres;Password=%DB_PASSWORD%

rem Required tools (npm is used by the client dev server that the API starts).
for %%T in (docker dotnet npm curl) do (
    where %%T >nul 2>&1
    if errorlevel 1 (
        echo Missing: %%T. Install it and run this script again.
        pause
        exit /b 1
    )
)
dotnet ef --version >nul 2>&1
if errorlevel 1 (
    echo dotnet-ef is missing. Install it with: dotnet tool install --global dotnet-ef
    pause
    exit /b 1
)

rem Another project's API or client on these ports would be reused by mistake, so stop instead.
for %%P in (7125 5121 %FRONTEND_PORT%) do (
    netstat -ano | findstr /C:":%%P " | findstr /C:"LISTENING" >nul
    if not errorlevel 1 (
        echo Port %%P is already in use - another project, or this one already running. Stop it first.
        pause
        exit /b 1
    )
)

echo ============================================
echo  1/3 Postgres (container %DB_CONTAINER% on port %DB_PORT%)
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
    docker run -d --name %DB_CONTAINER% -p %DB_PORT%:5432 -e POSTGRES_PASSWORD=%DB_PASSWORD% -e POSTGRES_DB=%DB_NAME% -v %DB_VOLUME%:/var/lib/postgresql/data pgvector/pgvector:0.8.7-pg17-trixie >nul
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
echo  2/3 Applying database migrations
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
echo  3/3 API on %API_URL% and client on port %FRONTEND_PORT% (one dotnet run)
echo ============================================
rem The https launch profile also starts the React dev server (SpaProxy) and opens the browser.
start "mono-reactnet" cmd /k "cd /d "%BACKEND_DIR%" && dotnet run --project Core.Api --launch-profile https"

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

echo Waiting for the client (first run installs the npm packages)...
for /L %%i in (1,1,150) do (
    curl -s -o nul -w "%%{http_code}" http://localhost:%FRONTEND_PORT%/ 2>nul | findstr 200 >nul && goto done
    timeout /t 2 /nobreak >nul
)
echo The client did not start within 5 minutes - check the mono-reactnet window for errors.
pause
exit /b 1

:done
echo.
echo mono-reactnet-starter is up:
echo   - app      -^> http://localhost:%FRONTEND_PORT%   (opening %API_URL% redirects here)
echo   - API      -^> %API_URL%   (Swagger: %API_URL%/swagger)
echo   - database -^> localhost:%DB_PORT% / %DB_NAME% (docker container %DB_CONTAINER%)
echo.
echo Sign in as admin@example.com / Admin@1234 - on first sign-in you'll be asked
echo to set a new email and password.
echo.
echo Stop the API and the client together by closing the mono-reactnet window (or Ctrl+C in it).
echo Stop the database with: docker stop %DB_CONTAINER%
endlocal
