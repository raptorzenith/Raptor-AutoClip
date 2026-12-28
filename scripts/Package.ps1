$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$m=Get-Content raptor.json -Raw | ConvertFrom-Json
$tag="v$($m.version)"
$file="RaptorAutoClip-Portable-x64-$tag.zip"
if($m.distribution.packages[0].filename -ne $file -or $m.distribution.releaseTag -ne $tag -or
   $m.channel -ne 'alpha' -or $tag -notmatch '^v\d+\.\d+\.\d+-alpha\.\d+$' -or
   ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne $tag)){throw 'Invalid version'}
$build=(New-Item -ItemType Directory "artifacts/$([guid]::NewGuid())").FullName
$app="$build/app"
$out=(New-Item -ItemType Directory "$build/release").FullName
dotnet publish App -c Release -r win-x64 --self-contained true --no-restore -p:DebugType=None -o $app
if($LASTEXITCODE){throw 'publish failed'}
Copy-Item notices -Destination $app -Recurse
Copy-Item LICENSE,README.md,README.fr.md,CHANGELOG.md,scripts/Install-Tools.ps1 -Destination $app
Copy-Item docs -Destination $app -Recurse
$cache=(Get-Content App/obj/project.assets.json -Raw | ConvertFrom-Json).packageFolders.PSObject.Properties.Name | Select-Object -First 1
$deps=(Get-Content App/packages.lock.json -Raw | ConvertFrom-Json).dependencies.'net10.0'
foreach($id in 'Avalonia.Angle.Windows.Natives','SkiaSharp','SkiaSharp.NativeAssets.Win32','HarfBuzzSharp','HarfBuzzSharp.NativeAssets.Win32','Microsoft.ML.OnnxRuntime','Microsoft.ML.OnnxRuntime.Managed','System.Numerics.Tensors','Microsoft.NETCore.App.Runtime.win-x64'){
  $version=$deps.$id.resolved
  if($id -eq 'Microsoft.NETCore.App.Runtime.win-x64'){$version=(Get-Content "$app/AutoClip.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks[0].version}
  $files=Get-ChildItem "$cache/$id/$version" -File | Where-Object Name -Match '^(license|third-?party-?notices)'
  if(!$files){throw "Missing notices $id"}
  foreach($item in $files){Copy-Item -LiteralPath $item.FullName -Destination "$app/notices/$id-$($item.Name)"}
}
if(Get-ChildItem $app -File -Recurse | Where-Object Name -Match '\.(pdb|wav|mp4|bin|log|key|pem|env|db|srt)$'){throw 'Unexpected file'}
[IO.Compression.ZipFile]::CreateFromDirectory($app,"$out/$file")
$archive=[IO.Compression.ZipFile]::OpenRead("$out/$file")
try {
  if(($archive.Entries.Length | Measure-Object -Sum).Sum -gt 300MB){throw 'Size'}
  foreach($entry in $archive.Entries){
    if($entry.FullName -match '(^[\\/]|\.\.|:)' -or !$entry.Length){throw $entry.FullName}
  }
} finally {$archive.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory("$out/$file","$build/check")
$exe="$build/check/AutoClip.exe"
if((& $exe --version) -ne $m.version -or ((& $exe --raptor-info | ConvertFrom-Json).id -ne $m.id)){throw 'Bad executable'}
$standalone="RaptorAutoClip-Portable-x64-$tag.exe"
if ($m.distribution.packages[1].filename -ne $standalone){throw 'EXE name mismatch'}
$notices="$build/NOTICES.txt"
Get-Content LICENSE | Set-Content $notices
Get-ChildItem "$app/notices" -File | Sort-Object Name | ForEach-Object {
  Add-Content $notices ("--- "+$_.Name)
  Get-Content $_.FullName | Add-Content $notices
}
dotnet publish App -c Release -r win-x64 --self-contained true --no-restore -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None "-p:NoticesFile=$notices" -o "$build/single"
if($LASTEXITCODE){throw 'EXE publish'}
$null=New-Item -ItemType Directory "$build/hub"
$managed="$build/hub/$($m.id).exe"
Copy-Item "$build/single/AutoClip.exe" $managed
if((& $managed --version) -ne $m.version -or ((& $managed --raptor-info | ConvertFrom-Json).id -ne $m.id) -or
   !((& $managed --notices) -match 'Avalonia.txt')){throw 'EXE contract'}
Copy-Item $managed "$out/$standalone"

Copy-Item raptor.json,CHANGELOG.md -Destination $out
dotnet restore scripts/HubContract --locked-mode
if($LASTEXITCODE){throw 'Hub test restore'}
dotnet run --no-restore --project scripts/HubContract -- "$out/$standalone"
if($LASTEXITCODE){throw 'Hub contract'}
Get-ChildItem $out -File | ForEach-Object {"$((Get-FileHash $_.FullName).Hash)  $($_.Name)"} | Set-Content "$out/SHA256SUMS.txt" -Encoding ascii
if($env:GITHUB_OUTPUT){"folder=$out" | Add-Content $env:GITHUB_OUTPUT}
Write-Output $out
