$ngrokPath = "$env:USERPROFILE\.ngrok"
$env:Path += ";$ngrokPath"
Write-Host "ngrok is now available in this terminal session."
Write-Host "Run: & `"$ngrokPath\ngrok.exe`" http 5000"
