$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$name=[Diagnostics.FileVersionInfo]::GetVersionInfo("$base\work\WeMaps.exe").ProductVersion
@"
using System.Reflection;
[assembly:AssemblyProduct("WeMaps")]
[assembly:AssemblyInformationalVersion("$name")]
class FailedUpdate{static int Main(){return 1;}}
"@ | Set-Content "$base\work\FailedUpdate.cs" -Encoding UTF8
& "$fx\csc.exe" /nologo /target:winexe "/out:$base\work\FailedUpdate.exe" "$base\work\FailedUpdate.cs"
if($LASTEXITCODE -ne 0){throw 'Failed candidate compilation failed'}
& "$fx\csc.exe" /nologo /target:exe "/out:$base\work\NativeUpdateTests.exe" "/r:$base\work\WeMaps.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "$base\tests\NativeUpdateTests.cs"
if($LASTEXITCODE -ne 0){throw 'Restart test compilation failed'}
& "$fx\csc.exe" /nologo /target:exe "/out:$base\work\IsolatedDesktop.exe" "$base\tests\IsolatedDesktop.cs"
if($LASTEXITCODE -ne 0){throw 'Isolated desktop compilation failed'}
& "$base\work\IsolatedDesktop.exe" "$base\work\NativeUpdateTests.exe"
$code=$LASTEXITCODE
Get-Content "$base\work\native-update.log"
if($code -ne 0){throw 'Native update checks failed'}
