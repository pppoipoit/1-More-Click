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

All pending, not yet created.