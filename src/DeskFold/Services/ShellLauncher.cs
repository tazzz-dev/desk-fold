using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using DeskFold.Core;

namespace DeskFold.Services;

public sealed class ShellLauncher : IProcessLauncher
{
    public bool TryLaunch(string path)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true,
                WorkingDirectory = Directory.Exists(path)
                    ? path
                    : Path.GetDirectoryName(path) ?? string.Empty
            };

            using var process = Process.Start(startInfo);
            return true;
        }
        catch (Win32Exception exception)
        {
            Logger.Error(exception);
            return false;
        }
        catch (IOException exception)
        {
            Logger.Error(exception);
            return false;
        }
        catch (InvalidOperationException exception)
        {
            Logger.Error(exception);
            return false;
        }
    }
}
