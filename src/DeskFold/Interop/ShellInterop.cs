using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace DeskFold.Interop;

internal static class ShellGuids
{
    public const string FileOperationClsid = "3ad05575-8857-4850-9277-11b85bdb8e09";
    public static readonly Guid ShellItem = new("43826d1e-e718-42ee-bc55-a1e261c37bfe");
    public static readonly Guid ImageFactory = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
}

[Flags]
internal enum FileOperationFlags : uint
{
    None = 0,
    AllowUndo = 0x0040,
    NoConfirmation = 0x0010,
    NoErrorUi = 0x0400,
    Silent = 0x0004,
    NoConfirmMkDir = 0x0200,
    WantNoUi = 0x0600 | 0x0004,
    RecycleOnDelete = 0x00080000
}

internal enum SIIGBF : uint
{
    ResizeToFit = 0x00,
    BiggerSizeOk = 0x01,
    MemoryOnly = 0x02,
    IconOnly = 0x04,
    ThumbnailOnly = 0x08,
    InCacheOnly = 0x10
}

[StructLayout(LayoutKind.Sequential)]
internal struct SIZE
{
    public int Width;
    public int Height;
}

[ComImport]
[Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem
{
    [PreserveSig]
    int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);

    [PreserveSig]
    int GetParent(out IShellItem ppsi);

    [PreserveSig]
    int GetDisplayName(uint sigdnName, out IntPtr ppszName);

    [PreserveSig]
    int GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);

    [PreserveSig]
    int Compare(IShellItem psi, uint hint, out int piOrder);
}

[ComImport]
[Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItemImageFactory
{
    [PreserveSig]
    int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
}

[ComImport]
[Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFileOperationProgressSink
{
}

[ComImport]
[Guid("0d7d1a1f-c5a6-4b3e-8a0a-0f5b0a9a1c11")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IOperationsProgressDialog
{
}

[ComImport]
[Guid("d052d0ba-4b3f-4a1a-9a6b-2b3a1c4d5e6f")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyChangeArray
{
}

[ComImport]
[Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFileOperation
{
    [PreserveSig]
    int Advise(IFileOperationProgressSink pfops, out uint pdwCookie);

    [PreserveSig]
    int Unadvise(uint dwCookie);

    [PreserveSig]
    int SetOperationFlags(FileOperationFlags dwOperationFlags);

    [PreserveSig]
    int SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string pszMessage);

    [PreserveSig]
    int SetProgressDialog(IOperationsProgressDialog popd);

    [PreserveSig]
    int SetProperties(IPropertyChangeArray pproparray);

    [PreserveSig]
    int SetOwnerWindow(uint hwndOwner);

    [PreserveSig]
    int ApplyPropertiesToItem(IShellItem psiItem);

    [PreserveSig]
    int ApplyPropertiesToItems([MarshalAs(UnmanagedType.IUnknown)] object punkItems);

    [PreserveSig]
    int RenameItem(
        IShellItem psiItem,
        [MarshalAs(UnmanagedType.LPWStr)] string? pszNewName,
        IFileOperationProgressSink? pfopsItem);

    [PreserveSig]
    int RenameItems([MarshalAs(UnmanagedType.IUnknown)] object pUnkItems, [MarshalAs(UnmanagedType.LPWStr)] string pszNewName);

    [PreserveSig]
    int MoveItem(
        IShellItem psiItem,
        IShellItem psiDestinationFolder,
        [MarshalAs(UnmanagedType.LPWStr)] string? pszNewName,
        IFileOperationProgressSink? pfopsItem);

    [PreserveSig]
    int MoveItems([MarshalAs(UnmanagedType.IUnknown)] object punkItems, IShellItem psiDestinationFolder);

    [PreserveSig]
    int CopyItem(
        IShellItem psiItem,
        IShellItem psiDestinationFolder,
        [MarshalAs(UnmanagedType.LPWStr)] string? pszCopyName,
        IFileOperationProgressSink? pfopsItem);

    [PreserveSig]
    int CopyItems([MarshalAs(UnmanagedType.IUnknown)] object punkItems, IShellItem psiDestinationFolder);

    [PreserveSig]
    int DeleteItem(IShellItem psiItem, IFileOperationProgressSink? pfopsItem);

    [PreserveSig]
    int DeleteItems([MarshalAs(UnmanagedType.IUnknown)] object punkItems);

    [PreserveSig]
    int NewItem(
        IShellItem psiDestinationFolder,
        uint dwFileAttributes,
        [MarshalAs(UnmanagedType.LPWStr)] string pszName,
        [MarshalAs(UnmanagedType.LPWStr)] string? pszTemplateName,
        IFileOperationProgressSink? pfopsItem);

    [PreserveSig]
    int PerformOperations();

    [PreserveSig]
    int GetAnyOperationsAborted(out bool pfAnyOperationsAborted);
}

internal static class ShellItemFactory
{
    public static IShellItem Create(string path)
    {
        var iid = ShellGuids.ShellItem;
        NativeMethods.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var item);
        return (IShellItem)item;
    }

    public static IShellItemImageFactory? TryCreateImageFactory(string path)
    {
        try
        {
            var iid = ShellGuids.ImageFactory;
            NativeMethods.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var factory);
            return factory as IShellItemImageFactory;
        }
        catch (COMException)
        {
            return null;
        }
        catch (InvalidCastException)
        {
            return null;
        }
    }

    public static IFileOperation CreateFileOperation()
    {
        var type = Type.GetTypeFromCLSID(new Guid(ShellGuids.FileOperationClsid));
        if (type is null)
        {
            throw new InvalidOperationException("IFileOperation tidak tersedia.");
        }

        return (IFileOperation)(Activator.CreateInstance(type)
                                ?? throw new InvalidOperationException("IFileOperation gagal dibuat."));
    }

    public static void Release(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.FinalReleaseComObject(comObject);
        }
    }
}
