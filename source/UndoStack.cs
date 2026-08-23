namespace OutreachTracker;

/// Ponistavanje. Cuva zadnjih Max koraka: opis + akcija koja vraca staro stanje.
/// Nema veze sa prozorom, pa se moze testirati zasebno.
public class UndoStack
{
    public const int Max = 30;

    private readonly List<(string Label, Action Restore)> _items = new();

    public int Count => _items.Count;
    public bool Any => _items.Count > 0;

    public void Push(string label, Action restore)
    {
        _items.Add((label, restore));
        if (_items.Count > Max) _items.RemoveRange(0, _items.Count - Max);
    }

    /// Vraca zadnji korak i skida ga, ili null ako nema sta da se ponisti.
    public (string Label, Action Restore)? Pop()
    {
        if (_items.Count == 0) return null;
        var it = _items[^1];
        _items.RemoveAt(_items.Count - 1);
        return it;
    }

    public void Clear() => _items.Clear();
}
