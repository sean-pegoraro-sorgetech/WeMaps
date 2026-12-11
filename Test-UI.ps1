$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System','System.Core','System.Xml','System.Security','System.Web.Extensions','System.IO.Compression','System.Xaml','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework') | ForEach-Object {'/r:'+(Join-Path $fx ($_+'.dll'))}
& (Join-Path $fx 'csc.exe') /nologo /target:exe /main:UiTests "/out:$base\work\UiTests.exe" "/resource:$base\src\Strings.it.json,Strings.it.json" @refs "$base\shared\Workspace.cs" "$base\src\MapModel.cs" "$base\src\MapCanvas.cs" "$base\src\Theme.cs" "$base\src\Localization.cs" "$base\tests\UiTests.cs"
if($LASTEXITCODE -ne 0){throw 'UI test compilation failed'}
Push-Location $base
try{& "$base\work\UiTests.exe";if($LASTEXITCODE -ne 0){throw 'UI tests failed'}}finally{Pop-Location}
