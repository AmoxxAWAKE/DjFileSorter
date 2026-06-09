using System;
using System.Windows;

namespace DjFileSorter.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Ensure DataContext is set to a MainViewModel instance if not provided by App
            if (DataContext is null)
            {
                try
                {
                    var vmType = typeof(DjFileSorter.ViewModels.MainViewModel);
                    if (Activator.CreateInstance(vmType) is DjFileSorter.ViewModels.MainViewModel instance)
                    {
                        DataContext = instance;
                    }
                    else
                    {
                        System.Windows.MessageBox.Show("DataContext konnte nicht automatisch gesetzt werden: MainViewModel hat keinen parameterlosen Konstruktor.", "Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Failed to create MainViewModel via reflection: " + ex.Message);
                }
            }
        }

        private void OnBrowseConfirmClick(object sender, RoutedEventArgs e)
        {
            // Direkt im Code-Behind den Ordnerdialog öffnen (verlässlicher als im ViewModel)
            using var dlg = new System.Windows.Forms.FolderBrowserDialog()
            {
                Description = "Ordner zum Sortieren wählen",
                ShowNewFolderButton = true
            };
            var res = dlg.ShowDialog();
            if (res == System.Windows.Forms.DialogResult.OK)
            {
                var path = dlg.SelectedPath;
                System.Windows.MessageBox.Show("Ausgewählter Ordner:\n" + path, "Ordner gewählt", MessageBoxButton.OK, MessageBoxImage.Information);
                if (DataContext is DjFileSorter.ViewModels.MainViewModel vm)
                {
                    vm.FolderPath = path;
                    // Fallback: direkt die TextBox aktualisieren, falls Binding fehlschlägt
                    try { FolderPathTextBox.Text = path; } catch { }
                }
            }
        }
    }
}
