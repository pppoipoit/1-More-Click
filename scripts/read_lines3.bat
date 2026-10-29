@echo off
for /f "tokens=1* delims=:" %%a in ('findstr /n "^" "e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs"') do (
    if %%a geq 3010 if %%a leq 3040 echo %%a: %%b
) > "e:\temp\lines3010_3040.txt"
type "e:\temp\lines3010_3040.txt"