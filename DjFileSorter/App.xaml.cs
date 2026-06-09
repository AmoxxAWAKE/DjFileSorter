using System.Windows;

namespace DjFileSorter
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

          
            var logger = new Services.LoggerService();
            var factory = new Services.FileSorterFactory();
            var extractor = new Services.RegexFolderNameExtractor();
            var mover = new Services.SafeFileMover();

            var mainVm = new ViewModels.MainViewModel(factory, extractor, mover, logger);

           
            this.Startup += (s, ev) =>
            {
                if (this.MainWindow == null)
                {
                    
                    foreach (Window w in this.Windows)
                    {
                        if (w.GetType().FullName == "DjFileSorter.Views.MainWindow")
                        {
                            w.DataContext = mainVm;
                            w.Activate();
                            w.Topmost = true;
                            w.Topmost = false;
                        }
                    }
                }
                else
                {
                    this.MainWindow.DataContext = mainVm;
                    this.MainWindow.Activate();
                    this.MainWindow.Topmost = true;
                    this.MainWindow.Topmost = false;
                }
            };
        }
    }
}
