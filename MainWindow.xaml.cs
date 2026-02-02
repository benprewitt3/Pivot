using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WF = System.Windows.Forms;

namespace Pivot
{
    public partial class MainWindow : Window
    {
        private readonly string _appDir;
        private readonly string _cfgPath;
        private ShellConfig _cfg = new();

        private WF.Panel? _hostPanel;
        private IntPtr _embeddedHwnd = IntPtr.Zero;

        private bool _chatOpen = false;
        private bool _chatInitialized = false;
        private bool _railCollapsed = false;

        public MainWindow()
        {
            InitializeComponent();

            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            _appDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Pivot"
            );
            Directory.CreateDirectory(_appDir);

            _cfgPath = Path.Combine(_appDir, "config.json");
            LoadOrCreateConfig();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _ = SetupAlphansoIsolationAsync();
            _hostPanel = new WF.Panel
            {
                Dock = WF.DockStyle.Fill,
                BackColor = System.Drawing.Color.White,
                TabStop = true
            };

            EncompassHost.Child = _hostPanel;
            _hostPanel.Resize += (_, __) => ResizeEmbedded();
            _hostPanel.MouseDown += (_, __) => ForceKeyboardToEncompass();
            _hostPanel.GotFocus += (_, __) => ForceKeyboardToEncompass();

            SetActiveNav(NavHomeBtn);
            try { MainTabs.SelectedIndex = 0; } catch { }

            SetEncompassBarVisibility();
            SetChatOpen(false);
        }

        private void SetActiveNav(ToggleButton active)
        {
            try
            {
                NavHomeBtn.IsChecked = false;
                NavMyDayBtn.IsChecked = false;
                NavEncBtn.IsChecked = false;
                NavTEBtn.IsChecked = false;
                NavSNBtn.IsChecked = false;
                NavOutBtn.IsChecked = false;
                NavRCBtn.IsChecked = false;
                active.IsChecked = true;
            }
            catch { }
        }

