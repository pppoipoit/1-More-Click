Architecture — 1MoreClick

> Last Updated: 2026-08-03

## Overview

WPF UI (MainWindow.xaml)
 └── TabControl (5 tabs)
 ├── StartupTab
 ├── UtilitiesTab
 ├── LocationsTab
 ├── BackgroundCfgTab  ← DeferredQueue (toggle → pending queue; writes on Apply All)
 └── ForegroundTab     ← uses OneMoreClick.Core.dll
 ↓
 OneMoreClick.Core (library)

## Project 1: 1MoreClick.App

Main WPF application.

- Views/ → 5 tab files (.xaml + .cs)
- Core/ → App-level helper classes
- Models/ → Data classes
- Converters/ → WPF value converters
- Resources/ → Themes, styles

## Project 2: OneMoreClick.Core

Auto-installer library (separate .dll).

| File               | Function                                       |
| ------------------ | ---------------------------------------------- |
| InstallerQueue.cs  | Queue installer, 10min timeout per item        |
| GroupDetector.cs   | Classify Phase1 / Phase2_Skip / Phase2_Special |
| ProcessLauncher.cs | Run installer as Admin (runas)                 |
| UiAutomation.cs    | Click Agree→Next→Install→Finish automatically  |
| SpecialHandlers.cs | Handle bundleware removal                      |
| VerifyInstall.cs   | Confirm install via Registry                   |
| Logger.cs          | Log + export .txt                              |

## snapshot.json Schema

State file for BackgroundCfgTab — saved on every toggle.
Keys: show_hidden, show_ext, show_sysfiles, uac_off, actctr_off,
sys_protect, no_remote, best_appear, no_autoreboot, no_logevent,
autoplay_off, wu_never, wu_store_off, wu_ci_off, wu_driver_off,
wu_msprod_off, defender_off, tamper_off, smartscreen_off, enc_off

Values: 0 | 1 | null (null = not yet applied)

## UI — Canonical Scrollbar Spec

Canonical scrollbar spec = puzzle tab style: faded (semi-transparent) thumb, always visible on overflow, never hidden.
- Style name: `CustomScrollViewer` (middle list) / `TerminalBox` (log panel, BasedOn `CustomScrollViewer`) + `CustomScrollBar` thumb (base Opacity 0.5, hover 0.7, drag 0.9) — `src/1MoreClick.App/Resources/Styles.xaml`.
- UtilitiesTab (`i_am_groot`) uses the IDENTICAL `CustomScrollViewer` + explicit `VerticalScrollBarVisibility="Auto"` so the 15th card (`Microsoft System Info` / msinfo32) is reachable by scrolling; thumb is `ComputedVerticalScrollBarVisibility`-bound faded, not hide-until-hover.

## Pending Features (Backlog)

The following features are approved but BLOCKED by current critical bugs in Tab 4
(Bug 1c `actctr_off`, Bug 2 WU category items). No C# code has been written yet.

- **F1 — Enable Group Policy Editor (gpedit.msc) for Windows Home**
  - Target: Tab 4 (BackgroundCfgTab) — new DeferredQueue toggle
  - Mechanism: Same Queue/Apply path as `uac_off` (per `07_deferred_queue.md`)
  - Tech: DISM/PowerShell installs `GroupPolicy-ClientTools`; Warning Popup required
  - Blocker: Bug 1c + Bug 2 must be resolved first

- **F2 — Launch Microsoft System Info (msinfo32)**
  - Target: Tab 2 (UtilitiesTab) — new standard UtilityItem
  - Tech: `Process.Start("msinfo32.exe")`
  - Blocker: Project convention — no new features while Tab 4 bugs active

Last Updated: 2026-09-17