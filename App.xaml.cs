using System.Configuration;
using System.Data;
using System.Windows;
using Registiq.Services;
using Registiq.Localization;
using Registiq.Properties;

namespace Registiq
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Инициализируем локализацию
            InitializeLocalization();
        }

        private void InitializeLocalization()
        {
            try
            {
                // Загружаем язык из настроек
                string savedCulture = Settings.Default.AppCulture;
                if (!string.IsNullOrEmpty(savedCulture))
                {
                    LocalizationManager.Instance.SetCulture(savedCulture);
                }
            }
            catch
            {
                // Если что-то пошло не так, оставляем язык по умолчанию (русский)
            }
        }
    }
}
