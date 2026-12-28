# Optional, per-copy installation. Never run by AutoClip.
param([switch]$Speech,[switch]$Laughs,[string]$OfflineFolder)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$base=Join-Path $PSScriptRoot 'tools'
$null=New-Item $base -ItemType Directory -Force
$stage=(New-Item (Join-Path $base ([guid]::NewGuid().ToString())) -ItemType Directory).FullName
function Get-VerifiedFile($url,$name,$hash) {
  $path=Join-Path $stage $name
  if ($OfflineFolder) {
    Copy-Item -LiteralPath (Join-Path $OfflineFolder $name) -Destination $path
  } else {
  & "$env:SystemRoot/System32/curl.exe" --proto '=https' --proto-redir '=https' -fsSL --retry 1 --max-time 1200 --speed-limit 1024 --speed-time 45 -o $path $url
  if ($LASTEXITCODE) {throw "Download failed: $name"}
  }
  if ((Get-FileHash $path).Hash -ne $hash) { throw "SHA256 mismatch: $name" }
}
if (!(Test-Path "$base/ffmpeg")) {
  Get-VerifiedFile 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip' 'ff.zip' 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd'
  Expand-Archive "$stage/ff.zip" "$stage/ff"
  $ff="$stage/ff/ffmpeg-9.1-essentials_build"
  foreach($name in 'ffmpeg','ffprobe','ffplay') {
    Move-Item -LiteralPath "$ff/bin/$name.exe" -Destination "$ff/$name.exe"
  }
  [IO.Directory]::Move($ff,"$base/ffmpeg")
  Remove-Item -LiteralPath "$stage/ff.zip"
}
if ($Speech -and !(Test-Path "$base/whisper")) {
  Get-VerifiedFile 'https://github.com/ggml-org/whisper.cpp/releases/download/b5907/whisper-bin-x64.zip' 'w.zip' 'ecca07b277d943e9b9f4712856a144b857271a6b333104e511e1988e80db582b'
  Expand-Archive "$stage/w.zip" "$stage/w"
  Get-VerifiedFile 'https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-tiny.bin' 'tiny.bin' 'be07e048e1e599ad46341c8d2a135645097a538221678b7acdd1b1919c6e1b21'
  Move-Item -LiteralPath "$stage/tiny.bin" -Destination "$stage/w/Release/tiny.bin"
  [IO.Directory]::Move("$stage/w/Release","$base/whisper")
  Remove-Item -LiteralPath "$stage/w.zip"
}
if ($Laughs -and !(Test-Path "$base/yamnet.onnx")) {
  Get-VerifiedFile 'https://huggingface.co/zeropointnine/yamnet-onnx/resolve/ac2ca3bd45d12ec1f19f1144205ea529b4e9dedf/yamnet.onnx' 'yamnet.onnx' '1510041DCE24A2E9E84EC546807AC408AE496DA6D1ED41BC3CCBA649623F8E19'
  Move-Item -LiteralPath "$stage/yamnet.onnx" -Destination "$base/yamnet.onnx"
}
$exe=Join-Path $PSScriptRoot 'AutoClip.exe'
if(!(Test-Path $exe)){throw 'Use the extracted ZIP for setup.'}
& $exe --check-health
if($LASTEXITCODE){throw 'Missing FFmpeg tools'}
