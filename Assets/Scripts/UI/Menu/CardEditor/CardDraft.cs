// The card somebody is working on.
public sealed class CardDraft : EditorDraft
{
    private readonly CardStore _store;
    private readonly CardPictures _pictures;

    public CustomCard Card { get; }
    public CardData Data => Card.Data;

    public CardDraft(CardStore store, CardPictures pictures, CustomCard card)
    {
        _store = store;
        _pictures = pictures;
        Card = card;
        Begin();
    }

    // Returns the name to remember the picture by.
    public string AddPicture(byte[] jpeg) => _store.AddPicture(Card, jpeg);

    protected override string Write() => Card.Write();
    protected override void Read(string text) => Card.ReadEarlier(text);
    protected override void Save() => _store.Save(Card);
    protected override void ApplyPictures() => _pictures.Apply(Card);
    protected override void Tidy() => _store.Tidy(Card);
}
