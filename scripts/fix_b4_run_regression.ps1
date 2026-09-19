# Compile + run tests/b1c_b2_regression_test.cs against the REAL Release build.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$sdk    = 'C:\Program Files\dotnet\sdk\11.0.100-preview.5.26302.115'
$csc    = Join-Path $sdk 'Roslyn\bincore\csc.dll'
$ref    = 'C:\Users\Admin\.nuget\packages\microsoft.netframework.referenceassemblies.net48\1.0.3\build\.NETFramework\v4.8'
$outDir = Join-Path $root 'src\1MoreClick.App\bin\Release\net48\net48'
$exe    = Join-Path $outDir '1MoreClick.exe'
$bgSrc  = Join-Path $root 'src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs'
$catSrc = Join-Path $root 'src\1MoreClick.App\Models\RegistryCatalog.cs'
$harness = Join-Path $root 'tests\b1c_b2_regression_test.cs'
$verifyExe = Join-Path $outDir 'B1C_B2_verify.exe'

foreach ($p in @($csc, (Join-Path $ref 'mscorlib.dll'), $exe, $bgSrc, $catSrc, $harness)) {
    if (-not (Test-Path -LiteralPath $p)) { throw ("MISSING: " + $p) }
}
Write-Output "toolchain paths OK"

Push-Location $outDir
try {
    $cscArgs = @(
        $csc, '/nologo', ('/lib:' + $ref),
        '/r:mscorlib.dll', '/r:System.dll', '/r:System.Core.dll', '/r:System.Xaml.dll',
        '/r:WindowsBase.dll', '/r:PresentationCore.dll', '/r:PresentationFramework.dll',
        ('/r:' + $exe), $harness, ('-out:' + $verifyExe)
    )
    & dotnet $cscArgs
    if ($LASTEXITCODE -ne 0) { throw ("COMPILE FAILED (exit " + $LASTEXITCODE + ")") }
    Write-Output "COMPILE OK"

    & $verifyExe $bgSrc $catSrc
    $code = $LASTEXITCODE
    Write-Output ("HARNESS EXIT CODE: " + $code)
    exit $code
}
finally { Pop-Location }