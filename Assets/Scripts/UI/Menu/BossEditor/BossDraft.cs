// The boss somebody is working on.
public sealed class BossDraft : EditorDraft
{
    private readonly BossStore _store;
    private readonly BossPictures _pictures;

    public CustomBoss Boss { get; }
    public BossData Data => Boss.Data;

    public BossDraft(BossStore store, BossPictures pictures, CustomBoss boss)
    {
        _store = store;
        _pictures = pictures;
        Boss = boss;
        Begin();
    }

    // Returns the name to remember the picture by.
    public string AddPicture(byte[] jpeg) => _store.AddPicture(Boss, jpeg);

    protected override string Write() => Boss.Write();
    protected override void Read(string text) => Boss.ReadEarlier(text);
    protected override void Save() => _store.Save(Boss);
    protected override void ApplyPictures() => _pictures.Apply(Boss);
    protected override void Tidy() => _store.Tidy(Boss);
}
