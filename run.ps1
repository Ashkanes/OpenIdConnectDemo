# اجرای هر سه پروژه در پنجره‌های جدا
$root = $PSScriptRoot

Start-Process dotnet -ArgumentList 'run','--project','src/AuthServer','--launch-profile','https' -WorkingDirectory $root
Start-Process dotnet -ArgumentList 'run','--project','src/MvcClient','--launch-profile','https' -WorkingDirectory $root
Start-Process dotnet -ArgumentList 'run','--project','src/Api','--launch-profile','https' -WorkingDirectory $root

Write-Host 'Starting AuthServer (7001), MvcClient (7002), Api (7003)...'
Start-Sleep -Seconds 6
Start-Process 'https://localhost:7002'
