using DeskFold.Core;

namespace DeskFold.Core.Tests;

internal sealed class FakeFileSystem : IFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _directories = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<RawEntry>> _listings = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _denied = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Journal { get; } = new();

    public IReadOnlyDictionary<string, string> Files => _files;

    public void AddDirectory(string path, params RawEntry[] entries)
    {
        _directories.Add(path);
        _listings[path] = entries.ToList();
    }

    public void SetEntries(string path, params RawEntry[] entries)
    {
        _listings[path] = entries.ToList();
    }

    public void AddFile(string path, string content)
    {
        _files[path] = content;
    }

    public void Deny(string path)
    {
        _denied.Add(path);
    }

    public bool DirectoryExists(string path) => _directories.Contains(path);

    public bool FileExists(string path) => _files.ContainsKey(path);

    public void CreateDirectory(string path)
    {
        _directories.Add(path);
    }

    public string? TryReadAllText(string path) => _files.TryGetValue(path, out var content) ? content : null;

    public void WriteAllText(string path, string content)
    {
        _files[path] = content;
        Journal.Add($"write {path}");
    }

    public void MoveFile(string source, string destination)
    {
        if (!_files.Remove(source, out var content))
        {
            throw new FileNotFoundException("missing source", source);
        }

        _files[destination] = content;
        Journal.Add($"move {source} -> {destination}");
    }

    public void RenameFile(string source, string destination)
    {
        if (_files.ContainsKey(destination))
        {
            throw new IOException("destination exists");
        }

        MoveFile(source, destination);
    }

    public void ReplaceFile(string source, string destination)
    {
        if (!_files.ContainsKey(destination))
        {
            throw new FileNotFoundException("missing destination", destination);
        }

        MoveFile(source, destination);
    }

    public void DeleteFile(string path)
    {
        _files.Remove(path);
        Journal.Add($"delete {path}");
    }

    public IReadOnlyList<RawEntry> EnumerateEntries(string path)
    {
        if (_denied.Contains(path))
        {
            throw new UnauthorizedAccessException(path);
        }

        if (!_directories.Contains(path))
        {
            throw new DirectoryNotFoundException(path);
        }

        return _listings.TryGetValue(path, out var entries) ? entries : Array.Empty<RawEntry>();
    }
}

internal sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset now)
    {
        Now = now;
    }

    public DateTimeOffset Now { get; set; }
}
