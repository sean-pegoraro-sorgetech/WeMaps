param()
$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
New-Item -ItemType Directory -Force (Join-Path $base 'work') | Out-Null
$sources=@((Join-Path $base 'shared\Workspace.cs'),(Join-Path $base 'src\MapModel.cs'),(Join-Path $base 'tests\CoreTests.cs'))
& (Join-Path $fx 'csc.exe') /nologo /target:exe /main:CoreTests "/out:$base\work\CoreTests.exe" /r:System.dll /r:System.Core.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll @sources
if($LASTEXITCODE -ne 0){throw 'Core test build failed'}
& "$base\work\CoreTests.exe"
if($LASTEXITCODE -ne 0){throw 'Core tests failed'}
