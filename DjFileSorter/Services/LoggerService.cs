using System;

namespace DjFileSorter.Services
{
    public class LoggerService : ILogger
    {
        public event Action<string>? InfoLogged;
        public event Action<string>? ErrorLogged;

        public void Info(string message)
        {
            InfoLogged?.Invoke(message);
        }

        public void Error(string message)
        {
            ErrorLogged?.Invoke(message);
        }
    }
}
