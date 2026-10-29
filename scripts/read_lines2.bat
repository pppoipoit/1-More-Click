@echo off
findstr /n "ApplyActctrToggle DebugActctrLog GRP4 BLOCKED Requested" "e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs" > "e:\temp\debug_lines2.txt"
type "e:\temp\debug_lines2.txt"