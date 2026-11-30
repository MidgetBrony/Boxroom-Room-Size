using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using ModsPanel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SteamShelf;
using SteamShelf.Save;
using UnityEngine.SceneManagement;

namespace Boxroom.RoomSize;

internal static class CurrentRoomResize
{
    private static readonly FieldInfo GridField = AccessTools.Field(typeof(RoomDataManager), "grid");

    internal static bool TryGetActiveRoom(out SaveManager save, out RoomDataManager room)
    {
        bool hasSave = SaveManager.HasInstance(out save);
        bool hasRoom = RoomDataManager.HasInstance(out room);
        return hasSave && hasRoom && save.CurrentSlot >= 0 && save.RoomState != null &&
            !save.RoomState.IsLoadedFromMod && SceneManager.GetActiveScene().name == "Main" &&
            !room.IsSpawningRoom && RoomLayout.IsSupported(room.Grid) && room.Size == room.Grid.GetLength(0);
    }

    internal static bool TryApply(SaveManager save, RoomDataManager room, int slot, int size, out string message)
    {
        message = "This room is no longer available.";
        if (GridField == null || !TryGetActiveRoom(out var activeSave, out var activeRoom) ||
            activeSave != save || activeRoom != room || save.CurrentSlot != slot || size == room.Size)
            return false;

        if (!PlotCapacity.TryAssess(size, room.Size, out string warning, out message))
            return false;

        if (size < room.Size && !PlacedObjectBounds.CanShrinkTo(size, out message))
            return false;

        if (!RoomLayout.TryBuild(room.Grid, size, offset: 0, out var layout, out message))
            return false;

        RoomStateSave state = save.RoomState;
        try
        {
            save.SaveAllData();
            if (size < room.Size && !RoomLayout.Fits(state, size, offset: 0, out message))
                return false;

            string path = state.GetFilePath();
            string snapshot = File.ReadAllText(path);
            if (!string.Equals(snapshot, JsonConvert.SerializeObject(state), StringComparison.Ordinal))
                throw new IOException("BOXROOM did not write the current room snapshot.");

            var document = JObject.Parse(snapshot);
            document[nameof(RoomStateSave.RoomLayout)] = JToken.FromObject(layout);
            string suffix = Guid.NewGuid().ToString("N");
            string backup = path + ".before-room-resize-" + suffix + ".bak";
            string temporary = path + ".room-resize-" + suffix + ".tmp";
            try
            {
                File.WriteAllText(temporary, document.ToString(Formatting.None));
                File.Replace(temporary, path, backup);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }

            // Keep autosaves coherent while the old scene fades out.
            GridField.SetValue(room, layout);
            room.Size = size;
            state.RoomLayout = layout;
            MelonLogger.Msg($"[Room Size] Resized Slot_{slot} to {size} × {size}. Backup: {backup}");
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"[Room Size] Slot_{slot} resize failed: {ex}");
            message = "The plot could not be resized. See the MelonLoader log for details.";
            return false;
        }

        if (!string.IsNullOrEmpty(warning))
            ModsUi.ShowToast(warning, 10f);
        SceneLoader.LoadMainScene();
        message = string.Empty;
        return true;
    }
}
