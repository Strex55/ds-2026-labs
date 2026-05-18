@echo off

echo Stopping Nginx...
docker rm -f nginx-pa2 >nul 2>nul

echo Stopping Valuator processes...
taskkill /FI "WINDOWTITLE eq Valuator 5001*" /T /F >nul 2>nul
taskkill /FI "WINDOWTITLE eq Valuator 5002*" /T /F >nul 2>nul

echo Stopping Redis...
docker stop redis-pa1 >nul 2>nul

echo.
echo System stopped.
pause