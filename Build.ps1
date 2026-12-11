param([string]$ReleaseName='0.1.0',[string]$OutputPath='')
$ErrorActionPreference='Stop'
if($ReleaseName -notmatch '^(?:WeMaps\s+)?v?(\d{1,5})\.(\d{1,5})\.(\d{1,5})$'){throw 'Use a release name such as 0.1.0'}
$version=($Matches[1],$Matches[2],$Matches[3],'0') -join '.'
if(($version.Split('.') | Where-Object {[int]$_ -gt 65534}).Count){throw 'Version out of range'}
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
New-Item -ItemType Directory -Force "$base\work" | Out-Null
if(!$OutputPath){$OutputPath="$base\work\WeMaps.exe"}
$metadata=@"
using System.Reflection;
[assembly:AssemblyTitle("WeMaps")]
[assembly:AssemblyProduct("WeMaps")]
[assembly:AssemblyVersion("$version")]
[assembly:AssemblyFileVersion("$version")]
[assembly:AssemblyInformationalVersion("$ReleaseName")]
"@
$metadata | Set-Content "$base\work\Version.cs" -Encoding UTF8
$refs=@('System','System.Core','System.Xml','System.Security','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem','System.Drawing','System.Windows.Forms','System.Xaml','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework') | ForEach-Object {'/r:'+(Join-Path $fx ($_+'.dll'))}
& (Join-Path $fx 'csc.exe') /nologo /target:exe "/out:$base\work\BuildBrand.exe" @refs "$base\tools\BuildBrand.cs"
if($LASTEXITCODE -ne 0){throw 'Brand tool compilation failed'}
& "$base\work\BuildBrand.exe" "$base\work\WeMaps.ico"
if($LASTEXITCODE -ne 0){throw 'Icon generation failed'}
$sources=@(Get-ChildItem "$base\src" -Filter *.cs | ForEach-Object FullName)+@("$base\shared\Workspace.cs","$base\work\Version.cs")
& (Join-Path $fx 'csc.exe') /nologo /target:winexe /platform:anycpu /optimize+ /main:WeMaps.Program "/out:$OutputPath" "/win32icon:$base\work\WeMaps.ico" "/resource:$base\work\WeMaps.ico,WeMaps.ico" "/win32manifest:$base\src\app.manifest" "/resource:$base\src\Strings.it.json,Strings.it.json" @refs @sources
if($LASTEXITCODE -ne 0){throw 'WeMaps build failed'}
Copy-Item "$base\src\WeMaps.exe.config" ($OutputPath+'.config') -Force
Write-Host "Built $OutputPath ($ReleaseName)"
