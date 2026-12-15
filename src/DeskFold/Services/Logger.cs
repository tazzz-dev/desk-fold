using System;
using System.IO;

namespace DeskFold.Services;

public static class Logger
{
    private const long MaxBytes = 1024 * 1024;

    private static readonly object Gate = new();

    public static string LogPath => Path.Combine(LayoutDirectory, "deskfold.log");

    private static string LayoutDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DeskFold");

    public static void Info(string message) => Write("INFO", message);

    public static void Error(Exception exception) => Write("ERROR", exception.ToString());

    public static void Error(string message) => Write("ERROR", message);

    private static void Write(string level, string message)
    {
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(LayoutDirectory);
                var file = new FileInfo(LogPath);
                if (file.Exists && file.Length > MaxBytes)
                {
                    var previous = LogPath + ".old";
                    File.Delete(previous);
                    File.Move(LogPath, previous);
                }

                File.AppendAllText(
                    LogPath,
                    $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
