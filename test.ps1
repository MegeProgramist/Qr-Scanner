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
    throw "Не найден $zxing."
}

# Тестовые сборки кладём во временную папку, чтобы не мусорить в проекте.
$work = Join-Path $env:TEMP 'QrScanTests'
if (Test-Path $work) {
    Remove-Item $work -Recurse -Force
}
New-Item -ItemType Directory $work | Out-Null
Copy-Item $zxing (Join-Path $work 'zxing.dll')

$common = @(
    '/nologo',
    '/codepage:65001',
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    ('/r:' + $zxing)
)

function Invoke-TestBuild([string]$name, [string[]]$sources) {
    $out = Join-Path $work ($name + '.exe')
    $arguments = @('/target:exe', ('/out:' + $out)) + $common + $sources
    & $csc $arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Не удалось собрать $name."
    }

    Write-Output ''
    Write-Output "=== $name ==="
    & $out
    if ($LASTEXITCODE -ne 0) {
        throw "Тест $name завершился с ошибкой."
    }
}

try {
    Invoke-TestBuild 'DecodeTest' @(
        (Join-Path $root 'tools\DecodeTest.cs'),
        (Join-Path $root 'src\QrDecoder.cs'),
        (Join-Path $root 'src\QrContent.cs')
    )

    Invoke-TestBuild 'HotkeyTest' @(
        (Join-Path $root 'tools\HotkeyTest.cs'),
        (Join-Path $root 'src\HotkeyWindow.cs')
    )

    Write-Output ''
    Write-Output 'Все тесты пройдены.'
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
