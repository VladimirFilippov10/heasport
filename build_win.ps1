# Сборка Windows-версии (self-contained, heapsort.exe работает без установленного .NET)
# Запуск в PowerShell из папки проекта:  .\build_win.ps1

$ErrorActionPreference = "Stop"
$PublishDir = "publish\win"

# 1. Публикация под Windows x64
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $PublishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish завершился с ошибкой" }

# 2. Рядом с exe кладём папки с данными и примерами
New-Item -ItemType Directory -Force -Path "$PublishDir\data", "$PublishDir\Examples" | Out-Null
Copy-Item -Path "data\*.json"     -Destination "$PublishDir\data\"     -Force -ErrorAction SilentlyContinue
Copy-Item -Path "Examples\*"      -Destination "$PublishDir\Examples\" -Force -ErrorAction SilentlyContinue

# 3. ZIP-архив для переноса на другой компьютер
$Zip = "Heapsort-win-x64.zip"
Compress-Archive -Path "$PublishDir\*" -DestinationPath $Zip -Force

Write-Host "Готово: $Zip"
Write-Host "Запуск: $PublishDir\heapsort.exe"
