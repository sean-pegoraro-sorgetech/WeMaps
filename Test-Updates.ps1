param([string]$CandidatePath=(Join-Path $PSScriptRoot 'work\WeMaps.exe'))
$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$CandidatePath=[IO.Path]::GetFullPath($CandidatePath)
New-Item -ItemType Directory -Force "$base\work\update-tests" | Out-Null
Copy-Item $CandidatePath "$base\work\update-tests\WeMaps.exe" -Force
Copy-Item ($CandidatePath+'.config') "$base\work\update-tests\WeMaps.exe.config" -Force
& "$fx\csc.exe" /nologo /target:exe "/r:$CandidatePath" /r:System.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/out:$base\work\update-tests\UpdateTests.exe" "$base\tests\UpdateTests.cs"
if($LASTEXITCODE -ne 0){throw 'Update test compilation failed'}
& "$base\work\update-tests\UpdateTests.exe" $CandidatePath
if($LASTEXITCODE -ne 0){throw 'Update tests failed'}
