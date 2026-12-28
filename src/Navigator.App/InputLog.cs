using System.Globalization;
using System.IO;

namespace Navigator.App;

/// <summary>
/// Diario in memoria degli ultimi clic e di quello che hanno provocato, per capire un doppio clic che non apre.
/// Non viene scritto su disco finché non si preme Ctrl+Maiusc+F12; non contiene nomi di file o cartelle.
/// </summary>
internal sealed class InputLog
{
    private const int MaxLines = 600;
    private readonly Queue<string> _lines = new();

    public void Add(string text)
    {
        if (_lines.Count >= MaxLines)
        {
            _lines.Dequeue();
        }

        _lines.Enqueue(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + text);
    }

    public string Save(string folder)
    {
        var path = Path.Combine(folder, "input.log");
        File.WriteAllLines(path, _lines);
        return path;
    }
}
