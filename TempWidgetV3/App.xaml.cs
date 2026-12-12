using System.Threading;
using System.Windows;

namespace TempWidgetV3
{
    public partial class App : Application
    {
        private const string SingleInstanceMutexName = @"Local\TempWidgetV3_SingleInstance";
        private Mutex? singleInstanceMutex;
        private bool ownsMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Uygulamanın aynı anda yalnızca tek bir örneğinin çalışmasını sağlar.
            singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out ownsMutex);
            if (!ownsMutex)
            {
                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;
                Shutdown();
                return;
            }

            base.OnStartup(e);

            // Tek dosya (PublishSingleFile) yayınında kaynak hatasını önlemek için pencere koddan başlatılır.
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (singleInstanceMutex is not null)
            {
                if (ownsMutex)
                {
                    try
                    {
                        singleInstanceMutex.ReleaseMutex();
                    }
                    catch
                    {
                        // Çıkışta mutex serbest bırakma hatasını yoksay.
                    }
                }

                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;
            }

            base.OnExit(e);
        }
    }
}
