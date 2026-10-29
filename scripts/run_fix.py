import sys
sys.path.insert(0, r'e:\Project\1 More Click\1 More Click v0.5\scripts')

# Read the file
with open(r'e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs', 'r', encoding='utf-8-sig') as f:
    content = f.read()

# 1. Replace ApplyActctrToggle method
old_applyactctr = '''        private void ApplyActctrToggle(CfgItemVm item, bool turnOn)
        {
            try
            {
                DebugActctrLog("--- ApplyActctrToggle START ---");
                DebugActctrLog($"Requested state: {(turnOn ? \"ON/enabled\" : \"OFF/disabled\")}");

                // Use ActionCenterManager to write to HKLM\\Action Center\\Checks
                OneMoreClick.Models.ActionCenterManager.ExecuteToggleAction(turnOn);

                item.IsOn = turnOn;
                Log($">> OK: Action Center checkboxes updated (" + (turnOn ? "ON" : "OFF") + ")");
                DebugActctrLog($"Action Center updated: " + (turnOn ? "ON" : "OFF"));

                DebugActctrLog("--- ApplyActctrToggle END ---");
            }
            catch (Exception ex)
            {
                Log($"[APPLY] actctr_off: EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                DebugActctrLog($"StackTrace: {ex.StackTrace}");
                item.IsOn = !turnOne;
            }
        }'''