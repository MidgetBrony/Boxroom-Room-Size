using System.Collections;
using HarmonyLib;
using MelonLoader;
using ModsPanel;
using SteamShelf.Rooms;
using SteamShelf.Save;
using SteamShelf.UI;
using UnityEngine;

namespace Boxroom.RoomSize;

[HarmonyPatch(typeof(RoomsContainer), nameof(RoomsContainer.OnNewSlotClicked))]
internal static class OpenNewRoom
{
    private static bool Prefix()
    {
        if (!SaveManager.HasInstance() || !MenuManager.HasInstance(out var menus))
            return true;

        // The current scene still belongs to the old slot until Create is accepted.
        menus.OpenMenu("NameSlot");
        return false;
    }
}

[HarmonyPatch(typeof(Menu_NameSlot), nameof(Menu_NameSlot.OnCreateButtonClicked))]
internal static class RoomCreation
{
    private const float WarningDisplaySeconds = 1.5f;
    private const float TypingPauseSeconds = .35f;
    private const string InvalidSizeMessage = "Enter a positive whole number BOXROOM can represent.";

    private static bool Prefix(Menu_NameSlot __instance)
    {
        if (!SaveManager.HasInstance(out var save) || save.RoomState == null)
            return true;

        var selection = NewRoomSizeField.GetSelection(__instance);
        if (selection.Submitted || selection.PendingCreation != null)
            return false;

        int size = RoomLayout.VanillaSize;
        if (selection.Input && !RoomLayout.TryParseSize(selection.Input.text, out size))
        {
            ModsUi.ShowToast(InvalidSizeMessage);
            return false;
        }

        RoomStateSave resizedTemplate = null;
        if (size != RoomLayout.VanillaSize)
        {
            resizedTemplate = new RoomStateSave();
            resizedTemplate.InitializeDefault();
            if (!PlotCapacity.TryAssess(size, resizedTemplate.RoomLayout?.GetLength(0) ?? 0, out string warning, out string reason))
            {
                ModsUi.ShowToast(reason);
                return false;
            }

            string notice = GetCreationWarning(resizedTemplate, size, warning);
            if (notice.Length != 0 && selection.WarnedSize != size)
            {
                ModsUi.ShowToast(notice, 10f);
                selection.PendingCreation = __instance.StartCoroutine(
                    ContinueAfterWarning(__instance, selection, save.CurrentSlot, size));
                return false;
            }

            selection.WarnedSize = 0;
            if (!TryPrepareTemplate(resizedTemplate, size, out reason))
            {
                ModsUi.ShowToast(reason);
                return false;
            }
        }

        int slot = save.GetNextAvailableSlot();
        save.SetSlot(slot);
        selection.Submitted = true;
        if (resizedTemplate != null)
        {
            var state = save.RoomState;
            state.RoomLayout = resizedTemplate.RoomLayout;
            state.PlayerPosition = resizedTemplate.PlayerPosition;
            state.Doors = resizedTemplate.Doors;
            state.Windows = resizedTemplate.Windows;
            state.PlacedObjects = resizedTemplate.PlacedObjects;
        }
        save.RoomState.Save();
        MelonLogger.Msg($"[Room Size] Created Slot_{slot} with a {size} × {size} plot.");
        return true;
    }

    internal static void OnSizeChanged(Menu_NameSlot menu, string value)
    {
        var selection = NewRoomSizeField.GetSelection(menu);
        selection.WarnedSize = 0;
        if (selection.PendingCreation != null)
        {
            menu.StopCoroutine(selection.PendingCreation);
            selection.PendingCreation = null;
        }
        if (selection.Preview != null)
        {
            menu.StopCoroutine(selection.Preview);
            selection.Preview = null;
        }

        if (!selection.Submitted && menu.isActiveAndEnabled && !string.IsNullOrWhiteSpace(value) && value.Trim() != "-")
            selection.Preview = menu.StartCoroutine(PreviewSize(menu, selection, value));
    }

