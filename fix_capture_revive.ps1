$content = [IO.File]::ReadAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs')
# Fix the missing closing braces in CaptureReviveSpecs
$old = @"
                    UseAclBypass = IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == \"security\"

        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
"@
$new = @"
                    UseAclBypass = IsWuServiceItem(item) || item.RequiresAclBypass || item.Category == \"security\"
                });
            }
            return specs;
        }

        private void LoadActctrState(CfgItemVm item, Dictionary<string, object> snapshotSeed)
"@
if ($content.Contains($old)) {
    $content = $content.Replace($old, $new)
    [IO.File]::WriteAllText('src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', $content, [System.Text.Encoding]::UTF8)
    Write-Host "Fixed missing braces in CaptureReviveSpecs"
} else {
    Write-Host "Pattern not found"
}