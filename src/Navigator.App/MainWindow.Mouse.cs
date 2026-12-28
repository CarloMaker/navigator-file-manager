using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Navigator.Core.Utilities;
using Navigator.Presentation.ViewModels;

namespace Navigator.App;

/// <summary>Doppio clic, tasti Indietro/Avanti del mouse e diario dei clic.</summary>
public partial class MainWindow
{
    /// <summary>Spostamento massimo tra i due clic, in unità indipendenti dal DPI (Windows ne ammette 2 per lato: poco per un mouse veloce).</summary>
    private const double DoubleClickDistance = 6;

    private readonly DoubleClickDetector _clicks = new();
    private readonly InputLog _inputLog = new();
    private IntPtr _handle;
    private long _sideButtonReleasedAt = long.MinValue / 2;

    private void InitializeMouse(IntPtr handle)
    {
        _handle = handle;
        HwndSource.FromHwnd(handle)?.AddHook(AppCommandHook);
        ComponentDispatcher.ThreadFilterMessage += OnThreadMessage;
        Closed += (_, _) => ComponentDispatcher.ThreadFilterMessage -= OnThreadMessage;

        AddHandler(PreviewMouseDownEvent, new MouseButtonEventHandler(OnWindowPreviewMouseDown), handledEventsToo: true);
        AddHandler(PreviewMouseUpEvent, new MouseButtonEventHandler(OnWindowPreviewMouseUp), handledEventsToo: true);
        Activated += (_, _) => _inputLog.Add("finestra attiva");
        Deactivated += (_, _) => _inputLog.Add("finestra non attiva");
    }

    // ---- Doppio clic --------------------------------------------------------------------------

    /// <summary>I clic letti direttamente dai messaggi di Windows, prima che WPF li elabori.</summary>
    private void OnThreadMessage(ref MSG msg, ref bool handled)
    {
        const int WM_LBUTTONDOWN = 0x0201;
        const int WM_LBUTTONDBLCLK = 0x0203;
        const int WM_RBUTTONDOWN = 0x0204;
        const int WM_MBUTTONDOWN = 0x0207;
        const int WM_XBUTTONDOWN = 0x020B;

        if (msg.hwnd != _handle)
        {
            return;
        }

        switch (msg.message)
        {
            case WM_LBUTTONDOWN:
            case WM_LBUTTONDBLCLK:
                var position = unchecked((int)msg.lParam.ToInt64());
                var x = (short)(position & 0xFFFF);
                var y = (short)((position >> 16) & 0xFFFF);
                var distance = (int)Math.Ceiling(DoubleClickDistance * VisualTreeHelper.GetDpi(this).DpiScaleX);
                var isDouble = _clicks.RegisterPress(msg.time, x, y, (int)GetDoubleClickTime(), distance);
                _inputLog.Add($"Windows: clic t={msg.time} pos={x},{y}{(isDouble ? " DOPPIO" : string.Empty)} ritardo={unchecked(Environment.TickCount - msg.time)} ms");
                break;
            case WM_RBUTTONDOWN:
            case WM_MBUTTONDOWN:
            case WM_XBUTTONDOWN:
                _clicks.Reset();
                break;
        }
    }

    /// <summary>
    /// true se questo clic completa un doppio clic. Decide il conteggio fatto sui messaggi di Windows; quello di WPF
    /// serve solo se il messaggio non è passato dal nostro filtro.
    /// </summary>
    private bool IsDoubleClick(MouseButtonEventArgs e) =>
        e.ChangedButton == MouseButton.Left
        && (_clicks.LastTime == e.Timestamp ? _clicks.LastWasDouble : e.ClickCount == 2);

    /// <summary>
    /// Esegue l'apertura appena finita l'elaborazione del clic: avviare un programma dentro l'evento del mouse
    /// fa girare altri messaggi mentre WPF è a metà del clic, con il tasto ancora premuto.
    /// </summary>
    private void AfterClick(string what, Action action)
    {
        _inputLog.Add("apre: " + what);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, action);
    }

    // ---- Tasti laterali del mouse -------------------------------------------------------------

    private void OnWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _inputLog.Add($"WPF: clic t={e.Timestamp} n={e.ClickCount} su {e.OriginalSource?.GetType().Name}"
                + $" cattura={Mouse.Captured?.GetType().Name ?? "-"}{(e.Handled ? " già gestito" : string.Empty)}");
        }
        else if (e.ChangedButton is MouseButton.XButton1 or MouseButton.XButton2)
        {
            NavigateHistory(back: e.ChangedButton == MouseButton.XButton1);
            e.Handled = true;
        }
    }

    private void OnWindowPreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton is MouseButton.XButton1 or MouseButton.XButton2)
        {
            _sideButtonReleasedAt = Environment.TickCount64;
            e.Handled = true;
        }
    }

    /// <summary>
    /// Alcuni mouse e tastiere mandano il comando "Indietro"/"Avanti" invece del tasto. Windows lo genera anche da sé
    /// quando si rilascia un tasto laterale: in quel caso si è già navigato e si ignora.
    /// </summary>
    private IntPtr AppCommandHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_APPCOMMAND = 0x0319;
        const int APPCOMMAND_BROWSER_BACKWARD = 1;
        const int APPCOMMAND_BROWSER_FORWARD = 2;
        if (msg != WM_APPCOMMAND)
        {
            return IntPtr.Zero;
        }

        var command = (int)((lParam.ToInt64() >> 16) & 0x0FFF);
        if (command is not (APPCOMMAND_BROWSER_BACKWARD or APPCOMMAND_BROWSER_FORWARD))
        {
            return IntPtr.Zero;
        }

        if (Environment.TickCount64 - _sideButtonReleasedAt > 100)
        {
            NavigateHistory(back: command == APPCOMMAND_BROWSER_BACKWARD);
        }

        handled = true;
        return 1;
    }

    private void NavigateHistory(bool back)
    {
        _inputLog.Add(back ? "indietro" : "avanti");
        ICommand? command = back ? _vm.SelectedTab?.GoBackCommand : _vm.SelectedTab?.GoForwardCommand;
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }

    // ---- Diario dei clic ------------------------------------------------------------------------

    private void LogTabChange(PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TabViewModel.CurrentPath):
                _inputLog.Add("cartella cambiata");
                break;
            case nameof(TabViewModel.Items):
                _inputLog.Add($"lista aggiornata: {_vm.SelectedTab?.Items.Count} elementi");
                break;
            case nameof(TabViewModel.ErrorMessage) when _vm.SelectedTab?.ErrorMessage is not null:
                _inputLog.Add("messaggio di errore mostrato");
                break;
        }
    }

    /// <summary>Ctrl+Maiusc+F12: scrive il diario dei clic nella cartella dei dati e lo apre.</summary>
    private void SaveInputLog()
    {
        try
        {
            _shell.Open(_inputLog.Save(_vm.DataDirectory));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Navigator", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();
}
