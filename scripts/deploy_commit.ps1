Set-Location 'E:\Project\1 More Click\1 More Click v0.5'

# Deploy
Copy-Item 'Portable\1MoreClick.exe' 'OUTPUT_READY\Portable\' -Force
Copy-Item 'version.json' 'OUTPUT_READY\Portable\' -Force
Write-Host 'Deploy: Copied 1MoreClick.exe and version.json to OUTPUT_READY/Portable/'

# Git status check
git status --short

# Git add + commit
git add version.json 'Portable/version.json' 'OUTPUT_READY/Portable/version.json' CHANGELOG.md TODO.md
git commit -m "release: v1.6.10 (b90) - Win7 support + T8 + cleanup

Files: version.json (x3), CHANGELOG.md, TODO.md
Reason: Release build with Win7 Safe-Mode UI support, T8 polish,
banner verification, and cleanup from prior session
Test: Build 0 errors, deployed to Portable/ and OUTPUT_READY/Portable/"

Write-Host "Commit done. Hash:"
git rev-parse --short HEAD
