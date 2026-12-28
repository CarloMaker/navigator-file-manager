namespace Navigator.Core.Utilities;

/// <summary>Programma da avviare con i suoi argomenti.</summary>
public sealed record TerminalLaunch(string FileName, IReadOnlyList<string> Arguments);

/// <summary>Terminali da provare, in ordine di preferenza, per aprire un prompt in una cartella.</summary>
public static class TerminalCommand
{
    /// <summary>
    /// Terminale Windows riceve la cartella come argomento, perché altrimenti userebbe quella del profilo;
    /// PowerShell e il prompt dei comandi partono dalla cartella di lavoro del processo.
    /// </summary>
    public static IReadOnlyList<TerminalLaunch> GetCandidates(string folder) =>
    [
        // Per wt il punto e virgola separa i comandi: in un percorso va preceduto da una barra rovesciata.
        new("wt.exe", ["-d", PathHelper.Normalize(folder).Replace(";", @"\;")]),
        new("powershell.exe", []),
        new("cmd.exe", []),
    ];
}
