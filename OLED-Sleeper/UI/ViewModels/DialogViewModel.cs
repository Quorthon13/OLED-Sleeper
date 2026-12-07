using OLED_Sleeper.UI.Commands;
using System.Windows.Input;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// Base ViewModel for a dialog shown over the settings window.
    /// </summary>
    public abstract class DialogViewModel : ViewModelBase
    {
        /// <summary>
        /// Gets the dialog's heading.
        /// </summary>
        public abstract string Heading { get; }

        /// <summary>
        /// Gets the text below the heading.
        /// </summary>
        public abstract string Message { get; }

        /// <summary>
        /// Command to close the dialog without choosing anything.
        /// </summary>
        public ICommand CancelCommand { get; }

        protected DialogViewModel()
        {
            CancelCommand = new RelayCommand(Cancel);
        }

        /// <summary>
        /// Closes the dialog without choosing anything. Does nothing once it has a result.
        /// </summary>
        public abstract void Cancel();
    }

    /// <summary>
    /// Base ViewModel for a dialog that gives a result.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="cancelResult">The result of cancelling the dialog.</param>
    public abstract class DialogViewModel<TResult>(TResult cancelResult) : DialogViewModel
    {
        /// <summary>
        /// Completed with the result. The button that gives the result finishes its click before anything acts on it.
        /// </summary>
        private readonly TaskCompletionSource<TResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Gets a task that completes with the first result given.
        /// </summary>
        public Task<TResult> Result => _result.Task;

        /// <inheritdoc />
        public override void Cancel() => CloseWith(cancelResult);

        /// <summary>
        /// Closes the dialog. Does nothing once it has a result.
        /// </summary>
        /// <param name="result">The result to give.</param>
        protected void CloseWith(TResult result) => _result.TrySetResult(result);
    }
}
