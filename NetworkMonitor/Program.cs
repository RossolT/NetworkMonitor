using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace NetworkMonitor
{
    internal static class Program
    {
        private const string MutexName = "NetworkMonitor_SingleInstance_9F1A6C3B";
        private const string ShowWindowEventName = "NetworkMonitor_ShowWindow_9F1A6C3B";

        private const int AsfwAny = -1;

        private static bool showListenerStarted;

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int dwProcessId);

        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using (var mutex = new Mutex(true, MutexName, out bool isNewInstance))
            {
                if (!isNewInstance)
                {
                    // Второй экземпляр не показывает сообщение и не открывает
                    // своё окно, а просит уже запущенный экземпляр выйти из трея.
                    SignalExistingInstance();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Глобальные обработчики: приложение не должно молча закрываться
                // при необработанном исключении в UI-потоке или фоне.
                Application.ThreadException += (s, e) =>
                {
                    System.Diagnostics.Debug.WriteLine($"Необработанное исключение UI: {e.Exception}");
                    MessageBox.Show($"Произошла непредвиденная ошибка:\n{e.Exception.Message}",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };

                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    System.Diagnostics.Debug.WriteLine($"Необработанное исключение: {e.ExceptionObject}");
                };

                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

                using (var showWindowEvent = new EventWaitHandle(
                    false, EventResetMode.AutoReset, ShowWindowEventName))
                {
                    var mainForm = new MainForm();
                    mainForm.HandleCreated += (s, e) =>
                        StartShowWindowListener(mainForm, showWindowEvent);

                    // Окно может создать дескриптор ещё до Application.Run —
                    // тогда событие HandleCreated уже не придёт.
                    if (mainForm.IsHandleCreated)
                        StartShowWindowListener(mainForm, showWindowEvent);

                    try
                    {
                        Application.Run(mainForm);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Критическая ошибка приложения: {ex}");
                        MessageBox.Show($"Критическая ошибка приложения:\n{ex.Message}",
                            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        /// <summary>
        /// Сообщает уже запущенному экземпляру, что нужно показать окно из трея.
        /// </summary>
        private static void SignalExistingInstance()
        {
            // Даём первому экземпляру право вывести своё окно на передний план.
            AllowSetForegroundWindow(AsfwAny);

            for (int attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    using (EventWaitHandle showWindowEvent =
                        EventWaitHandle.OpenExisting(ShowWindowEventName))
                    {
                        showWindowEvent.Set();
                        return;
                    }
                }
                catch (WaitHandleCannotBeOpenedException)
                {
                    // Первый экземпляр ещё создаёт событие — подождём немного.
                    Thread.Sleep(100);
                }
                catch (UnauthorizedAccessException)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Фоновый поток первого экземпляра: ждёт сигнал от повторного запуска
        /// и показывает главное окно.
        /// </summary>
        private static void StartShowWindowListener(MainForm form, EventWaitHandle showWindowEvent)
        {
            if (showListenerStarted)
                return;

            showListenerStarted = true;

            var listener = new Thread(() =>
            {
                while (!form.IsDisposed)
                {
                    try
                    {
                        showWindowEvent.WaitOne();
                    }
                    catch (ObjectDisposedException)
                    {
                        return;
                    }

                    if (form.IsDisposed)
                        return;

                    try
                    {
                        form.BeginInvoke(new Action(form.ShowFromTray));
                    }
                    catch (InvalidOperationException)
                    {
                        return;
                    }
                }
            });

            listener.IsBackground = true;
            listener.Name = "SingleInstanceListener";
            listener.Start();
        }
    }
}
