using System;
using UnityEngine;
using UnityEngine.UIElements;

// Uploads one picture and chooses the two parts of it that the game shows: upright and wide.
public sealed class PictureEditor
{
    private readonly EditorTools _tools;

    public PictureEditor(EditorTools tools) => _tools = tools;

    // For the boss itself, or for one of its states.
    public void Add(VisualElement parent, string form)
    {
        CustomBoss boss = _tools.Draft.Boss;
        BossPicture picture = boss.FindPicture(form);
        bool isUploaded = picture != null && picture.file.Length > 0;
        if (isUploaded)
        {
            Texture2D original = _tools.Pictures.GetOriginal(picture.file);
            if (original != null)
            {
                VisualElement frames = EditorParts.Box("ed-frames", parent);
                AddFrame(frames, original, picture.upright, BossPictures.Upright, Texts.Get("Hochkant"));
                AddFrame(frames, original, picture.wide, BossPictures.Wide, Texts.Get("Breit"));
                EditorParts.Text(parent, "ed-hint", Texts.Get("Zieh das Bild im Rahmen an die richtige Stelle."));
            }
        }
        else
        {
            EditorParts.Text(parent, "ed-hint", form.Length > 0 ? Texts.Get("Ohne eigenes Bild bleibt das Bild des Bosses.")
                : picture != null ? Texts.Get("Zeigt das Bild der Vorlage.") : Texts.Get("Noch kein Bild. Am besten passt eins im Hochformat."));
        }

        VisualElement buttons = EditorParts.Box("ed-buttons", parent);
        EditorParts.Button(buttons, isUploaded ? Texts.Get("Anderes Bild") : Texts.Get("Bild hochladen"), "ed-button", () => Upload(buttons, form), "upload-picture-button");
        if (picture != null)
            EditorParts.Button(buttons, Texts.Get("Bild entfernen"), "ed-button", () =>
            {
                boss.Pictures.Remove(picture);
                Finish();
            }, "remove-picture-button");
    }

    private void AddFrame(VisualElement parent, Texture2D original, PictureCut cut, Vector2Int size, string caption)
    {
        VisualElement column = EditorParts.Box("ed-frame-column", parent);
        EditorParts.Text(column, "ed-caption", caption);
        VisualElement frame = EditorParts.Box("ed-frame", column);
        frame.AddToClassList(size.y > size.x ? "ed-frame--upright" : "ed-frame--wide");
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
            _tools.Draft.Touch();
            move.StopPropagation();
        });
        var zoom = new Slider(1, 3) { value = cut.zoom };
        zoom.AddToClassList("ed-slider");
        zoom.RegisterValueChangedCallback(change =>
        {
            cut.zoom = change.newValue;
            Show();
            _tools.Draft.Touch();
        });
        column.Add(zoom);
        Show();
    }

    // The picture follows the finger. There is nothing to shift where it fits exactly.
    private static float Shift(float position, float way, float room) => room <= 0.0001f ? position : Mathf.Clamp01(position - way / room);

    private void Upload(VisualElement owner, string form)
    {
        if (!ImagePicker.IsAvailable)
        {
            _tools.Sheet.Message(Texts.Get("Bild hochladen"), Texts.Get("Bilder lassen sich nur in der Web-Version hochladen."));
            return;
        }
        ImagePicker.Open();
        owner.schedule.Execute(() =>
        {
            if (ImagePicker.Current == ImagePicker.State.Ready)
                Use(ImagePicker.Take(), form);
            else if (ImagePicker.Current == ImagePicker.State.Failed)
                ShowFailure();
        }).Every(100).Until(() => ImagePicker.Current != ImagePicker.State.Waiting);
    }

    public void Use(byte[] bytes, string form)
    {
        Texture2D test = BossPictures.Decode(bytes);
        if (test == null)
        {
            ShowFailure();
            return;
        }
        UnityEngine.Object.Destroy(test);
        CustomBoss boss = _tools.Draft.Boss;
        boss.Pictures.RemoveAll(picture => picture.form == form);
        boss.Pictures.Add(new BossPicture { form = form, file = _tools.Draft.AddPicture(bytes) });
        Finish();
    }

    private void ShowFailure() => _tools.Sheet.Message(Texts.Get("Bild hochladen"), Texts.Get("Dieses Bild kann das Spiel nicht lesen. Versuch es mit einem JPG oder PNG."));

    private void Finish()
    {
        _tools.Draft.Touch();
        _tools.Refresh();
    }
}
