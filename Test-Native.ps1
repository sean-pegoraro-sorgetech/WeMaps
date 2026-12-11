$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System','System.Core','System.Xml','System.Security','System.Web.Extensions','System.IO.Compression','System.Xaml','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework') | ForEach-Object {'/r:'+(Join-Path $fx ($_+'.dll'))}
& "$fx\csc.exe" /nologo /target:exe "/out:$base\work\NativeTests.exe" "/r:$base\work\WeMaps.exe" @refs "$base\tests\NativeTests.cs"
if($LASTEXITCODE -ne 0){throw 'Native test compilation failed'}
Copy-Item "$base\src\WeMaps.exe.config" "$base\work\NativeTests.exe.config" -Force
& "$fx\csc.exe" /nologo /target:exe "/out:$base\work\IsolatedDesktop.exe" "$base\tests\IsolatedDesktop.cs"
if($LASTEXITCODE -ne 0){throw 'Isolated desktop compilation failed'}
& "$base\work\IsolatedDesktop.exe" "$base\work\NativeTests.exe"
$code=$LASTEXITCODE
Get-Content "$base\work\native-check.log"
if($code -ne 0){throw 'Native checks failed'}
