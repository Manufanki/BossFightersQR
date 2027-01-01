using System;

// The campaign somebody is working on.
public sealed class CampaignDraft : EditorDraft
{
    private readonly CampaignStore _store;
    private readonly Func<CustomCampaign, CampaignContent> _open;
    private CampaignContent _content;

    public CustomCampaign Campaign { get; }
    public CampaignPlan Plan => Campaign.Plan;

    // Undoing replaces the whole plan.
    public CampaignContent Content => _content != null && _content.Plan == Plan ? _content : _content = _open(Campaign);

    public CampaignDraft(CampaignStore store, Func<CustomCampaign, CampaignContent> open, CustomCampaign campaign)
    {
        _store = store;
        _open = open;
        Campaign = campaign;
        Begin();
    }

    // Returns the name to remember the picture by.
    public string AddPicture(byte[] jpeg) => _store.AddPicture(Campaign, jpeg);

    protected override string Write() => Campaign.Write();
    protected override void Read(string text) => Campaign.ReadEarlier(text);
    protected override void Save() => _store.Save(Campaign);
    protected override void ApplyPictures() { }
    protected override void Tidy() => _store.Tidy(Campaign);
}
