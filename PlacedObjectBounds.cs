using SteamShelf.Placeables;
using SteamShelf.PlayerTools;
using UnityEngine;

namespace Boxroom.RoomSize;

internal static class PlacedObjectBounds
{
    internal static bool CanShrinkTo(int size, out string message)
    {
        foreach (var tool in Object.FindObjectsByType<FurnitureMoveTool>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tool.IsHoldingProp)
            {
                message = "Put down the furniture you are holding before shrinking the plot.";
                return false;
            }
        }

        foreach (var tag in Object.FindObjectsByType<PlacementTag>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (tag.IsPreview || !tag.PlaceableData || Fits(tag, size))
                continue;

            message = $"{size} × {size} is too small. {tag.PlaceableData.DisplayName} extends past the new edge.";
            return false;
        }

        message = string.Empty;
        return true;
    }

    private static bool Fits(PlacementTag tag, int size)
    {
        foreach (var renderer in tag.GetComponentsInChildren<Renderer>())
        {
            if (renderer.enabled && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer ||
                renderer is SpriteRenderer) && !Fits(renderer.bounds, size))
                return false;
        }

        foreach (var collider in tag.GetComponentsInChildren<Collider>())
        {
            if (collider.enabled && !collider.isTrigger && !Fits(collider.bounds, size))
                return false;
        }

        return true;
    }

    private static bool Fits(Bounds bounds, int size) =>
        RoomLayout.FitsExtents(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z, size);
}
