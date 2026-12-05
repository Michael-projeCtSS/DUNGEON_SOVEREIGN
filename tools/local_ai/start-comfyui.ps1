Start-Process -FilePath "C:\AI\ComfyUI_windows_portable\run_nvidia_gpu.bat" -WorkingDirectory "C:\AI\ComfyUI_windows_portable"
Start-Sleep -Seconds 8
Start-Process "http://127.0.0.1:8188"
