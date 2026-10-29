@echo off
findstr /n "DebugActctrLog" "e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs" > "e:\temp\debug_lines.txt"
type "e:\temp\debug_lines.txt"