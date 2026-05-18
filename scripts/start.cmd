@echo off
cd /d "%~dp0.."

echo Starting Redis...
docker start redis-pa1 >nul 2>nul
if errorlevel 1 (
    docker run --name redis-pa1 -p 6379:6379 -d redis
)

echo Starting Valuator on port 5001...
start "Valuator 5001" cmd /k "cd /d %cd%\Valuator && dotnet run --urls http://0.0.0.0:5001"

echo Starting Valuator on port 5002...
start "Valuator 5002" cmd /k "cd /d %cd%\Valuator && dotnet run --urls http://0.0.0.0:5002"

echo Starting Nginx...
docker rm -f nginx-pa2 >nul 2>nul
docker run --name nginx-pa2 -p 8080:8080 -v "%cd%\nginx\conf\nginx.conf:/etc/nginx/nginx.conf:ro" -d nginx

echo.
echo System started.
echo Open: http://localhost:8080/
pause