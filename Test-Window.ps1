$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System','System.Core','System.Xml','System.Security','System.Web.Extensions','System.IO.Compression','System.Xaml','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework') | ForEach-Object {'/r:'+(Join-Path $fx ($_+'.dll'))}
& (Join-Path $fx 'csc.exe') /nologo /target:exe /main:WindowTests "/out:$base\work\WindowTests.exe" "/r:$base\work\WeMaps.exe" @refs "$base\tests\WindowTests.cs"
if($LASTEXITCODE -ne 0){throw 'Window test compilation failed'}
Copy-Item "$base\src\WeMaps.exe.config" "$base\work\WindowTests.exe.config" -Force
Push-Location $base
try{& "$base\work\WindowTests.exe";if($LASTEXITCODE -ne 0){throw 'Window tests failed'}}finally{Pop-Location}
