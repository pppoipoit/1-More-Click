import sys

# Read the file
with open('e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.xaml.cs', 'r', encoding='utf-8') as f:
    content = f.read()

# Find ApplySecurityMaintenanceToggle
idx = content.find('private void ApplySecurityMaintenanceToggle')
print('Index:', idx)

if idx >= 0:
    # Find the end of the method (next method starts with "private void " or "private bool ")
    next_method = content.find('\n        private ', idx + 1)
    if next_method < 0:
        next_method = len(content)
    method = content[idx:next_method]
    print('Method length:', len(method))
    print('First 200 chars:')
    print(method[:200])
else:
    print('Not found')