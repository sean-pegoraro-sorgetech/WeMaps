param([string]$ReleaseName='0.1.0',[string]$Destination='')
$ErrorActionPreference='Stop'
if(!$Destination){$Destination=Join-Path $PSScriptRoot 'dist'}
New-Item -ItemType Directory -Force $Destination | Out-Null
$exe=Join-Path $Destination 'WeMaps.exe'
& (Join-Path $PSScriptRoot 'Build.ps1') -ReleaseName $ReleaseName -OutputPath $exe
if($LASTEXITCODE -ne 0){throw 'Build failed'}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.txt') -Destination $Destination -Force
Copy-Item -LiteralPath $exe -Destination (Join-Path $Destination 'WeMaps-Setup.exe') -Force
Copy-Item -LiteralPath ($exe+'.config') -Destination (Join-Path $Destination 'WeMaps-Setup.exe.config') -Force
$members=@($exe,($exe+'.config'),(Join-Path $Destination 'README.txt'))
Compress-Archive -LiteralPath $members -DestinationPath (Join-Path $Destination 'WeMaps-update.zip') -Force
Copy-Item -LiteralPath (Join-Path $Destination 'WeMaps-update.zip') -Destination (Join-Path $Destination 'WeMaps-portable.zip') -Force
# The setup executable includes its configuration in the setup ZIP.
Compress-Archive -LiteralPath @((Join-Path $Destination 'WeMaps-Setup.exe'),(Join-Path $Destination 'WeMaps-Setup.exe.config'),(Join-Path $Destination 'README.txt')) -DestinationPath (Join-Path $Destination 'WeMaps-Setup.zip') -Force
$lines=foreach($name in @('WeMaps-update.zip','WeMaps-portable.zip','WeMaps-Setup.zip')){$hash=(Get-FileHash -LiteralPath (Join-Path $Destination $name) -Algorithm SHA256).Hash.ToLowerInvariant();$hash+'  '+$name}
[IO.File]::WriteAllLines((Join-Path $Destination 'SHA256SUMS.txt'),$lines,[Text.UTF8Encoding]::new($false))
Write-Host "Packaged WeMaps $ReleaseName in $Destination"
