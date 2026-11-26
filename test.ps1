$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$bin = [IO.Directory]::CreateDirectory((Join-Path $root 'tests\artifacts')).FullName
foreach ($suite in 'EngineTests','IntegrationTests','StartupTests') {
    $out = Join-Path $bin "$suite.exe"
    $files = @("$root\src\DebounceEngine.cs", "$root\tests\$suite.cs")
    if ($suite -eq 'IntegrationTests') { $files += "$root\src\FilterController.cs", "$root\src\KeyboardHook.cs" }
    if ($suite -eq 'StartupTests') { $files = @("$root\src\StartupRegistration.cs", "$root\tests\$suite.cs") }
    & $csc /nologo /warnaserror+ /optimize+ /codepage:65001 "/out:$out" $files
    if ($LASTEXITCODE -ne 0) { throw "Could not build $suite" }
    & $out
    if ($LASTEXITCODE -ne 0) { throw "$suite failed" }
}
