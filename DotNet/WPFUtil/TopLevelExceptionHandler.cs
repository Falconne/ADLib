using ADLib.Logging;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace WPFUtil;

public delegate void ExceptionHandler(Exception exception);

public static class TopLevelExceptionHandler
{
    /// <summary>
    ///     Invoked before the error dialog is shown. Returning true skips the dialog (e.g. when the app is
    ///     being driven by automation and a modal dialog would block it). The app exits either way.
    /// </summary>
    public static Func<Exception, bool>? ErrorHandler { get; set; }

    public static ExceptionHandler Attach()
    {
        AppDomain.CurrentDomain.UnhandledException += HandleGlobalException;
        Application.Current.DispatcherUnhandledException += HandleMainThreadException;
        TaskScheduler.UnobservedTaskException += HandleUnobservedTaskException;

        return ShowError;
    }

    public static void ShowError(Exception e)
    {
        GenLog.Error($"Unhandled Exception ({e.GetType()}): {e}");
        if (e.StackTrace != null)
        {
            GenLog.Error(e.StackTrace);
        }

        if (!InvokeErrorHandler(e))
        {
            MessageBox.Show(
                $"{e.Message}",
                $"Unhandled Exception ({e.GetType()})",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        Environment.Exit(1);
    }

    private static bool InvokeErrorHandler(Exception e)
    {
        try
        {
            return ErrorHandler?.Invoke(e) ?? false;
        }
        catch (Exception handlerException)
        {
            GenLog.Error($"Error handler failed: {handlerException}");
            return false;
        }
    }

    private static void HandleUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        var innerException = e.Exception.InnerException;
        ShowError(innerException ?? e.Exception);
    }

    private static void HandleMainThreadException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ShowError(e.Exception);
    }

    private static void HandleGlobalException(object sender, UnhandledExceptionEventArgs args)
    {
        ShowError((Exception)args.ExceptionObject);
    }
}