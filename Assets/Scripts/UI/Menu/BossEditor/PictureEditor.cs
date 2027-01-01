using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// One place for a picture, e.g. a boss in one of its states.
public sealed class PictureSlot
{
    // Null without a picture.
    public BossPicture Picture;
    public string Hint;
    // The parts the game shows: where, how large and where it is used.
    public IReadOnlyList<(PictureCut Cut, Vector2Int Size, string Caption)> Frames;
    // Puts the bytes of an uploaded picture in its place.
    public Action<byte[]> OnUploaded;
    public Action OnRemoved;
}

// Uploads a picture and chooses the parts of it that the game shows.
public sealed class PictureEditor
{
    private readonly EditorDraft _draft;
    private readonly EditorSheet _sheet;
    private readonly Func<string, Texture2D> _getOriginal;
    private readonly Action _refresh;

    public PictureEditor(EditorDraft draft, EditorSheet sheet, Func<string, Texture2D> getOriginal, Action refresh)
    {
        _draft = draft;
        _sheet = sheet;
        _getOriginal = getOriginal;
        _refresh = refresh;
    }

    // For the boss itself, or for one of its states.
    public static void AddFor(EditorTools tools, VisualElement parent, string form)
    {
        CustomBoss boss = tools.Draft.Boss;
        BossPicture picture = boss.FindPicture(form);
        MonsterLook monster = MonsterLook.Read(picture?.monster);
        VisualElement buttons = new PictureEditor(tools.Draft, tools.Sheet, tools.Pictures.GetOriginal, tools.Refresh).Add(parent, new PictureSlot
        {
            Picture = picture,
            Hint = monster != null ? Texts.Get("Ein Monster aus dem Baukasten.")
                : form.Length > 0 ? Texts.Get("Ohne eigenes Bild bleibt das Bild des Bosses.")
                : picture != null ? Texts.Get("Zeigt das Bild der Vorlage.") : Texts.Get("Noch kein Bild. Baut ein Monster oder ladet ein Bild im Hochformat hoch."),
            Frames = picture == null ? null : new[] { (picture.upright, BossPictures.Upright, Texts.Get("Hochkant")), (picture.wide, BossPictures.Wide, Texts.Get("Breit")) },
            OnUploaded = bytes =>
            {
                boss.Pictures.RemoveAll(other => other.form == form);
                boss.Pictures.Add(new BossPicture { form = form, file = tools.Draft.AddPicture(bytes) });
            },
            OnRemoved = () => boss.Pictures.Remove(picture)
        });

        // A state starts with the monster of the boss.
        MonsterLook start = monster ?? MonsterLook.Read(boss.FindPicture(string.Empty)?.monster);
        Button build = EditorParts.Button(buttons, monster != null ? Texts.Get("Monster umbauen") : Texts.Get("Monster bauen"), "ed-button", () => tools.Builder.Open(start, look =>
        {
            boss.Pictures.RemoveAll(other => other.form == form);
            boss.Pictures.Add(new BossPicture { form = form, monster = look.Write() });
            tools.Draft.Touch();
            tools.Refresh();
        }), "build-monster-button");
        build.SendToBack();
    }

    // Returns the row of buttons, for further ones.
    public VisualElement Add(VisualElement parent, PictureSlot slot)
    {
        bool isUploaded = slot.Picture != null && slot.Picture.file.Length > 0;
        if (isUploaded)
        {
            Texture2D original = _getOriginal(slot.Picture.file);
            if (original != null)
            {
                VisualElement frames = EditorParts.Box("ed-frames", parent);
                foreach ((PictureCut cut, Vector2Int size, string caption) in slot.Frames)
                    AddFrame(frames, original, cut, size, caption);
                EditorParts.Text(parent, "ed-hint", Texts.Get("Zieh das Bild im Rahmen an die richtige Stelle."));
            }
        }
        else
        {
            EditorParts.Text(parent, "ed-hint", slot.Hint);
        }

        VisualElement buttons = EditorParts.Box("ed-buttons", parent);
        EditorParts.Button(buttons, isUploaded ? Texts.Get("Anderes Bild") : Texts.Get("Bild hochladen"), "ed-button", () => Upload(buttons, slot), "upload-picture-button");
        if (slot.Picture != null)
            EditorParts.Button(buttons, Texts.Get("Bild entfernen"), "ed-button", () =>
            {
                slot.OnRemoved();
                Finish();
            }, "remove-picture-button");
        return buttons;
    }

