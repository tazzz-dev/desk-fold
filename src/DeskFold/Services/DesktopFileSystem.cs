using System;
using System.Collections.Generic;
using System.IO;
using DeskFold.Core;

namespace DeskFold.Services;

public sealed class DesktopFileSystem : IFileSystem
{
    public bool DirectoryExists(string path) => !string.IsNullOrWhiteSpace(path) && Directory.Exists(path);

    public bool FileExists(string path) => !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public string? TryReadAllText(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void WriteAllText(string path, string content) => File.WriteAllText(path, content);

    public void MoveFile(string source, string destination) => File.Move(source, destination, overwrite: true);

    public void RenameFile(string source, string destination) => File.Move(source, destination);

    public void ReplaceFile(string source, string destination) => File.Replace(source, destination, null);

    public void DeleteFile(string path) => File.Delete(path);

    public IReadOnlyList<RawEntry> EnumerateEntries(string path)
    {
        var entries = new List<RawEntry>();

        foreach (var directory in Directory.EnumerateDirectories(path))
        {
            entries.Add(new RawEntry(Path.GetFileName(directory), EntryKind.Folder));
        }

        foreach (var file in Directory.EnumerateFiles(path))
        {
            var info = new FileInfo(file);
            var link = info.Attributes.HasFlag(FileAttributes.ReparsePoint)
                       || string.Equals(info.Extension, ".lnk", StringComparison.OrdinalIgnoreCase);
            entries.Add(new RawEntry(info.Name, link ? EntryKind.Link : EntryKind.File));
        }

        return entries;
    }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.Now;
}
