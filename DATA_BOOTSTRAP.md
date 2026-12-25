# Data Bootstrap — data included as reference template

## Overview

The following data files are tracked in git and ship as part of the public
repository template. A fresh clone contains them; no manual bootstrap is required.

| File | Purpose |
|------|---------|
| `src/1MoreClick.App/Data/SwitchRules.json` | Policy rules that map installer families to silent switches (1,002 B). |
| `src/1MoreClick.App/Data/SilentSwitchDB.json` | Curated silent-switch database (684 B). |
| `src/1MoreClick.App/Data/ChocolateySwitchDB.json` | Public-derived Chocolatey switch data (68,928 B). |
| `src/1MoreClick.App/Data/LocalLearned.json` | Learned switch DB — 2699 entries (file names, paths, app keys, switches, hashes, volume letters, source CSVs). Shipped with `Verified=false` on every entry. |
| `src/1MoreClick.App/Data/t2_map/*.csv` | Four t2_map known-safe veto-map CSVs (app + full scope, Buddhist-era dates). |
| `env/t2_map/*.csv` | Mirrored deployment copy of the same four t2_map CSVs. |

## Learned DB (`LocalLearned.json`) — important behaviour

All 2699 entries shipped in the template have `Verified=false`. The resolver's
step 1 (hash-match lookup) requires `Verified=true`, so these template entries
resolve by NAME until a verification pass marks them `Verified=true`. This is
intentional: the template provides a name-based starting point, not a trusted
hash-based one.

## Starting from an empty learned DB

If you want to begin with no learned entries (for example, to avoid shipping the
owner's template entries), use either of these approaches:

1. Clear button on the extras tab — wipes `LocalLearned.json` to an empty
   `{"SchemaVersion": 6, "Entries": []}` learned DB at runtime.
2. Manual replacement — replace `LocalLearned.json` with:
   `{"SchemaVersion": 6, "Entries": []}`

The app treats a missing or empty learned DB as empty — all lookups fall through
to "none" unless matched by the curated DB (`SilentSwitchDB.json`), rules
(`SwitchRules.json`), or Chocolatey DB (`ChocolateySwitchDB.json`). Write-back
(`LearnedDbWriter.AppendEntry`) creates the file on first ADD.

## t2_map CSVs

The four `t2map_*.csv` files follow the pattern
`t2map_<scope>_<yyMMdd>_<HHmmss>.csv` (Buddhist-era date, `app` or `full` scope).
They are deployed to `Portable\env\t2_map\` and
`OUTPUT_READY\Portable\env\t2_map\`. `SafetyRules.T2MapAgrees()` is fail-open:
missing CSVs return `true` and never block classification.

## Backup location (owner's own copy)

The owner's personal `LocalLearned.json` (2,385,271 bytes, SHA256
`CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086`) is kept
OUTSIDE the repo at:

  `D:\Project\1 More Click\_OWNER_DATA_BACKUP\LocalLearned.json`

and the deployed copy at:

  `D:\Project\1 More Click\_OWNER_DATA_BACKUP\LocalLearned.deployed.json`

Both backups are byte-identical to the tracked template copy in this repo.

## Public-history note

The data was already present in the pushed branch history (commits before
`f6fddac`), so re-tracking changes nothing about exposure. No history rewrite
was performed. This `.git` is shared across three worktrees
(`wt-merge`, `wt-auto-pilot`, `main`).