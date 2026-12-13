# Tests — 1MoreClick

> Last Updated: 2026-08-03

## Structure

```
tests/
 ├── unit/          ← C# unit tests (GroupDetectorTests, VerifyInstallTests)
 └── integration/   ← PowerShell Registry tests
```

## How to Run

### Unit Tests
```bash
dotnet test tests/unit/
```

### Integration Tests
```powershell
.\tests\integration\RegistryToggleTests.ps1
```
> **Note:** Must run as Administrator

## Status

Three net48 unit suites exist under `tests/unit/` and are run directly as executables
(`dotnet test` is not used for these net48 suites): `ColumnLayoutTests`, `LayoutStoreTests`,
`InstallerSafetyTests`. Build each with `dotnet build -c Release`, then run the produced
`bin\Release\net48\*.exe`.