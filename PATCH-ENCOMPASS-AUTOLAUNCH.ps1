$target = "C:\Users\benpr\Pivot\Pivot\MainWindow.xaml.cs"
$backup = "$target.bak-" + (Get-Date -Format "yyyyMMdd-HHmmss")

Copy-Item $target $backup -Force
Write-Host "Backup created: $backup"

$content = Get-Content $target -Raw

$old = @"
        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SetEncompassBarVisibility();
        }
"@

$new = @"
        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SetEncompassBarVisibility();

            // Auto-launch Encompass when tab selected
            if (MainTabs.SelectedIndex == 2)
            {
                Encompass_Launch_Click(null, null);
            }
        }
"@

if ($content -notlike "*MainTabs_SelectionChanged*")
{
    Write-Host "ERROR: Method not found." -ForegroundColor Red
    exit 1
}

$content = $content.Replace($old, $new)

Set-Content $target $content -Encoding UTF8

Write-Host "Patch applied successfully." -ForegroundColor Green
