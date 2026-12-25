# Data Bootstrap — owner-local files (not tracked in git)

## Overview

The following files hold the owner's private data and are intentionally **not
tracked** in this public repository. They exist on the owner's working machine
and deployed Portable/ folders, but a fresh clone will NOT contain them.

| File | Contents | Why untracked |
|------|----------|---------------|
| `src/1MoreClick.App/Data/LocalLearned.json` | Learned switch DB — 2699 owner entries (file names, paths, app keys, switches, hashes, volume letters, source CSVs) | Owner's personal software inventory; not for public release |
| `src/1MoreClick.App/Data/t2_map/t2map_*.csv` | Owner's t2_map known-safe inventory (file paths, buckets) | Owner's private app inventory |
| `env/t2_map/t2map_*.csv` | Same t2_map CSVs, mirrored deployment location | Owner's private app inventory |

## Fresh-clone bootstrap procedure

1. Clone the repo.
2. `git status --short` will show the untracked data paths as deleted-from-index
   but the files will be absent on disk (fresh clone).
3. Create `src/1MoreClick.App/Data/LocalLearned.json` from the seed template:
   - Copy `src/1MoreClick.App/Data/LocalLearned.seed.json` to
     `src/1MoreClick.App/Data/LocalLearned.json`.
   - The seed contains `{"SchemaVersion": 6, "Entries": []}` — an empty learned DB
     matching the real schema (no owner entries).
4. (Optional) Copy your owner-local `t2map_*.csv` files into
   `src/1MoreClick.App/Data\t2_map\` and/or `env\t2_map\`.
5. Build normally; the MSBuild `PostBuildCopyPortable` / `PostBuildCopyT2Map`
   targets will copy whatever JSON/CSV files exist under `Data\` to both
   `Portable\` and `OUTPUT_READY\Portable\`.

## Runtime behaviour when files are absent

- **LocalLearned.json missing:** `SwitchResolver.LoadLocalLearnedDB()` returns an
  empty `LocalLearnedDB` (no exception). The app treats a missing learned DB as
  empty — all lookups fall through to "none" unless matched by curated DB or
  rules. Write-back (`LearnedDbWriter.AppendEntry`) creates the file on first
  ADD.
- **t2_map CSVs missing:** `SafetyRules.T2MapAgrees()` returns `true` (fail-open).
  A missing or unreadable t2_map never blocks classification.

## Backup location

The owner's real `LocalLearned.json` (2,385,271 bytes, SHA256
`CF60DF97D65CAD6F2DE0371F184428E727B9FF8DD0E7D9C9BE0BBDF7CB026086`) is
backed up OUTSIDE the repo at:

  `D:\Project\1 More Click\_OWNER_DATA_BACKUP\LocalLearned.json`

and the deployed copy at:

  `D:\Project\1 More Click\_OWNER_DATA_BACKUP\LocalLearned.deployed.json`

Both backups are byte-identical to the repo's tracked copy before untracking.

## Public-history caveat

Untracking removes these files from future commits, but it does NOT remove them
from past commits that already exist in the repository history. History rewrite
was deliberately NOT performed because this `.git` is shared across three
worktrees (`wt-merge`, `wt-auto-pilot`, `main`). See `CHANGELOG.md` for the
full verdict and residual options.