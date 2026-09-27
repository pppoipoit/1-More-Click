Set-Location 'E:\Project\1 More Click\1 More Click v0.5'
$log = 'tests\_build_log.txt'
"[BUILD] start $(Get-Date -Format 'HH:mm:ss')" | Out-File $log -Encoding UTF8

# Rule 03 — force clean: wipe obj/ bin/ before every build
foreach($d in @('src\1MoreClick.App\obj','src\1MoreClick.App\bin','src\OneMoreClick.Core\obj','src\OneMoreClick.Core\bin')){
  if(Test-Path $d){
    Remove-Item $d -Recurse -Force -ErrorAction SilentlyContinue
    "[BUILD] removed $d" | Out-File $log -Append -Encoding UTF8
  }
}

& dotnet build 'src\1MoreClick.App\1MoreClick.App.csproj' -c Release 2>&1 | Out-File $log -Append -Encoding UTF8
"[BUILD] exit=$LASTEXITCODE end $(Get-Date -Format 'HH:mm:ss')" | Out-File $log -Append -Encoding UTF8
