using UnityEngine;

// Draws monsters at any size, with or without the landscape behind them.
public static class MonsterPainter
{
    private const int ShapePass = 0;
    private const int CutOutPass = 1;
    // Where the bosses of the game stand in their pictures, too.
    private const float UprightGround = 1025;

    private static Material _material;

    private static Material Material => _material != null ? _material
        : _material = new Material(Resources.Load<Shader>("Monsters/MonsterShape")) { hideFlags = HideFlags.HideAndDontSave };

    // Without a landscape the background stays transparent.
    public static Texture2D DrawUpright(MonsterLook look, Texture2D backdrop) =>
        Draw(look, backdrop, BossPictures.Upright, false);

    public static Texture2D DrawWide(MonsterLook look, Texture2D backdrop) => Draw(look, backdrop, BossPictures.Wide, true);

    private static Texture2D Draw(MonsterLook look, Texture2D backdrop, Vector2Int size, bool isWide)
    {
        RenderTexture target = RenderTexture.GetTemporary(size.x, size.y, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        DrawInto(target, look, backdrop, new Rect(Vector2.zero, size), isWide);
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = target;
        var result = new Texture2D(size.x, size.y, backdrop != null ? TextureFormat.RGB24 : TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset
        };
        result.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        result.Apply(false, true);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(target);
        return result;
    }

    // The part of the picture, in its own pixels from the upper left corner, that fills the target.
    public static void DrawInto(RenderTexture target, MonsterLook look, Texture2D backdrop, Rect part, bool isWide = false)
    {
        MonsterShape shape = MonsterShape.CreateMonster(look);
        Rect bounds = shape.Bounds;
        Vector2Int size = isWide ? BossPictures.Wide : BossPictures.Upright;
        float scale;
        Vector2 zero;
        if (isWide)
        {
            // From the head down as far as it goes. The feet may be cut off.
            scale = Mathf.Min(0.72f, 500 / bounds.height, 900 / bounds.width);
            zero = new Vector2(size.x / 2f - bounds.center.x * scale, 24 - bounds.yMin * scale);
        }
        else
        {
            scale = Mathf.Min(1.1f, 770 / bounds.width, 880 / bounds.height);
            zero = new Vector2(size.x / 2f - bounds.center.x * scale, UprightGround - 700 * scale);
        }

        // The view in the units of the monster.
        var view = new Rect((part.position - zero) / scale, part.size / scale);
        Paint(target, shape, view, Color.clear, () =>
        {
            if (backdrop == null)
                return;
            var shown = new Rect(part.x / size.x, 1 - part.yMax / size.y, part.width / size.x, part.height / size.y);
            Graphics.Blit(backdrop, RenderTexture.active, shown.size, shown.position);
        }, backdrop == null, new Vector2(Mathf.Min(300, bounds.width * 0.42f), 26));
    }

    // One part in the middle of a tile.
    public static void DrawPart(RenderTexture target, MonsterLook look, MonsterSlot slot, MonsterPart part, Color background)
    {
        MonsterShape shape = MonsterShape.CreatePart(look, slot, part);
        Rect bounds = shape.Bounds;
        float height = Mathf.Max(90, bounds.height, bounds.width * target.height / target.width) * 1.16f;
        var size = new Vector2(height * target.width / target.height, height);
        Paint(target, shape, new Rect(bounds.center - size / 2, size), background, null, false, Vector2.zero);
    }

    private static void Paint(RenderTexture target, MonsterShape shape, Rect view, Color background, System.Action paintBehind, bool isCutOut, Vector2 shadow)
    {
        RenderTexture before = RenderTexture.active;
        // Smooth edges.
        RenderTexture canvas = RenderTexture.GetTemporary(target.width, target.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        RenderTexture.active = canvas;
        GL.Clear(true, true, QualitySettings.activeColorSpace == ColorSpace.Linear ? background.linear : background);
        paintBehind?.Invoke();
        RenderTexture.active = canvas;

        Mesh mesh = shape.CreateMesh();
        GL.PushMatrix();
        GL.modelview = Matrix4x4.identity;
        GL.LoadProjectionMatrix(Matrix4x4.Ortho(view.xMin, view.xMax, view.yMax, view.yMin, -1, 1));
        if (shadow.x > 0)
            DrawShadow(shadow);
        Material.SetPass(ShapePass);
        Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
        GL.PopMatrix();
        Object.DestroyImmediate(mesh);

        if (isCutOut)
            Graphics.Blit(canvas, target, Material, CutOutPass);
        else
            Graphics.Blit(canvas, target);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(canvas);
    }

    private static void DrawShadow(Vector2 size)
    {
        Material.SetPass(ShapePass);
        GL.Begin(GL.TRIANGLES);
        GL.Color(new Color(0, 0, 0, 0.3f));
        const int Steps = 40;
        for (int i = 0; i < Steps; i++)
        {
            GL.Vertex3(0, 700, 0);
            for (int k = i; k <= i + 1; k++)
                GL.Vertex3(Mathf.Cos(k * 2 * Mathf.PI / Steps) * size.x, 700 + Mathf.Sin(k * 2 * Mathf.PI / Steps) * size.y, 0);
        }
        GL.End();
    }
}
