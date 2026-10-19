$path = 'src\1MoreClick.App\1MoreClick.App.csproj'
$content = Get-Content $path -Raw
$old = '    <OutputPath>bin\$(Configuration)\net48\</OutputPath>'
$new = '    <OutputPath>bin\$(Configuration)\net48\</OutputPath>' + "`n" + '    <Prefer32Bit>false</Prefer32Bit>'
if ($content -match [regex]::Escape($old)) {
    $content = $content -replace [regex]::Escape($old), $new
    Set-Content $path $content
    Write-Host "SUCCESS: Prefer32Bit added"
} else {
    Write-Host "NOT FOUND: pattern not matched"
    Write-Host "Looking for: $old"
    # Show the actual line
    $lines = $content -split "`n"
    foreach ($line in $lines) {
        if ($line -match 'OutputPath') { Write-Host "FOUND: [$line]" }
    }
}
