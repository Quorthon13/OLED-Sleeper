namespace OLED_Sleeper.Infrastructure.Runtime.Interfaces
{
    /// <summary>
    /// Defines the contract for running an action on the UI thread from any thread.
    /// </summary>
    public interface IDispatcher
    {
        /// <summary>
        /// Gets true when the caller is already on the UI thread, false when it is on any other thread.
        /// </summary>
        bool IsOnUiThread { get; }

        /// <summary>
        /// Runs the action on the UI thread and waits for it to finish.
        /// Runs it directly when the caller is already on the UI thread.
        /// </summary>
        /// <param name="action">The action to run.</param>
        void Invoke(Action action);

        /// <summary>
        /// Hands the action to the UI thread and returns without waiting for it to run.
        /// </summary>
        /// <param name="action">The action to run.</param>
        /// <returns>A task that completes once the action has finished.</returns>
        Task InvokeAsync(Action action);

        /// <summary>
        /// Hands the asynchronous action to the UI thread to start after the input already queued there has been
        /// processed. A prompt opened this way cannot be answered by the click that asked for it.
        /// </summary>
        /// <param name="action">The action to run.</param>
        /// <returns>A task that completes once the action's own task has completed.</returns>
        Task InvokeAfterInputAsync(Func<Task> action);
    }
}
