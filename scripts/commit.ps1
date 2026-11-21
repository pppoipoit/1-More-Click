git commit -m "fix(explorer): lnk_arrow_off via Shell Icons 29 + Blank.ico (reg-import fallback, bitness-safe, consent-gated refresh)" -m "Files: RegistryCatalog.cs (lnk_arrow_off entry: HKLM Shell Icons 29 ExpandString), BackgroundCfgTab.Apply.System.cs (ApplyShortcutArrow + NotifyShellChange + AskExplorerRestartConsent + TryRegImportFallback + Blank.ico deploy), BackgroundCfgTab.Handlers.cs (ComputeLiveIsOnForExport + SysDef/OriDef + _arrowRestartPrompted reset), RegistryHelper.cs (ExpandString support), 1MoreClick.App.csproj (Blank.ico Resource), version.json (unchanged 1.6.15/b102)

- Primary: write HKLM Shell Icons \"29\" = %ProgramData%\1MoreClick\Blank.ico,0 (ExpandString) on ON; delete \"29\" on OFF
- Bitness-safe: Registry64 view on 64-bit OS (no WOW6432Node redirect)
- Fallback: reg import RemoveArrow.reg / RestoreArrow.reg via reg.exe (Sysnative for 32-bit-on-64-bit)
- Read-state: LoadShortcutArrowState reads HKLM Shell Icons \"29\"; old HKCU IsShortcut read removed
- Snapshot compat: legacy \"\" normalizes to blank path; absent → delete
- Refresh: SHChangeNotify + WM_SETTINGCHANGE broadcast after successful apply
- Consent: ModernPopup.Confirm Restart now / Later; kill explorer + Process.Start(\"explorer.exe\") safeguard; no silent kill, no auto-reboot
- Logs: [EXPLORER] Shortcut arrow ON/OFF + [VERIFY] lnk_arrow_off desired/actual
- DeferredQueue: untouched (toggle queues only, writes on APPLY ALL/SysDef/OriDef)
- OS routing: SupportedOS=[\"win10\",\"win11\"] gating; no parallel detection
- Regression: uac_off, actctr_off, WU items untouched (source audit)
- Build: 0 errors / 4 pre-existing CS0414 warnings; smoke OK (Win11 Tier=FULL, no crash.log)
- Version: stays 1.6.15/b102 (no bump per Rule 04)"
