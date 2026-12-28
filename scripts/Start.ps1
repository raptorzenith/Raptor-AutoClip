$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/.."
try {
  $env:PATH = "$PWD/local/ffmpeg-9.1-essentials_build/bin;$PWD/local/Release;$env:PATH"
  dotnet run --project App --configuration Release --no-restore
} finally {
  Pop-Location
}
