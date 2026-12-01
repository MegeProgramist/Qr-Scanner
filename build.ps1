param(
    [string]$Version = '0.0'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'Не найден csc.exe из состава .NET Framework 4.x.'
}

$zxing = Join-Path $root 'lib\zxing.dll'
if (-not (Test-Path $zxing)) {
    throw "Не найден $zxing. Скачайте пакет ZXing.Net и распакуйте lib\net48\zxing.dll в папку lib."
}

$icon = Join-Path $root 'icon.ico'
if (-not (Test-Path $icon)) {
    throw 'Не найден icon.ico.'
}

# Версия вшивается в exe, чтобы окно «О программе» и проверка обновлений знали,
# какая сборка запущена. В CI сюда приходит номер будущего релиза.
$cleanVersion = ($Version -replace '[^0-9.]', '')
if ($cleanVersion -notmatch '^\d+\.\d+$') {
    $cleanVersion = '0.0'
}
$assemblyVersion = $cleanVersion + '.0.0'

$versionSource = @"
using System.Reflection;

[assembly: AssemblyVersion("$assemblyVersion")]
[assembly: AssemblyFileVersion("$assemblyVersion")]

namespace QrScan
{
    internal static class VersionInfo
    {
        public const string Current = "$cleanVersion";
    }
}
"@
$versionFile = Join-Path $root 'src\Version.g.cs'
[IO.File]::WriteAllText($versionFile, $versionSource, (New-Object System.Text.UTF8Encoding($true)))

$sources = Get-ChildItem (Join-Path $root 'src\*.cs') | ForEach-Object { $_.FullName }
if ($sources.Count -eq 0) {
    throw 'В папке src нет исходников.'
}

$exe = Join-Path $root 'QrScan.exe'

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/codepage:65001',
    ('/out:' + $exe),
    ('/win32icon:' + $icon),
    ('/win32manifest:' + (Join-Path $root 'app.manifest')),
    ('/resource:' + $zxing + ',zxing.dll'),
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    ('/r:' + $zxing)
) + $sources

& $csc $cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Сборка не удалась (код $LASTEXITCODE)."
}

# zxing.dll встроена в exe, поэтому отдельный файл рядом не нужен.
$stale = Join-Path $root 'zxing.dll'
if (Test-Path $stale) { Remove-Item $stale -Force }

Write-Output ''
Write-Output "Готово: $exe"
Write-Output "Версия: $cleanVersion"
Write-Output 'Запустите QrScan.exe, затем нажмите Ctrl+Shift+Q.'
