using System;
using System.Windows.Input;

namespace DjFileSorter.Commands
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object?>? _executeWithParam;
        private readonly Action? _execute;
        private readonly Predicate<object?>? _canExecuteWithParam;
        private readonly Func<bool>? _canExecute;

        // Constructor for parameterless Action
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        // Constructor for Action with parameter
        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            _executeWithParam = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecuteWithParam = canExecute;
        }

        public bool CanExecute(object? parameter)
        {
            if (_canExecuteWithParam != null) return _canExecuteWithParam(parameter);
            if (_canExecute != null) return _canExecute();
            return true;
        }

        public void Execute(object? parameter)
        {
            if (_executeWithParam != null)
            {
                _executeWithParam(parameter);
                return;
            }
            _execute?.Invoke();
        }

        // Initialize event with an empty delegate to avoid nullability issues
        public event EventHandler? CanExecuteChanged = delegate { };

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
