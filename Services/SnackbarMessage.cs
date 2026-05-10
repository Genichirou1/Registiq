using System;

namespace Registiq.Services
{
    public enum SnackbarType
    {
        Information,
        Success,
        Warning,
        Error
    }

    public sealed class SnackbarMessage
    {
        public SnackbarMessage(string message, string title, SnackbarType type, TimeSpan duration)
        {
            Message = message;
            Title = title;
            Type = type;
            Duration = duration;
        }

        public string Message { get; }

        public string Title { get; }

        public SnackbarType Type { get; }

        public TimeSpan Duration { get; }
    }
}
