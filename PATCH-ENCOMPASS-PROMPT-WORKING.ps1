$path = "C:\Users\benpr\Pivot\Pivot\MainWindow.xaml.cs"
$code = Get-Content $path -Raw

# Remove any previous bad version of method
$code = $code -replace '(?s)private async void EnsureEncompassPromptAndEmbed\(.*?\}\s*\}', ''

$method = @"
    private async void EnsureEncompassPromptAndEmbed()
    {
        if (_hostPanel == null)
            return;

        if (_embeddedHwnd != IntPtr.Zero)
        {
            ResizeEmbedded();
            ForceKeyboardToEncompass();
            return;
        }

        var proc = Process.GetProcessesByName(""Encompass"").FirstOrDefault();

        if (proc != null && !proc.HasExited)
        {
            var result = MessageBox.Show(
                ""Encompass is already running. Move it into Pivot?"",
                ""Pivot"",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;
        }
        else
        {
            var result = MessageBox.Show(
                ""Encompass is not running. Launch it inside Pivot?"",
                ""Pivot"",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                Process.Start(_cfg.EncompassLauncherPath);
            }
            catch
            {
                MessageBox.Show(""Failed to launch Encompass."", ""Pivot"");
                return;
            }
        }

        var sw = Stopwatch.StartNew();
        IntPtr stableHwnd = IntPtr.Zero;
        int stableHits = 0;

        while (sw.Elapsed < TimeSpan.FromSeconds(75))
        {
            await Task.Delay(500);

            proc = Process.GetProcessesByName(""Encompass"").FirstOrDefault();
            if (proc == null || proc.HasExited)
            {
                stableHwnd = IntPtr.Zero;
                stableHits = 0;
                continue;
            }

            IntPtr hwnd = proc.MainWindowHandle;
            if (hwnd == IntPtr.Zero)
            {
                stableHwnd = IntPtr.Zero;
                stableHits = 0;
                continue;
            }

            if (hwnd == stableHwnd)
                stableHits++;
            else
            {
                stableHwnd = hwnd;
                stableHits = 1;
            }

            if (stableHits >= 6)
                break;
        }

        if (stableHwnd == IntPtr.Zero)
            return;

        _embeddedHwnd = stableHwnd;
        NativeMethods.SetParent(_embeddedHwnd, _hostPanel.Handle);
        ResizeEmbedded();
        ForceKeyboardToEncompass();
    }
"@

# Insert method before final }
$lastBrace = $code.LastIndexOf('}')
$code = $code.Substring(0, $lastBrace) + "`r`n" + $method + "`r`n}"


# Replace tab selection handler
$code = $code -replace `
'private void MainTabs_SelectionChanged\(object sender, SelectionChangedEventArgs e\)\s*\{[^\}]*\}', `
'private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
{
    SetEncompassBarVisibility();

    if (MainTabs.SelectedIndex == 2)
    {
        EnsureEncompassPromptAndEmbed();
    }
}'

Set-Content $path $code -Encoding UTF8
Write-Host "ENCOMPASS PROMPT PATCH APPLIED"
