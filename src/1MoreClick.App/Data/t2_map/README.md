# t2_map — owner-local known-safe inventory (NOT shipped)

This folder expects `t2map_*.csv` files (e.g. `t2map_app_YYYYMMDD_HHMM.csv`,
`t2map_full_YYYYMMDD_HHMM.csv`) produced by the owner's local scanning workflow.

These CSVs contain the owner's private app inventory (file paths, buckets, volume
letters) and are **not** part of the public repository. They are intentionally
untracked and gitignored:

  - `src/1MoreClick.App/Data/t2_map/*.csv`
  - `env/t2_map/*.csv`

On a fresh clone this folder will contain only this README. The app's safety
classifier (`SafetyRules.T2MapAgrees`) is fail-open: a missing or empty t2_map
never blocks classification — it simply does not veto any file.

To bootstrap: copy your owner-local `t2map_*.csv` files into
`src/1MoreClick.App/Data\t2_map\` (and/or `env\t2_map\`) before building. They
will be deployed next to the exe at `Portable\env\t2_map\` and
`OUTPUT_READY\Portable\env\t2_map\` by the `PostBuildCopyT2Map` MSBuild target.