        private void Nav_Home_Click(object s, RoutedEventArgs e) { SetActiveNav(NavHomeBtn); MainTabs.SelectedIndex = 0; }
        private void Nav_MyDay_Click(object s, RoutedEventArgs e) { SetActiveNav(NavMyDayBtn); MainTabs.SelectedIndex = 1; }
        private void Nav_Encompass_Click(object s, RoutedEventArgs e) { SetActiveNav(NavEncBtn); MainTabs.SelectedIndex = 2; }
        private void Nav_TE_Click(object s, RoutedEventArgs e) { SetActiveNav(NavTEBtn); MainTabs.SelectedIndex = 3; }
        private void Nav_SN_Click(object s, RoutedEventArgs e) { SetActiveNav(NavSNBtn); MainTabs.SelectedIndex = 4; }
        private void Nav_Outlook_Click(object s, RoutedEventArgs e) { SetActiveNav(NavOutBtn); MainTabs.SelectedIndex = 5; }
        private void Nav_RC_Click(object s, RoutedEventArgs e) { SetActiveNav(NavRCBtn); MainTabs.SelectedIndex = 6; }

        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SetEncompassBarVisibility();
        }

        private void SetEncompassBarVisibility()
        {
            try
            {
                EncompassTopBar.Visibility = (MainTabs.SelectedIndex == 2) ? Visibility.Visible : Visibility.Collapsed;
            }
            catch { }
        }

        private void ChatToggle_Click(object sender, RoutedEventArgs e)
        {
            SetChatOpen(!_chatOpen);
        }

        private async void SetChatOpen(bool open)
        {
            _chatOpen = open;

            try
            {
                if (open)
                {
                    ChatCol.Width = new GridLength(_cfg.ChatWidth > 0 ? _cfg.ChatWidth : 380);
                    ChatDrawer.Visibility = Visibility.Visible;
                    ChatPeek.Visibility = Visibility.Collapsed;

                    if (!_chatInitialized)
                    {
                        ChatView.Source = new Uri(_cfg.ChatUrl);ChatView.CoreWebView2InitializationCompleted += async (_,__) => { ChatView.CoreWebView2.DOMContentLoaded += async (_,__) => { await ChatView.ExecuteScriptAsync("var obs=new MutationObserver(function(){var m=document.querySelector(\"#alphanso-modal\");if(m){document.body.innerHTML=\"\";document.body.appendChild(m);m.style.position=\"fixed\";m.style.inset=\"0\";m.style.width=\"100vw\";m.style.height=\"100vh\";document.documentElement.style.overflow=\"hidden\";document.body.style.overflow=\"hidden\";obs.disconnect();}});obs.observe(document.documentElement,{childList:true,subtree:true});"); }; };ChatView.NavigationCompleted += async (_,__) => { await ChatView.ExecuteScriptAsync(@"var obs=new MutationObserver(function(){var m=document.querySelector('#alphanso-modal');if(m){document.body.innerHTML='';document.body.appendChild(m);m.style.position='fixed';m.style.inset='0';m.style.width='100vw';m.style.height='100vh';document.documentElement.style.overflow='hidden';document.body.style.overflow='hidden';obs.disconnect();}});obs.observe(document.body,{childList:true,subtree:true});"); };
                        _chatInitialized = true;
                    }
                }
                else
                {
                    ChatDrawer.Visibility = Visibility.Collapsed;
                    ChatPeek.Visibility = Visibility.Visible;
                    ChatCol.Width = new GridLength(72);
                }
            }
            catch { }
        }

        private void LoadOrCreateConfig()
        {
            try
            {
                if (File.Exists(_cfgPath))
                {
                    var json = File.ReadAllText(_cfgPath);
                    var cfg = JsonSerializer.Deserialize<ShellConfig>(json);
                    if (cfg != null) _cfg = cfg;
                }
                else SaveConfig();
            }
            catch { _cfg = new ShellConfig(); SaveConfig(); }
        }

        private void SaveConfig()
        {
            var json = JsonSerializer.Serialize(_cfg, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_cfgPath, json);
        }

        private async void Encompass_Launch_Click(object sender, RoutedEventArgs e)
        {
            if (_hostPanel == null) return;

            if (_embeddedHwnd != IntPtr.Zero)
            {
                ResizeEmbedded();
                ForceKeyboardToEncompass();
                return;
            }

            try { Process.Start(_cfg.EncompassLauncherPath); }
            catch { System.Windows.MessageBox.Show("Failed to launch Encompass.", "Pivot"); return; }

            var sw = Stopwatch.StartNew();
            IntPtr hwnd = IntPtr.Zero;

            while (sw.Elapsed < TimeSpan.FromSeconds(60))
            {
                await Task.Delay(500);
                var proc = Process.GetProcessesByName("Encompass").FirstOrDefault();
                if (proc == null || proc.HasExited) continue;
                hwnd = proc.MainWindowHandle;
                if (hwnd != IntPtr.Zero) break;
            }

            if (hwnd == IntPtr.Zero)
            {
                System.Windows.MessageBox.Show("Could not find Encompass window.", "Pivot");
                return;
            }

            _embeddedHwnd = hwnd;
            NativeMethods.SetParent(_embeddedHwnd, _hostPanel.Handle);
            ResizeEmbedded();
            ForceKeyboardToEncompass();
        }

        private void ResizeEmbedded()
        {
            if (_embeddedHwnd == IntPtr.Zero || _hostPanel == null) return;
            NativeMethods.MoveWindow(_embeddedHwnd, 0, 0, _hostPanel.Width, _hostPanel.Height, true);
        }

        private void ForceKeyboardToEncompass()
        {
            if (_embeddedHwnd == IntPtr.Zero || _hostPanel == null) return;
            try
            {
                EncompassHost.Focus();
                _hostPanel.Focus();

                uint targetThread = NativeMethods.GetWindowThreadProcessId(_embeddedHwnd, out _);
                uint thisThread = NativeMethods.GetCurrentThreadId();

                if (targetThread != 0)
                    NativeMethods.AttachThreadInput(thisThread, targetThread, true);

                NativeMethods.ShowWindow(_embeddedHwnd, NativeMethods.SW_RESTORE);
                NativeMethods.SetForegroundWindow(_embeddedHwnd);
                NativeMethods.SetActiveWindow(_embeddedHwnd);
                NativeMethods.SetFocus(_embeddedHwnd);

                if (targetThread != 0)
                    NativeMethods.AttachThreadInput(thisThread, targetThread, false);
            }
            catch { }
        }
    
        private bool _alphansoIsoInstalled = false;

        private async System.Threading.Tasks.Task SetupAlphansoIsolationAsync()
        {
            try
            {
                if (_alphansoIsoInstalled) return;
                _alphansoIsoInstalled = true;

                if (ChatView == null) return;

                try { await ChatView.EnsureCoreWebView2Async(); } catch { }

                async System.Threading.Tasks.Task Inject()
                {
                    try
                    {
                        string js = @"
(function(){
  function apply(){
    try{
      var m=document.querySelector('#alphanso-modal');
      if(!m) return;

      var style=document.getElementById('pivot-alphanso-style');
      if(!style){
        style=document.createElement('style');
        style.id='pivot-alphanso-style';
        document.head.appendChild(style);
      }

      style.textContent =
        'html,body{overflow:hidden !important;background:transparent !important;}' +
        'body > :not(#alphanso-modal){display:none !important;}' +
        '#alphanso-modal{display:block !important;position:fixed !important;inset:0 !important;width:100vw !important;height:100vh !important;margin:0 !important;max-width:none !important;max-height:none !important;border-radius:0 !important;}' ;

      if(m.parentElement!==document.body){
        document.body.appendChild(m);
      }
    }catch(e){}
  }

  apply();
  new MutationObserver(apply).observe(document.documentElement,{childList:true,subtree:true});
  setInterval(apply,1000);
})();
";
                        await ChatView.ExecuteScriptAsync(js);
                    }
                    catch { }
                }

                try
                {
                    ChatView.NavigationCompleted += async (_, __) =>
                    {
                        try { await System.Threading.Tasks.Task.Delay(350); } catch { }
                        await Inject();
                    };
                }
                catch { }

                for (int k = 0; k < 8; k++)
                {
                    await Inject();
                    try { await System.Threading.Tasks.Task.Delay(300); } catch { }
                }
            }
            catch { }
        }
}
}





