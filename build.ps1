[CmdletBinding()]
param([switch]$Test,[switch]$Package)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $fx 'csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) {throw 'Necesitas Windows x64 con .NET Framework 4.8.'}
    $out = Join-Path $PSScriptRoot 'build'
    New-Item -Path $out -ItemType Directory -Force | Out-Null
    & .\tools\Icon.ps1 -OutputFile (Join-Path $out 'NexusDesk.ico')
    $refs = @('System','System.Core','System.Drawing','System.Windows.Forms','System.Xaml','System.Runtime.Serialization','System.Xml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','WPF\UIAutomationTypes')
    $opt = @('/nologo','/target:winexe','/platform:x64','/codepage:65001','/optimize+','/warnaserror+','/win32icon:build\NexusDesk.ico','/win32manifest:src\app.manifest','/resource:src\Main.xaml,Main.xaml','/resource:LICENSE,LICENSE','/resource:CREDITOS.md,CREDITOS.md','/resource:LEEME.txt,LEEME.txt','/resource:build\NexusDesk.ico,NexusDesk.ico')
    foreach($lib in $refs){$opt += "/reference:$fx\$lib.dll"}
    $sources = @(Get-ChildItem .\src\*.cs | Sort-Object Name | Select-Object -ExpandProperty FullName)
    & $compiler @opt '/out:build\NexusDesk.exe' @sources
    if($LASTEXITCODE -ne 0){throw 'Error al compilar NexusDesk'}
    $version = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $out 'NexusDesk.exe')).Version.ToString(3)
    [IO.File]::WriteAllText((Join-Path $out 'VERSION.txt'),$version)
    foreach($doc in @('LICENSE','CREDITOS.md','LEEME.txt')){Copy-Item -LiteralPath ".\$doc" -Destination $out -Force}
    Write-Host "NexusDesk $version - Windows x64"
    $testProcess = Start-Process -FilePath (Join-Path $out 'NexusDesk.exe') -ArgumentList '--comprobar' -Wait -PassThru -WindowStyle Hidden
    if ($testProcess.ExitCode -ne 0) {throw "Fallo del autodiagnostico: $($testProcess.ExitCode)"}
    if($Test) {
        & $compiler '/nologo' '/target:winexe' '/platform:x64' '/out:build\Example.exe' 'tests\Example.cs'
        if($LASTEXITCODE -ne 0){throw 'No se pudo compilar el programa de ejemplo'}
        & $compiler @opt '/target:exe' '/main:NexusDesk.Suite' '/out:build\Suite.exe' @sources 'tests\Suite.cs'
        if($LASTEXITCODE -ne 0){throw 'Error al compilar las pruebas'}
        & .\build\Suite.exe
        if($LASTEXITCODE -ne 0){throw 'Fallo de pruebas'}
    }
    if($Package){
        $exe=Join-Path $out 'NexusDesk.exe'
        $digest=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
        [IO.File]::WriteAllText("$exe.sha256","$digest  NexusDesk.exe")
        $files = @('NexusDesk.exe','VERSION.txt','LICENSE','CREDITOS.md','LEEME.txt') | ForEach-Object {Join-Path $out $_}
        $zip=Join-Path $out "NexusDesk-$version-win-x64.zip"
        Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
        $sha=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
        [IO.File]::WriteAllText("$zip.sha256","$sha  "+[IO.Path]::GetFileName($zip))
        Write-Host "$sha  $zip"
    }
} finally {Pop-Location}
