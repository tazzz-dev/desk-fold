using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using DeskFold.Core;
using DeskFold.Interop;

namespace DeskFold.Services;

public sealed class ShellFileOperations : IShellOps
{
    private const FileOperationFlags TransferFlags =
        FileOperationFlags.AllowUndo | FileOperationFlags.NoConfirmMkDir;

    private const FileOperationFlags DeleteFlags =
        FileOperationFlags.AllowUndo
        | FileOperationFlags.RecycleOnDelete
        | FileOperationFlags.NoConfirmation
        | FileOperationFlags.NoErrorUi
        | FileOperationFlags.Silent;

    public void Move(IReadOnlyList<string> sources, string destinationDirectory) =>
        Transfer(sources, destinationDirectory, move: true);

    public void Copy(IReadOnlyList<string> sources, string destinationDirectory) =>
        Transfer(sources, destinationDirectory, move: false);

    public void DeleteToRecycleBin(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        var operation = ShellItemFactory.CreateFileOperation();
        try
        {
            ThrowIfFailed(operation.SetOperationFlags(DeleteFlags));
            foreach (var path in paths)
            {
                var item = ShellItemFactory.Create(path);
                try
                {
                    ThrowIfFailed(operation.DeleteItem(item, null));
                }
                finally
                {
                    ShellItemFactory.Release(item);
                }
            }

            ThrowIfFailed(operation.PerformOperations());
        }
        finally
        {
            ShellItemFactory.Release(operation);
        }
    }

    private static void Transfer(IReadOnlyList<string> sources, string destinationDirectory, bool move)
    {
        if (sources.Count == 0)
        {
            return;
        }

        var operation = ShellItemFactory.CreateFileOperation();
        IShellItem? destination = null;
        try
        {
            ThrowIfFailed(operation.SetOperationFlags(TransferFlags));
            destination = ShellItemFactory.Create(destinationDirectory);

            foreach (var source in sources)
            {
                var item = ShellItemFactory.Create(source);
                try
                {
                    var result = move
                        ? operation.MoveItem(item, destination, null, null)
                        : operation.CopyItem(item, destination, null, null);
                    ThrowIfFailed(result);
                }
                finally
                {
                    ShellItemFactory.Release(item);
                }
            }

            ThrowIfFailed(operation.PerformOperations());
        }
        finally
        {
            ShellItemFactory.Release(destination);
            ShellItemFactory.Release(operation);
        }
    }

    private static void ThrowIfFailed(int hresult)
    {
        if (hresult < 0)
        {
            Marshal.ThrowExceptionForHR(hresult);
        }
    }
}
