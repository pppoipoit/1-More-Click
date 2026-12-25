# t2_map — known-safe veto map (included as reference/template data)

This folder ships `t2map_*.csv` files as part of the public repository template.
They are tracked in git and deployed to both `Portable\env\t2_map\` and
`OUTPUT_READY\Portable\env\t2_map\` alongside the exe.

## Filename pattern

`t2map_<scope>_<yyMMdd>_<HHmmss>.csv`

- `<scope>` is either `app` or `full`.
- `<yyMMdd>` is a Buddhist Era (BE) date (e.g. `2569` = 2026 CE).
- `<HHmmss>` is a 24-hour timestamp.
- Example: `t2map_app_25691129_142939.csv` = app scope, BE 2569-11-29, 14:29:39.

## App vs Full scope

| Scope | Meaning |
|-------|---------|
| `app` | Contains entries for individually installed applications discovered by the owner's scanning workflow. |
| `full` | Contains the complete inventory including system components, redistributables, and packaged installers that `app` scope may omit. |

Both scopes use the same column layout: file path, safety bucket, volume letter, and related metadata consumed by `SafetyRules.T2MapAgrees`.

## Runtime behaviour

`SafetyRules.T2MapAgrees()` is fail-open: if the t2_map CSVs are absent or unreadable it returns `true`, so a missing t2_map never blocks classification — it simply does not veto any file. Deleting the CSVs weakens the M1 veto layer rather than breaking the app.

The four CSVs currently shipped are:

| File | Scope | Size |
|------|-------|------|
| `t2map_app_25691129_142939.csv` | app | 155,745 B |
| `t2map_app_25691129_162247.csv` | app | 139,511 B |
| `t2map_full_25691129_142939.csv` | full | 633,526 B |
| `t2map_full_25691129_162247.csv` | full | 619,345 B |