# Setup environment
$ngrokPath = "$env:USERPROFILE\.ngrok"
$env:Path += ";$ngrokPath"

Write-Host "Starting MCP server and .NET app..." -ForegroundColor Cyan

# Start MCP server in background
Write-Host "Starting MCP server on http://127.0.0.1:8001" -ForegroundColor Green
$venvPython = ".\.venv\Scripts\python.exe"
Start-Process -NoNewWindow -FilePath $venvPython -ArgumentList "mcp_server/server.py"

# Wait a moment for server to start
Start-Sleep -Seconds 2

# Start .NET app
Write-Host "Starting .NET app on http://localhost:5000" -ForegroundColor Green
Start-Process -FilePath "cmd.exe" -ArgumentList "/k cd AgentApp && dotnet run"

Write-Host "`nBoth services should now be running." -ForegroundColor Cyan
Write-Host "Open http://localhost:5000 in your browser." -ForegroundColor Yellow
