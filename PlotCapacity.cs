using System;
using System.Runtime.InteropServices;

namespace Boxroom.RoomSize;

internal static class PlotCapacity
{
    // Budget for the dense RoomBlock grid, its per-tile arrays, and transient JSON data.
    private const ulong EstimatedPeakBytesPerTile = 1024;

    internal static bool TryAssess(int size, int sourceSize, out string warning, out string error) =>
        TryAssess(size, sourceSize, ReadAvailableCommit(), out warning, out error);

    internal static bool TryAssess(int size, int sourceSize, ulong? availableCommit, out string warning, out string error)
    {
        warning = string.Empty;
        error = string.Empty;
        if (size <= 0)
        {
            error = "Enter a positive whole number.";
            return false;
        }

        ulong cells = (ulong)size * (ulong)size;
        // The native edge lookup has four keys per tile and compares them as 32-bit values.
        if (cells > (uint.MaxValue + 1UL) / 4)
        {
            error = $"{size} × {size} exceeds BOXROOM’s 32-bit wall indexes.";
            return false;
        }

        if (availableCommit is ulong commit)
        {
            ulong retainedSide = (ulong)Math.Min(size, Math.Max(0, sourceSize));
            ulong newCells = cells - retainedSide * retainedSide;
            ulong referenceSize = (ulong)IntPtr.Size;
            // Count only array element storage the new grid must allocate, excluding headers.
            ulong minimum = cells * referenceSize + newCells * (12 * referenceSize + 4 * sizeof(int));
            const double gibibyte = 1024d * 1024 * 1024;
            if (minimum > commit)
            {
                error = $"{size} × {size} needs at least {minimum / gibibyte:0.#} GiB for the grid. " +
                    $"Only {commit / gibibyte:0.#} GiB is available.";
                return false;
            }

            ulong estimate = cells * EstimatedPeakBytesPerTile;
            if (estimate > commit)
                warning = $"{size} × {size} may run out of memory or slow down building and saving.";
        }

        if (warning.Length == 0 && size >= RoomLayout.VanillaSize * 2)
            warning = $"{size} × {size} uses more memory and may slow down building and saving.";
        else if (warning.Length == 0 && size <= RoomLayout.VanillaSize / 2)
            warning = $"{size} × {size} is a small plot with limited space to build.";

        return true;
    }

    private static ulong? ReadAvailableCommit()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            if (GlobalMemoryStatusEx(ref status))
                return status.AvailableCommit;
        }
        return null;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        internal uint Length;
        internal uint MemoryLoad;
        internal ulong TotalPhysical;
        internal ulong AvailablePhysical;
        internal ulong TotalCommit;
        internal ulong AvailableCommit;
        internal ulong TotalVirtual;
        internal ulong AvailableVirtual;
        internal ulong AvailableExtendedVirtual;
    }
}
