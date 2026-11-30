using MelonLoader;
using ModsPanel;

[assembly: MelonInfo(typeof(Boxroom.RoomSize.RoomSizeMod), "BOXROOM Room Size", "0.2.6", "MidgetBrony")]
[assembly: MelonGame("NestedLoop", "BOXROOM")]
[assembly: MelonAdditionalDependencies("ModsPanel")]

namespace Boxroom.RoomSize;

public sealed class RoomSizeMod : MelonMod
{
    internal const string Id = "MidgetBrony.Boxroom.RoomSize";

    public override void OnInitializeMelon()
    {
        ModsPanelApi.RegisterSection(Id, "Room Size")
            .Clear()
            .AddButton("resize", "Current room plot", "Resize", ShowResizeMenu);
        LoggerInstance.Msg("Room Size initialized.");
    }

    private static void ShowResizeMenu()
    {
        if (!CurrentRoomResize.TryGetActiveRoom(out var save, out var room))
        {
            ModsUi.ShowToast("Open a local room and wait for it to load before resizing.");
            return;
        }

        int slot = save.CurrentSlot;
        ModMenu menu = ModsUi.CreateMenu(Id, "Resize room plot",
            "Changes the buildable grid and reloads this room. Furniture and room coordinates stay in place.");
        menu.CloseText = "Cancel";
        menu.AddLabel($"Current plot  {room.Size} × {room.Size} tiles");

        foreach (int size in RoomLayout.Presets)
        {
            if (size == room.Size)
                continue;

            menu.AddButton($"{size} × {size} tiles", () => Apply(size, menu),
                size > room.Size ? "Expand plot" : "Shrink plot");
        }

        menu.AddButton("Custom size", () =>
        {
            string input = room.Size.ToString();
            var custom = ModsUi.CreateMenu(Id, "Custom plot size",
                "Enter a positive whole number for the tiles per side.");
            custom.CloseText = "Cancel";
            custom.AddTextInput("Tiles per side", () => input, value => input = value)
                .AddButton("Apply size", () =>
                {
                    if (!RoomLayout.TryParseSize(input, out int size))
                        ModsUi.ShowToast("Enter a positive whole number.");
                    else if (size == room.Size)
                        ModsUi.ShowToast("This plot already has that size.");
                    else
                        Apply(size, custom);
                });
            custom.Show();
        });
        menu.Show();

        void Apply(int size, ModMenu picker)
        {
            if (CurrentRoomResize.TryApply(save, room, slot, size, out string message))
                picker.Close();
            else
                ModsUi.ShowToast(message);
        }
    }
}