    private static IEnumerator PreviewSize(Menu_NameSlot menu, NewRoomSizeField.Selection selection, string value)
    {
        yield return new WaitForSecondsRealtime(TypingPauseSeconds);
        selection.Preview = null;
        if (selection.Submitted || selection.PendingCreation != null ||
            !MenuManager.HasInstance(out var menus) || menus.CurrentMenu != menu ||
            !SaveManager.HasInstance())
            yield break;

        if (!RoomLayout.TryParseSize(value, out int size))
        {
            ModsUi.ShowToast(InvalidSizeMessage);
            yield break;
        }
        if (size == RoomLayout.VanillaSize)
            yield break;

        var template = new RoomStateSave();
        template.InitializeDefault();
        if (!PlotCapacity.TryAssess(size, template.RoomLayout?.GetLength(0) ?? 0, out string warning, out string reason))
        {
            ModsUi.ShowToast(reason);
            yield break;
        }

        string notice = GetCreationWarning(template, size, warning);
        if (notice.Length != 0)
        {
            ModsUi.ShowToast(notice);
            selection.WarnedSize = size;
        }
    }

    private static IEnumerator ContinueAfterWarning(Menu_NameSlot menu, NewRoomSizeField.Selection selection, int slot, int size)
    {
        yield return new WaitForSecondsRealtime(WarningDisplaySeconds);
        selection.PendingCreation = null;
        if (!menu || !MenuManager.HasInstance(out var menus) || menus.CurrentMenu != menu ||
            !SaveManager.HasInstance(out var save) || save.CurrentSlot != slot ||
            !selection.Input || !RoomLayout.TryParseSize(selection.Input.text, out int currentSize) || currentSize != size)
            yield break;

        selection.WarnedSize = size;
        menu.OnCreateButtonClicked();
    }

    internal static string GetCreationWarning(RoomStateSave state, int size, string sizeWarning)
    {
        if (!RoomLayout.IsSupported(state.RoomLayout) || size >= state.RoomLayout.GetLength(0))
            return sizeWarning;

        int offset = (size - state.RoomLayout.GetLength(0)) / 2;
        return RoomLayout.Fits(state, size, offset, out _) && RoomLayout.CanFitTiles(state.RoomLayout, size, offset, out _)
            ? sizeWarning
            : EmptyRoomWarning(size);
    }

    internal static bool TryPrepareTemplate(RoomStateSave state, int size, out string reason)
    {
        if (TryCenterTemplate(state, size, out reason))
            return true;

        if (!RoomLayout.IsSupported(state.RoomLayout) || size >= state.RoomLayout.GetLength(0))
            return false;

        // A tiny plot can still be a usable room without the starter furnishings.
        if (!RoomLayout.TryBuild(null, size, 0, out var empty, out reason))
            return false;

        foreach (RoomBlock tile in empty)
            tile.RoomID = 1;

        state.RoomLayout = empty;
        float spawn = (size - 1) * .5f;
        state.PlayerPosition = new Vec3Serializable(spawn, 1.1f, spawn);
        state.Doors.Clear();
        state.Windows.Clear();
        state.PlacedObjects.Clear();
        reason = EmptyRoomWarning(size);
        return true;
    }

    private static string EmptyRoomWarning(int size) =>
        $"{size} × {size} cannot fit the starter layout. This size will use an empty room.";

    internal static bool TryCenterTemplate(RoomStateSave state, int size, out string reason)
    {
        reason = "The starter room layout is unavailable.";
        if (!RoomLayout.IsSupported(state.RoomLayout))
            return false;

        int offset = (size - state.RoomLayout.GetLength(0)) / 2;
        if (!RoomLayout.Fits(state, size, offset, out reason) ||
            !RoomLayout.TryBuild(state.RoomLayout, size, offset, out var layout, out reason))
            return false;

        state.RoomLayout = layout;
        state.PlayerPosition = Move(state.PlayerPosition, offset);
        var shift = new Vector2Int(offset, offset);
        foreach (var door in state.Doors)
            door.Position += shift;
        foreach (var window in state.Windows)
            window.Position += shift;
        foreach (var item in state.PlacedObjects)
            item.Position = Move(item.Position, offset);
        return true;
    }

    private static Vec3Serializable Move(Vec3Serializable position, int offset) =>
        new Vec3Serializable(position.x + offset, position.y, position.z + offset);
}

[HarmonyPatch(typeof(RoomDataManager), "InitializeGrid")]
internal static class RoomGridInitialization
{
    private static void Prefix(RoomDataManager __instance, SteamShelf.Rooms.RoomBlock[,] savedLayout)
    {
        if (RoomLayout.IsSupported(savedLayout) && savedLayout.GetLength(0) != __instance.Size)
        {
            __instance.Size = savedLayout.GetLength(0);
            MelonLogger.Msg($"[Room Size] Loaded a {__instance.Size} × {__instance.Size} plot.");
        }
    }
}
