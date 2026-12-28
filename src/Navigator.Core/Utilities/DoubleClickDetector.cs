namespace Navigator.Core.Utilities;

/// <summary>
/// Riconosce il doppio clic dai singoli clic (ora e posizione del messaggio di Windows), con le regole di Windows:
/// due pressioni abbastanza vicine nel tempo e nello spazio; dopo un doppio clic si ricomincia da capo.
/// Non usa ClickCount di WPF, che dipende dallo stato interno del suo dispositivo mouse.
/// </summary>
public sealed class DoubleClickDetector
{
    private bool _hasFirst;
    private int _firstTime;
    private int _firstX;
    private int _firstY;

    /// <summary>Ora (in ms, come nei messaggi di Windows) dell'ultima pressione registrata; null se non ce n'è una.</summary>
    public int? LastTime { get; private set; }

    /// <summary>true se l'ultima pressione registrata ha completato un doppio clic.</summary>
    public bool LastWasDouble { get; private set; }

    /// <summary>Registra una pressione del tasto sinistro; true se completa un doppio clic.</summary>
    public bool RegisterPress(int time, int x, int y, int maxInterval, int maxDistance)
    {
        // Sottrazione senza controllo di overflow: il contatore di Windows torna negativo dopo ~25 giorni di accensione.
        var elapsed = unchecked(time - _firstTime);
        var isDouble = _hasFirst
            && elapsed >= 0 && elapsed <= maxInterval
            && Math.Abs(x - _firstX) <= maxDistance
            && Math.Abs(y - _firstY) <= maxDistance;

        _hasFirst = !isDouble;
        _firstTime = time;
        _firstX = x;
        _firstY = y;
        LastTime = time;
        LastWasDouble = isDouble;
        return isDouble;
    }

    /// <summary>Un altro tasto del mouse interrompe la serie.</summary>
    public void Reset()
    {
        _hasFirst = false;
        LastTime = null;
        LastWasDouble = false;
    }
}
