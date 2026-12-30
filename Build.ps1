# Build with Roslyn and the Windows .NET Framework WPF assemblies, without network access.
[CmdletBinding()]
param(
    [string] $Compiler,
    [string] $Output = 'releases/gpt小龙娘1.2.exe',
    [switch] $Review
)
$ErrorActionPreference = 'Stop'

if (-not $Compiler) {
    $local = Join-Path $PSScriptRoot 'work/tools/roslyn/pkg/tasks/net472/csc.exe'
    $nuget = Join-Path $HOME '.nuget/packages/microsoft.net.compilers.toolset'
    $candidates = @($local)
    if (Test-Path -LiteralPath $nuget) {
        $candidates += Get-ChildItem -LiteralPath $nuget -Directory |
            Sort-Object LastWriteTime -Descending |
            ForEach-Object { Join-Path $_.FullName 'tasks/net472/csc.exe' }
    }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    if (Test-Path -LiteralPath $vswhere) {
        $candidates += & $vswhere -latest -products '*' -find 'MSBuild\**\Bin\Roslyn\csc.exe'
    }
    $Compiler = $candidates | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (-not $Compiler) { throw '请用 -Compiler 指定 Roslyn csc.exe，详见 README。' }
$Compiler = (Resolve-Path -LiteralPath $Compiler).Path
$framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
if (-not (Test-Path -LiteralPath $framework)) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319'
}
$refs = @('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms',
          'System.Xaml','System.Configuration','WPF/PresentationCore','WPF/PresentationFramework',
          'WPF/WindowsBase','WPF/UIAutomationClient','WPF/UIAutomationTypes')
$options = @('/nologo','/noconfig','/nostdlib+','/langversion:latest','/codepage:65001',
             '/optimize+','/platform:anycpu','/deterministic+')
foreach ($ref in $refs) {
    $options += "/reference:$(Join-Path $framework "$ref.dll")"
}
Push-Location -LiteralPath $PSScriptRoot
try {
    if ($Review) {
        $Output = 'work/qa/12/Review12.exe'
        $options += @('/target:exe','tools/Review12.cs')
    } else {
        $options += @('/target:winexe','/unsafe+','/win32icon:assets/frost.ico','/resource:assets/frost.ico,frost.ico')
        foreach ($name in @('body','wing','cup','sleeve','cloud','eyes','gaze','mouth')) {
            $options += "/resource:assets/character/$name.png,$name.png"
        }
        $options += Get-ChildItem -LiteralPath 'src/Companion' -Filter '*.cs' -File |
            Sort-Object Name | ForEach-Object { $_.FullName }
    }
    $folder = Split-Path -Parent $Output
    if ($folder -and -not (Test-Path -LiteralPath $folder)) {
        New-Item -ItemType Directory -Path $folder | Out-Null
    }
    & $Compiler "/out:$Output" @options
    if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }
    Get-Item -LiteralPath $Output | Select-Object FullName, Length
} finally {
    Pop-Location
}
