@echo off

echo Stopping Nginx...
docker rm -f nginx-pa2 >nul 2>nul

echo Stopping Valuator processes...
taskkill /FI "WINDOWTITLE eq Valuator 5001*" /T /F >nul 2>nul
taskkill /FI "WINDOWTITLE eq Valuator 5002*" /T /F >nul 2>nul

echo Stopping RankCalculator...
taskkill /FI "WINDOWTITLE eq RankCalculator*" /T /F >nul 2>nul

echo Stopping RabbitMQ...
docker stop rabbitmq-pa3 >nul 2>nul

echo Stopping Redis...
docker stop redis-pa1 >nul 2>nul

echo.
echo PA3 system stopped.
pause