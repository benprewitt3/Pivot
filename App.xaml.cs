using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Pivot
{
    public partial class App : System.Windows.Application
    {
        private static string LogPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PivotCrash.txt");

        protected override void OnStartup(StartupEventArgs e)
        {
            AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
            {
                try { File.AppendAllText(LogPath, "\n\n[UNHANDLED]\n" + ex.ExceptionObject + "\n"); } catch {}
                System.Windows.MessageBox.Show(ex.ExceptionObject.ToString(), "Pivot UNHANDLED EXCEPTION");
            };

            this.DispatcherUnhandledException += (_, ex) =>
            {
                try { File.AppendAllText(LogPath, "\n\n[DISPATCHER]\n" + ex.Exception + "\n"); } catch {}
                System.Windows.MessageBox.Show(ex.Exception.ToString(), "Pivot DISPATCHER EXCEPTION");
                ex.Handled = true;
            };

            try
            {
                base.OnStartup(e);

                var win = new MainWindow();
                this.MainWindow = win;
                win.Show();

                try { File.AppendAllText(LogPath, "\n\n[STARTED OK] " + DateTime.Now + "\n"); } catch {}
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(LogPath, "\n\n[STARTUP CRASH]\n" + ex + "\n"); } catch {}
                System.Windows.MessageBox.Show(ex.ToString(), "Pivot STARTUP CRASH");
                Shutdown(-1);
            }
        }
    }
}
