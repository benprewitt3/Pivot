$path = "C:\Users\benpr\Pivot\Pivot\MainWindow.xaml.cs"
$code = Get-Content $path -Raw

# Remove the previously injected broken method (if present)
$code = $code -replace '(?s)private async void EnsureEncompassPromptAndEmbed\(\).*?ForceKeyboardToEncompass\(\);\s*}', ''

Set-Content $path $code -Encoding UTF8
Write-Host "BROKEN METHOD REMOVED"
