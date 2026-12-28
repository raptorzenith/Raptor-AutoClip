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
foreach($id in 'Avalonia.Angle.Windows.Natives','SkiaSharp','SkiaSharp.NativeAssets.Win32','HarfBuzzSharp','HarfBuzzSharp.NativeAssets.Win32','Microsoft.NETCore.App.Runtime.win-x64'){
  $version=$deps.$id.resolved
  if($id -like 'Microsoft.*'){$version=(Get-Content "$app/AutoClip.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks[0].version}
  $files=Get-ChildItem "$cache/$id/$version" -File | Where-Object Name -Match '^(license|third-party-notices)'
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
Copy-Item raptor.json,CHANGELOG.md -Destination $out
Get-ChildItem $out -File | ForEach-Object {"$((Get-FileHash $_.FullName).Hash)  $($_.Name)"} | Set-Content "$out/SHA256SUMS.txt" -Encoding ascii
if($env:GITHUB_OUTPUT){"folder=$out" | Add-Content $env:GITHUB_OUTPUT}
Write-Output $out
