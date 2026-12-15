namespace DeskFold.Core;

public interface IFileSystem
{
    bool DirectoryExists(string path);

    bool FileExists(string path);

    void CreateDirectory(string path);

    string? TryReadAllText(string path);

    void WriteAllText(string path, string content);

    void MoveFile(string source, string destination);

    void RenameFile(string source, string destination);

    void ReplaceFile(string source, string destination);

    void DeleteFile(string path);

    IReadOnlyList<RawEntry> EnumerateEntries(string path);
}

public interface IShellOps
{
    void Move(IReadOnlyList<string> sources, string destinationDirectory);

    void Copy(IReadOnlyList<string> sources, string destinationDirectory);

    void DeleteToRecycleBin(IReadOnlyList<string> paths);
}

public interface IProcessLauncher
{
    bool TryLaunch(string path);
}

public interface IClock
{
    DateTimeOffset Now { get; }
}
