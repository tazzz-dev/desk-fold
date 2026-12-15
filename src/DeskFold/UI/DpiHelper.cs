using System;
using System.Drawing;
using DeskFold.Interop;

namespace DeskFold.UI;

internal static class DpiHelper
{
    public static double GetScale(Rectangle bounds)
    {
        try
        {
            var point = new NativeMethods.POINT { X = bounds.X + 1, Y = bounds.Y + 1 };
            var monitor = NativeMethods.MonitorFromPoint(point, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero
                && NativeMethods.GetDpiForMonitor(monitor, NativeMethods.MDT_EFFECTIVE_DPI, out var dpiX, out _) == 0
                && dpiX > 0)
            {
                return dpiX / 96.0;
            }
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }

        return 1.0;
    }
}
