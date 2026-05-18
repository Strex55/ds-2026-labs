@echo off
cd /d "%~dp0.."

echo Starting Redis...
docker start redis-pa1 >nul 2>nul
if errorlevel 1 (
    docker run --name redis-pa1 -p 6379:6379 -d redis
)

echo Starting RabbitMQ...
docker start rabbitmq-pa3 >nul 2>nul
if errorlevel 1 (
    docker run --name rabbitmq-pa3 -p 5672:5672 -p 15672:15672 -d rabbitmq:3-management
)

echo Waiting for RabbitMQ to start...
timeout /t 20 /nobreak >nul

echo Starting Valuator on port 5001...
start "Valuator 5001" cmd /k "cd /d %cd%\Valuator && dotnet run --urls http://0.0.0.0:5001"

echo Starting Valuator on port 5002...
start "Valuator 5002" cmd /k "cd /d %cd%\Valuator && dotnet run --urls http://0.0.0.0:5002"

echo Starting RankCalculator...
start "RankCalculator" cmd /k "cd /d %cd%\RankCalculator && dotnet run"

echo Starting Nginx...
docker rm -f nginx-pa2 >nul 2>nul
docker run --name nginx-pa2 -p 8080:8080 -v "%cd%\nginx\conf\nginx.conf:/etc/nginx/nginx.conf:ro" -d nginx

echo.
echo PA3 system started.
echo Web app: http://localhost:8080/
echo RabbitMQ UI: http://localhost:15672/
echo RabbitMQ login: guest
echo RabbitMQ password: guest
pause