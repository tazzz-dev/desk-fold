namespace DeskFold.Core;

public static class OrderResolver
{
    public static IReadOnlyList<ListingEntry> Apply(IReadOnlyList<string> order, IReadOnlyList<ListingEntry> entries)
    {
        var rank = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < order.Count; i++)
        {
            var name = order[i];
            if (string.IsNullOrWhiteSpace(name) || rank.ContainsKey(name))
            {
                continue;
            }

            rank[name] = i;
        }

        var ordered = new List<ListingEntry>(entries.Count);
        var rest = new List<ListingEntry>();
        foreach (var entry in entries)
        {
            if (rank.ContainsKey(entry.Name))
            {
                ordered.Add(entry);
            }
            else
            {
                rest.Add(entry);
            }
        }

        if (ordered.Count > 1)
        {
            ordered.Sort((left, right) => rank[left.Name].CompareTo(rank[right.Name]));
        }

        rest.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        ordered.AddRange(rest);
        return ordered;
    }

    public static List<string> Prune(IReadOnlyList<string> order, IEnumerable<string> existingNames)
    {
        var onDisk = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in existingNames)
        {
            onDisk[name] = name;
        }

        var result = new List<string>(order.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in order)
        {
            if (string.IsNullOrWhiteSpace(name) || !onDisk.TryGetValue(name, out var actual))
            {
                continue;
            }

            if (!seen.Add(actual))
            {
                continue;
            }

            result.Add(actual);
        }

        return result;
    }

    public static List<string> Reorder(IReadOnlyList<string> currentOrder, IReadOnlyList<ListingEntry> visible, string movedName, int targetIndex)
    {
        var names = new List<string>(visible.Count);
        foreach (var entry in visible)
        {
            names.Add(entry.Name);
        }

        var from = names.FindIndex(name => string.Equals(name, movedName, StringComparison.OrdinalIgnoreCase));
        if (from < 0)
        {
            return new List<string>(currentOrder);
        }

        var clamped = Math.Clamp(targetIndex, 0, names.Count - 1);
        if (from == clamped)
        {
            return new List<string>(currentOrder);
        }

        var moved = names[from];
        names.RemoveAt(from);
        names.Insert(clamped, moved);

        var known = new HashSet<string>(currentOrder, StringComparer.OrdinalIgnoreCase);
        var result = new List<string>(names.Count + currentOrder.Count);
        foreach (var name in names)
        {
            if (known.Contains(name))
            {
                result.Add(name);
            }
        }

        foreach (var name in currentOrder)
        {
            if (!result.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(name);
            }
        }

        return result;
    }
}
