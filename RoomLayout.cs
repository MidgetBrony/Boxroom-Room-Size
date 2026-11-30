using System;
using System.Globalization;
using SteamShelf.Rooms;
using SteamShelf.Save;

namespace Boxroom.RoomSize;

internal static class RoomLayout
{
    internal const int VanillaSize = 32;
    internal static readonly int[] Presets = { 24, VanillaSize, 48, 64 };

    internal static bool TryParseSize(string text, out int size) =>
        int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out size) && size > 0;

    internal static bool IsSupported(RoomBlock[,] grid) =>
        grid != null && grid.GetLength(0) > 0 &&
        grid.GetLength(0) == grid.GetLength(1);

    internal static bool TryBuild(RoomBlock[,] original, int size, int offset, out RoomBlock[,] resized, out string reason)
    {
        resized = null;
        if (!CanFitTiles(original, size, offset, out reason))
            return false;

        int oldSize = original?.GetLength(0) ?? 0;

        try
        {
            var next = new RoomBlock[size, size];
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    int sourceX = x - offset;
                    int sourceZ = z - offset;
                    next[x, z] = Contains(sourceX, oldSize) && Contains(sourceZ, oldSize)
                        ? original[sourceX, sourceZ] ?? new RoomBlock()
                        : new RoomBlock();
                }
            }
            resized = next;
            return true;
        }
        catch (OutOfMemoryException)
        {
            reason = $"BOXROOM could not allocate the {size} × {size} grid in memory.";
            return false;
        }
        catch (OverflowException)
        {
            reason = $"The runtime cannot represent a {size} × {size} grid.";
            return false;
        }
    }

    internal static bool CanFitTiles(RoomBlock[,] original, int size, int offset, out string reason)
    {
        int oldSize = original?.GetLength(0) ?? 0;
        for (int x = 0; x < oldSize; x++)
        {
            for (int z = 0; z < oldSize; z++)
            {
                if ((!Contains(x + offset, size) || !Contains(z + offset, size)) && HasSavedContent(original[x, z]))
                {
                    string content = original[x, z].RoomID != 0 ? "a built tile" : "a surface customization";
                    reason = $"{size} × {size} is too small. It would cut off {content} at ({x}, {z}).";
                    return false;
                }
            }
        }

        reason = string.Empty;
        return true;
    }

    internal static bool Fits(RoomStateSave state, int size, int offset, out string reason)
    {
        string prefix = $"{size} × {size} is too small. ";
        if (!FitsPosition(state.PlayerPosition, size, offset))
        {
            reason = prefix + "The player's position would be outside the plot.";
            return false;
        }

        if (state.PlacedObjects != null)
            foreach (var item in state.PlacedObjects)
                if (item != null && !FitsPosition(item.Position, size, offset))
                {
                    reason = prefix + "A placed object would be outside the plot.";
                    return false;
                }

        if (state.Doors != null)
            foreach (var door in state.Doors)
                if (door != null && (!Contains(door.Position.x + offset, size) || !Contains(door.Position.y + offset, size)))
                {
                    reason = prefix + "A door would be outside the plot.";
                    return false;
                }

        if (state.Windows != null)
            foreach (var window in state.Windows)
                if (window != null && (!Contains(window.Position.x + offset, size) || !Contains(window.Position.y + offset, size)))
                {
                    reason = prefix + "A window would be outside the plot.";
                    return false;
                }

        reason = string.Empty;
        return true;
    }

    private static bool HasSavedContent(RoomBlock tile) =>
        tile != null && (tile.RoomID != 0 ||
            !string.IsNullOrEmpty(tile.FloorMaterialID) ||
            !string.IsNullOrEmpty(tile.CeilingMaterialID) ||
            !string.IsNullOrEmpty(tile.SkirtingID) ||
            (tile.EdgeMaterialIDs != null && Array.Exists(tile.EdgeMaterialIDs, material => !string.IsNullOrEmpty(material))));

    private static bool Contains(int index, int size) => index >= 0 && index < size;

    internal static bool FitsExtents(float minX, float minZ, float maxX, float maxZ, int size) =>
        minX >= -.5f && minZ >= -.5f && maxX <= size - .5f && maxZ <= size - .5f;

    private static bool FitsPosition(Vec3Serializable position, int size, int offset) =>
        position.x + offset >= -.5f && position.x + offset < size - .5f &&
        position.z + offset >= -.5f && position.z + offset < size - .5f;
}
