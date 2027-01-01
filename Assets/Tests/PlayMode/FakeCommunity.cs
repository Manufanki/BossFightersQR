using System;
using System.Collections.Generic;
using System.Linq;

// The server of the players' bosses and campaigns in memory. It keeps the most important rules.
public sealed class FakeCommunity : ICommunityService
{
    public const int MostBytes = 300 * 1024;

    public readonly Dictionary<string, CommunityUpload> Bosses = new Dictionary<string, CommunityUpload>();
    public readonly Dictionary<string, CampaignUpload> Campaigns = new Dictionary<string, CampaignUpload>();
    public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
    public string Error { get; set; } = string.Empty;
    public string Note { get; private set; }

    public bool CanSignIn => true;
    public bool IsSignedIn { get; set; }
    public string PersonId => IsSignedIn ? "anna" : string.Empty;
    public void SignIn(string note) => Note = note;
    public void SignOut() => IsSignedIn = false;

    public void Return(Action<SignInResult> onReturned)
    {
        onReturned(Note == null ? null : new SignInResult { IsSignedIn = IsSignedIn, Note = Note });
        Note = null;
    }

    public void List(string search, bool onlyMine, int offset, Action<CommunityList> onReply) => onReply(new CommunityList
    {
        error = Error,
        bosses = Bosses.Values.Where(boss => boss.p_name.Contains(search)).Skip(offset).Select(boss => new CommunityEntry
        {
            id = new Guid(boss.p_id).ToString(), name = boss.p_name, rank = boss.p_rank, health = boss.p_health, author = boss.p_author,
            banner = boss.p_banner, template = boss.p_template, isMine = IsSignedIn
        }).ToList()
    });

    public void Read(string id, Action<CommunityReply> onReply) => onReply(new CommunityReply { data = Bosses[id.Replace("-", string.Empty)].p_data });

    public void Publish(CommunityUpload boss, Action<CommunityReply> onReply)
    {
        bool isComplete = boss.p_pictures.All(Files.ContainsKey) && (boss.p_banner.Length == 0 || Files.ContainsKey(boss.p_banner));
        if (IsSignedIn && isComplete && Error.Length == 0)
            Bosses[boss.p_id] = boss;
        onReply(new CommunityReply { error = Error.Length > 0 ? Error : IsSignedIn && isComplete ? string.Empty : "refused" });
    }

    public void Remove(string id, Action<CommunityReply> onReply)
    {
        Bosses.Remove(id.Replace("-", string.Empty));
        onReply(new CommunityReply());
    }

    public void ListCampaigns(string search, bool onlyMine, int offset, Action<CampaignList> onReply) => onReply(new CampaignList
    {
        error = Error,
        campaigns = Campaigns.Values.Where(campaign => campaign.p_name.Contains(search)).Skip(offset).Select(campaign => new CampaignEntry
        {
            id = new Guid(campaign.p_id).ToString(), name = campaign.p_name, description = campaign.p_description, rank = campaign.p_rank, stages = campaign.p_stages,
            author = campaign.p_author, banner = campaign.p_banner, template = campaign.p_template, isMine = IsSignedIn
        }).ToList()
    });

    public void ReadCampaign(string id, Action<CommunityReply> onReply) => onReply(new CommunityReply { data = Campaigns[id.Replace("-", string.Empty)].p_data });

    public void PublishCampaign(CampaignUpload campaign, Action<CommunityReply> onReply)
    {
        bool isComplete = campaign.p_pictures.All(Files.ContainsKey) && (campaign.p_banner.Length == 0 || Files.ContainsKey(campaign.p_banner)) && campaign.p_template.Length <= 60;
        if (IsSignedIn && isComplete && Error.Length == 0)
            Campaigns[campaign.p_id] = campaign;
        onReply(new CommunityReply { error = Error.Length > 0 ? Error : IsSignedIn && isComplete ? string.Empty : "refused" });
    }

    public void RemoveCampaign(string id, Action<CommunityReply> onReply)
    {
        Campaigns.Remove(id.Replace("-", string.Empty));
        onReply(new CommunityReply());
    }

    public void UploadPicture(string path, byte[] jpeg, Action<string> onReply)
    {
        bool isGood = IsSignedIn && path.StartsWith(PersonId + "/") && jpeg.Length <= MostBytes && jpeg[0] == 0xFF && !Files.ContainsKey(path);
        if (isGood)
            Files[path] = jpeg;
        onReply(isGood ? string.Empty : CommunityErrors.Full);
    }

    public void DownloadPicture(string path, Action<byte[]> onReply) => onReply(Files.TryGetValue(path, out byte[] bytes) ? bytes : null);
}
