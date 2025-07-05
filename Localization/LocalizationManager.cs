using System;
using System.Globalization;
using System.Windows;

namespace Registiq.Localization
{
    public class LocalizationManager
    {
        private static LocalizationManager _instance;
        public static LocalizationManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new LocalizationManager();
                return _instance;
            }
        }
        public event EventHandler CultureChanged;

        private LocalizationManager() 
        {
            LoadDefaultCulture();
        }

        private void LoadDefaultCulture()
        {
            try
            {
                var app = Application.Current;
                var resources = app.Resources;
                var mergedDictionaries = resources.MergedDictionaries;

                for (int i = mergedDictionaries.Count - 1; i >= 0; i--)
                {
                    if (mergedDictionaries[i].Source?.ToString().Contains("Strings.") == true)
                    {
                        mergedDictionaries.RemoveAt(i);
                    }
                }

                var defaultResources = new ResourceDictionary
                {
                    Source = new Uri("/Resources/Strings.ru-RU.xaml", UriKind.Relative)
                };
                mergedDictionaries.Add(defaultResources);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("LoadError"), ex.Message), GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void SetCulture(string cultureName)
        {
            try
            {
                var culture = new CultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;

                var app = Application.Current;
                var resources = app.Resources;
                var mergedDictionaries = resources.MergedDictionaries;

                for (int i = mergedDictionaries.Count - 1; i >= 0; i--)
                {
                    if (mergedDictionaries[i].Source?.ToString().Contains("Strings.") == true)
                    {
                        mergedDictionaries.RemoveAt(i);
                    }
                }

                var newResources = new ResourceDictionary
                {
                    Source = new Uri($"/Resources/Strings.{cultureName}.xaml", UriKind.Relative)
                };
                mergedDictionaries.Add(newResources);

                CultureChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    string.Format(GetString("LanguageChangeError"), ex.Message),
                    GetString("Error"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        public string GetString(string key)
        {
            return Application.Current.Resources[key] as string ?? key;
        }
    }
} 