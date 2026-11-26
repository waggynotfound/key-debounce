$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$src = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object FullName)
$out = Join-Path $root 'KeyDebounce.exe'
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /warn:4 /warnaserror+ /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/win32manifest:$root\assets\app.manifest" "/win32icon:$root\assets\KeyDebounce.ico" "/out:$out" $src
if ($LASTEXITCODE -ne 0) { throw 'Build failed. If Key Debounce is running, exit it before rebuilding.' }
Write-Host "Built $out"
