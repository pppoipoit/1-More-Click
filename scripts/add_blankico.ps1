$path = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/BackgroundCfgTab.Apply.System.cs'
$content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# Find InitializeComponent() in the constructor and add Blank.ico deploy after it
$marker = '            InitializeComponent();' + [char]10 + '            _actionCenterHandler = new ActionCenterHandler(msg => Log(msg), msg => DebugActctrLog(msg));'
$markerIdx = $content.IndexOf($marker)
if ($markerIdx -lt 0) { Write-Host "ERROR: constructor marker not found"; exit 1 }

$blankicoCode = @'
            InitializeComponent();

            // ── Deploy Blank.ico to %ProgramData%\1MoreClick\Blank.ico ─────────────
            // Stable runtime path for Shell Icons "29" value. Never reference repo/assets path.
            try
            {
                var programDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "1MoreClick");
                Directory.CreateDirectory(programDataDir);
                var blankIcoDest = Path.Combine(programDataDir, "Blank.ico");
                if (!File.Exists(blankIcoDest))
                {
                    var uri = new Uri("pack://application:,,,/assets/icon/Blank.ico");
                    var info = Application.GetResourceStream(uri);
                    if (info != null && info.Stream != null)
                    {
                        using (var fs = new FileStream(blankIcoDest, FileMode.Create, FileAccess.Write))
                            info.Stream.CopyTo(fs);
                        Log("[BOOT] Deployed Blank.ico to " + blankIcoDest);
                    }
                    else
                    {
                        Log("[BOOT] WARNING: Blank.ico resource not found; shortcut arrow OFF may not work.");
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[BOOT] Blank.ico deploy failed: " + ex.Message);
            }

            _actionCenterHandler = new ActionCenterHandler(msg => Log(msg), msg => DebugActctrLog(msg));
'@

$content = $content.Substring(0, $markerIdx) + $blankicoCode + $content.Substring($markerIdx + $marker.Length)

[System.IO.File]::WriteAllText($path, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done adding Blank.ico deploy"
