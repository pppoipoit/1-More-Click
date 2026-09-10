@echo off
cd /d "e:\Project\1 More Click\1 More Click v0.5"

git add CHANGELOG.md TODO.md version.json Portable\version.json OUTPUT_READY\Portable\version.json Portable\1MoreClick.exe OUTPUT_READY\Portable\1MoreClick.exe src\1MoreClick.App\Resources\Styles.xaml src\1MoreClick.App\Views\StartupTab.xaml src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs

git commit -m "UI: halve shadow intensity app-wide (T-SHADOW)" -m "Files: src/1MoreClick.App/Resources/Styles.xaml, src/1MoreClick.App/Views/StartupTab.xaml, src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs, version.json (b67 x3), CHANGELOG.md, TODO.md, Portable/1MoreClick.exe, OUTPUT_READY/Portable/1MoreClick.exe" -m "Reason: visual only — halved 9 DropShadowEffect Opacity values (0.5->0.25, 1->0.5, 0.8->0.4, 0.9->0.45, 0.3->0.15). BlurRadius/ShadowDepth/Direction/Color unchanged. No logic/colors/layout/theme changes." -m "Test: dotnet Release 0 errors / 4 pre-existing CS0414. Smoke test pending UAC elevation."

echo.
echo ===COMMIT DONE===
git log -1 --oneline --stat | head -20