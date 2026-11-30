using System.Runtime.CompilerServices;
using HarmonyLib;
using MelonLoader;
using SteamShelf.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Boxroom.RoomSize;

[HarmonyPatch(typeof(Menu), nameof(Menu.Show))]
internal static class NewRoomSizeField
{
    private static readonly ConditionalWeakTable<Menu_NameSlot, Selection> Selections = new();
    private static readonly AccessTools.FieldRef<Menu_NameSlot, TMP_InputField> NameInput =
        AccessTools.FieldRefAccess<Menu_NameSlot, TMP_InputField>("nameInputField");

    internal sealed class Selection
    {
        internal TMP_InputField Input { get; set; }
        internal bool Submitted { get; set; }
        internal Coroutine Preview { get; set; }
        internal Coroutine PendingCreation { get; set; }
        internal int WarnedSize { get; set; }
    }

    internal static Selection GetSelection(Menu_NameSlot menu) =>
        Selections.GetValue(menu, _ => new Selection());

    private static void Postfix(Menu __instance)
    {
        if (__instance is not Menu_NameSlot menu)
            return;

        var selection = GetSelection(menu);
        selection.Submitted = false;
        selection.Preview = null;
        selection.PendingCreation = null;
        selection.WarnedSize = 0;
        if (!selection.Input)
            selection.Input = AddField(menu);
        if (selection.Input)
            selection.Input.SetTextWithoutNotify(RoomLayout.VanillaSize.ToString());
    }

    private static TMP_InputField AddField(Menu_NameSlot menu)
    {
        TMP_InputField name = NameInput(menu);
        if (!name || name.transform.parent is not RectTransform panel ||
            FindCreateButton(panel, menu) is not Button create)
        {
            MelonLogger.Warning("[Room Size] Could not locate the native Name Your Room controls.");
            return null;
        }

        var nameRect = (RectTransform)name.transform;
        var createRect = (RectTransform)create.transform;
        float rowY = (nameRect.anchoredPosition.y + createRect.anchoredPosition.y) * .5f;
        const float addedHeight = 108f;
        panel.sizeDelta += new Vector2(0, addedHeight);
        nameRect.anchoredPosition += new Vector2(0, addedHeight * .5f);
        createRect.anchoredPosition -= new Vector2(0, addedHeight * .5f);

        var input = Object.Instantiate(name, panel, false);
        input.name = "Plot Size Input";
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.characterLimit = 0;
        input.onValueChanged.AddListener(value => RoomCreation.OnSizeChanged(menu, value));
        if (input.placeholder is TMP_Text placeholder)
            placeholder.text = "32";
        SetGeometry((RectTransform)input.transform, new Vector2(198, rowY), new Vector2(210, 71));

        var labelObject = new GameObject("Plot Size Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(panel, false);
        SetGeometry((RectTransform)labelObject.transform, new Vector2(-118, rowY), new Vector2(405, 71));
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = "Plot size (tiles per side)";
        label.font = name.textComponent.font;
        label.fontSize = 32;
        label.color = new Color32(32, 71, 76, 255);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        LinkVertical(name, name.FindSelectableOnUp(), input);
        LinkVertical(create, input, create.FindSelectableOnDown());
        LinkVertical(input, name, create);
        MelonLogger.Msg("[Room Size] Added the plot size field to Name Your Room.");
        return input;
    }

    private static Button FindCreateButton(RectTransform panel, Menu_NameSlot menu)
    {
        foreach (var button in panel.GetComponentsInChildren<Button>(includeInactive: true))
            for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                if (button.onClick.GetPersistentTarget(index) == menu &&
                    button.onClick.GetPersistentMethodName(index) == nameof(Menu_NameSlot.OnCreateButtonClicked))
                    return button;
        return null;
    }

    private static void SetGeometry(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.localScale = Vector3.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void LinkVertical(Selectable control, Selectable up, Selectable down)
    {
        Navigation navigation = control.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        control.navigation = navigation;
    }
}
