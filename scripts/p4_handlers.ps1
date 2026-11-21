$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Handlers.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# 1. Remove _arrowRestartPrompted = false; from ApplyAll_Click (line ~378)
$content = $content.Replace("_arrowRestartPrompted = false;" + [Environment]::NewLine, "")
Write-Host "Removed _arrowRestartPrompted from ApplyAll_Click"

# 2. Change ApplySystemAction(s.Action, s.State) to capture return value
$old1 = 'try { ApplySystemAction(s.Action, s.State); okList.Add(s.Action); }'
$new1 = 'var arrowMsg = ApplySystemAction(s.Action, s.State);' + [Environment]::NewLine +
                   '                    if (!string.IsNullOrEmpty(arrowMsg)) _applyMessages.Add(arrowMsg);' + [Environment]::NewLine +
                   '                    okList.Add(s.Action);'
if ($content.Contains($old1)) {
    $content = $content.Replace($old1, $new1)
    Write-Host "Changed ApplySystemAction call at line ~507 to capture return value"
} else {
    Write-Host "WARNING: old1 not found"
}

# 3. Change ApplySystemAction(action, true) at line ~659 to capture return value
$old2 = 'try { ApplySystemAction(action, true); reOkList.Add(action); }'
$new2 = 'var arrowMsg2 = ApplySystemAction(action, true);' + [Environment]::NewLine +
                   '                        if (!string.IsNullOrEmpty(arrowMsg2)) _applyMessages.Add(arrowMsg2);' + [Environment]::NewLine +
                   '                        reOkList.Add(action);'
if ($content.Contains($old2)) {
    $content = $content.Replace($old2, $new2)
    Write-Host "Changed ApplySystemAction call at line ~659 to capture return value"
} else {
    Write-Host "WARNING: old2 not found"
}

# 4. Remove _arrowRestartPrompted from SysDef_Click and OriDef_Click
$content = $content.Replace("_arrowRestartPrompted = false;" + [Environment]::NewLine, "")
Write-Host "Removed _arrowRestartPrompted from all locations"

# 5. Add _applyMessages field declaration near the top of the class (after existing fields)
# Find a good location - after _tpEnableSessionPopupShown field
$fieldAnchor = 'private bool _tpEnableSessionPopupShown = false;'
$fieldIdx = $content.IndexOf($fieldAnchor)
if ($fieldIdx -ge 0) {
    $insertPos = $fieldIdx + $fieldAnchor.Length
    $newField = $fieldAnchor + [Environment]::NewLine +
                "        // P4: aggregated post-apply messages from changed toggles" + [Environment]::NewLine +
                "        private readonly List<string> _applyMessages = new();"
    $content = $content.Substring(0, $insertPos) + $newField + $content.Substring($insertPos)
    Write-Host "Added _applyMessages field"
} else {
    Write-Host "WARNING: Could not find field anchor for _applyMessages"
}

# 6. Add aggregated popup call before RenderList() at end of ApplyAll_Click
$renderListCall = 'RenderList();  // Refresh UI to clear pending markers and reflect updated states'
$insertIdx = $content.IndexOf($renderListCall)
if ($insertIdx -ge 0) {
    $aggregatedPopup = @'
// ── P4: aggregated end-of-APPLY popup ─────────────────────────────────────────
            // Collect post-apply requirement messages from ALL toggles that changed.
            // Show ONE consolidated dialog (only if ≥1 message).
            ShowAggregatedApplyNotice();
            ' + [Environment]::NewLine +
            '            ' + $renderListCall
    $content = $content.Substring(0, $insertIdx) + $aggregatedPopup + $content.Substring($insertIdx + $renderListCall.Length)
    Write-Host "Added aggregated popup call before RenderList()"
} else {
    Write-Host "WARNING: Could not find RenderList() call"
}

# 7. Add ShowAggregatedApplyNotice method at end of class (before closing brace)
# Find the last method before closing brace
$lastBraceIdx = $content.LastIndexOf('}')
if ($lastBraceIdx -gt 0) {
    $showAggregatedMethod = @'

        // ── P4: aggregated end-of-APPLY notice ─────────────────────────────────
        // Collects post-apply requirement messages from ALL toggles that actually
        // changed in this APPLY ALL. Shows ONE consolidated dialog (only if ≥1 msg).
        // Consent button restarts Explorer (kill + always relaunch safeguard).
        private void ShowAggregatedApplyNotice()
        {
            if (_applyMessages.Count == 0) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("มีรายการที่เปลี่ยนแปลงแล้ว แต่ยังต้องทำขั้นตอนต่อไปนี้:");
            sb.AppendLine();
            foreach (var msg in _applyMessages)
            {
                sb.AppendLine("• " + msg);
                sb.AppendLine();
            }
            sb.AppendLine("ถ้า soft refresh แล้วยังไม่เปลี่ยน ให้ logoff หรือ restart เครื่อง — รับรองมีผลชัวร์หลัง restart");

            var confirmed = ModernPopup.Confirm(
                Window.GetWindow(this),
                "เปลี่ยนค่าแล้ว แต่ต้องรีเฟรชก่อนนะ!",
                sb.ToString(),
                "Restart Explorer เดี๋ยวนี้",
                "ไว้ทีหลัง (logoff/restart เอง)"
            );

            _applyMessages.Clear();

            if (confirmed)
            {
                RestartExplorerNow();
            }
        }

'@
    $content = $content.Substring(0, $lastBraceIdx) + $showAggregatedMethod + $content.Substring($lastBraceIdx)
    Write-Host "Added ShowAggregatedApplyNotice method"
} else {
    Write-Host "WARNING: Could not find closing brace"
}

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done with Handlers.cs P4 changes"
