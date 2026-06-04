using System.Windows;
using Exam.Services;

namespace Exam
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                await DbHelper.InitDbAsync();

                var mainWindow = new MainWindow();
                mainWindow.Show();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}\n\n{ex.StackTrace}");
            }
        }
    }
}