    private void AddFrame(VisualElement parent, Texture2D original, PictureCut cut, Vector2Int size, string caption)
    {
        VisualElement column = EditorParts.Box("ed-frame-column", parent);
        EditorParts.Text(column, "ed-caption", caption);
        VisualElement frame = EditorParts.Box("ed-frame", column);
        frame.AddToClassList(size.y > size.x ? "ed-frame--upright" : size.x < 2 * size.y ? "ed-frame--card" : "ed-frame--wide");
        VisualElement image = EditorParts.Box("ed-frame-image", frame);
        image.pickingMode = PickingMode.Ignore;
        image.style.backgroundImage = new StyleBackground(original);
        float aspect = (float)size.x / size.y;
        Rect Part() => BossPictures.GetPart(new Vector2(original.width, original.height), cut, aspect);
        void Show()
        {
            Rect part = Part();
            image.style.width = Length.Percent(100 / part.width);
            image.style.height = Length.Percent(100 / part.height);
            image.style.left = Length.Percent(-100 * part.x / part.width);
            image.style.top = Length.Percent(-100 * (1 - part.y - part.height) / part.height);
        }

        frame.RegisterCallback<PointerDownEvent>(down =>
        {
            frame.CapturePointer(down.pointerId);
            // Otherwise the page scrolls along.
            down.StopPropagation();
        });
        frame.RegisterCallback<PointerUpEvent>(up => frame.ReleasePointer(up.pointerId));
        frame.RegisterCallback<PointerMoveEvent>(move =>
        {
            if (!frame.HasPointerCapture(move.pointerId))
                return;
            Rect part = Part();
            cut.x = Shift(cut.x, move.deltaPosition.x / frame.contentRect.width * part.width, 1 - part.width);
            cut.y = Shift(cut.y, move.deltaPosition.y / frame.contentRect.height * part.height, 1 - part.height);
            Show();
            _draft.Touch();
            move.StopPropagation();
        });
        var zoom = new Slider(1, 3) { value = cut.zoom };
        zoom.AddToClassList("ed-slider");
        zoom.RegisterValueChangedCallback(change =>
        {
            cut.zoom = change.newValue;
            Show();
            _draft.Touch();
        });
        column.Add(zoom);
        Show();
    }

    // The picture follows the finger. There is nothing to shift where it fits exactly.
    private static float Shift(float position, float way, float room) => room <= 0.0001f ? position : Mathf.Clamp01(position - way / room);

    private void Upload(VisualElement owner, PictureSlot slot)
    {
        if (!ImagePicker.IsAvailable)
        {
            _sheet.Message(Texts.Get("Bild hochladen"), Texts.Get("Bilder lassen sich nur in der Web-Version hochladen."));
            return;
        }
        ImagePicker.Open();
        owner.schedule.Execute(() =>
        {
            if (ImagePicker.Current == ImagePicker.State.Ready)
                Use(ImagePicker.Take(), slot);
            else if (ImagePicker.Current == ImagePicker.State.Failed)
                ShowFailure();
        }).Every(100).Until(() => ImagePicker.Current != ImagePicker.State.Waiting);
    }

    private void Use(byte[] bytes, PictureSlot slot)
    {
        Texture2D test = BossPictures.Decode(bytes);
        if (test == null)
        {
            ShowFailure();
            return;
        }
        UnityEngine.Object.Destroy(test);
        slot.OnUploaded(bytes);
        Finish();
    }

    private void ShowFailure() => _sheet.Message(Texts.Get("Bild hochladen"), Texts.Get("Dieses Bild kann das Spiel nicht lesen. Versuch es mit einem JPG oder PNG."));

    private void Finish()
    {
        _draft.Touch();
        _refresh();
    }
}
