namespace DeskFold.Core;

public static class DirectoryListing
{
    public const int PreviewCount = 4;

    public static ListingResult Read(IFileSystem fileSystem, string path)
    {
        try
        {
            var raw = fileSystem.EnumerateEntries(path);
            var entries = new List<ListingEntry>(raw.Count);
            foreach (var entry in raw)
            {
                entries.Add(new ListingEntry(entry.Name, entry.Kind));
            }

            return new ListingResult(entries, false);
        }
        catch (UnauthorizedAccessException)
        {
            return ListingResult.Denied;
        }
        catch (DirectoryNotFoundException)
        {
            return ListingResult.Denied;
        }
        catch (IOException)
        {
            return ListingResult.Denied;
        }
    }

    public static ListingResult ReadOrdered(IFileSystem fileSystem, string path, IReadOnlyList<string> order)
    {
        var result = Read(fileSystem, path);
        return result.AccessDenied ? result : new ListingResult(OrderResolver.Apply(order, result.Entries), false);
    }

    public static PreviewSelection SelectPreview(IReadOnlyList<ListingEntry> ordered)
    {
        var take = Math.Min(PreviewCount, ordered.Count);
        var items = new List<ListingEntry>(take);
        for (var i = 0; i < take; i++)
        {
            items.Add(ordered[i]);
        }

        return new PreviewSelection(items, Math.Max(0, ordered.Count - PreviewCount));
    }
}
