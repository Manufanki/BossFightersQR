// The pages of the campaign editor and of one stage.
public enum CampaignPage { Stages, General, Items, Check }
public enum StagePage { Story, Boss, Loot }

// A place in the campaign editor to come back to, for example after a trial or after building a boss.
public sealed class CampaignPlace
{
    public const int Intro = -1;
    public const int Nowhere = -2;

    public string Campaign = string.Empty;
    public CampaignPage Page;
    public int Stage = Nowhere;
    public StagePage StagePage;
}
