using System;
using System.Windows;

namespace Registiq.Services
{
    public static class SnackbarService
    {
        public static event EventHandler<SnackbarMessage> Requested;

        public static void Show(
            string message,
            string title = "",
            SnackbarType type = SnackbarType.Information,
            TimeSpan? duration = null)
        {
            if (Application.Current?.Dispatcher == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            var snackbarMessage = new SnackbarMessage(
                message,
                title,
                type,
                duration ?? TimeSpan.FromSeconds(3));

            if (Application.Current.Dispatcher.CheckAccess())
            {
                Requested?.Invoke(null, snackbarMessage);
                return;
            }

            Application.Current.Dispatcher.Invoke(() => Requested?.Invoke(null, snackbarMessage));
        }

        public static void ShowSuccess(string message, string title = "")
        {
            Show(message, title, SnackbarType.Success);
        }

        public static void ShowInfo(string message, string title = "")
        {
            Show(message, title, SnackbarType.Information);
        }

        public static void ShowWarning(string message, string title = "")
        {
            Show(message, title, SnackbarType.Warning);
        }

        public static void ShowError(string message, string title = "")
        {
            Show(message, title, SnackbarType.Error, TimeSpan.FromSeconds(4));
        }
    }
}
