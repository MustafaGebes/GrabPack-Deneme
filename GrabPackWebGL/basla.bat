@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo GrabPack WebGL baslatiliyor...
echo Tarayici birazdan acilacak. Kapatmak icin bu pencerede Ctrl+C.
python serve_webgl.py 8000
if errorlevel 1 (
  echo.
  echo Python bulunamadi veya sunucu baslamadi.
  pause
)
