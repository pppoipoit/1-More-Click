# Build, Test & Verification Gate

## Build & Deploy Pipeline

1. After any code change, run `.\scripts\check-encoding.ps1` and rebuild Release:
   `MSBuild src\1MoreClick.App\1MoreClick.App.csproj /p:Configuration=Release /t:Rebuild /v:m`
2. MSBuild automatically deploys `1MoreClick.exe` and UCRT DLLs to `Portable/` and `OUTPUT_READY/Portable/`.
3. Never report a task complete until the Release build succeeds with 0 errors and relevant tests/checks pass.

## External Command & PowerShell Guard

- Test native Windows CLI syntax (`vssadmin`, `bcdedit`, `reg.exe`, `fsutil`) in a real terminal before embedding in C#.
- Never use single quotes (`'...'`) for native Windows CLI arguments without testing.
- Always check quoting and trailing backslashes (`C:` vs `C:\`).

## Evidence-Based Verification

- Verify registry read-back and `ComputeIsOn()` state after any toggle change.
- Update `CHANGELOG.md` and `TODO.md` at the end of each completed milestone.
