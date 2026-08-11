Architecture — 1MoreClick

> Last Updated: 2026-08-03

## Overview

WPF UI (MainWindow.xaml)
 └── TabControl (5 tabs)
 ├── StartupTab
 ├── UtilitiesTab
 ├── LocationsTab
 ├── BackgroundCfgTab  ← writes Registry directly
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