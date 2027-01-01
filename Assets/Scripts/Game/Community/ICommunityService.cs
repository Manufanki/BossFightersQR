using System;
using System.Collections.Generic;

// The bosses and campaigns of all players, see Tools/CommunityServer. Answers arrive some frames later. An empty
// error means that it worked; otherwise it is one of CommunityErrors.
public interface ICommunityService
{
    bool CanSignIn { get; }
    bool IsSignedIn { get; }
    // Where the pictures of this person belong.
    string PersonId { get; }
    void SignIn(string note);
    void SignOut();
    // Null unless the page was just opened again after signing in.
    void Return(Action<SignInResult> onReturned);

    void List(string search, bool onlyMine, int offset, Action<CommunityList> onReply);
    void Read(string id, Action<CommunityReply> onReply);
    void Publish(CommunityUpload boss, Action<CommunityReply> onReply);
    void Remove(string id, Action<CommunityReply> onReply);

    void ListCampaigns(string search, bool onlyMine, int offset, Action<CampaignList> onReply);
    void ReadCampaign(string id, Action<CommunityReply> onReply);
    void PublishCampaign(CampaignUpload campaign, Action<CommunityReply> onReply);
    void RemoveCampaign(string id, Action<CommunityReply> onReply);

    void UploadPicture(string path, byte[] jpeg, Action<string> onReply);
    // Null if it could not be loaded.
    void DownloadPicture(string path, Action<byte[]> onReply);
}

public static class CommunityErrors
{
    public const string NoConnection = "connection";
    public const string SignIn = "signin";
    public const string Unknown = "unknown";
    public const string TooLarge = "toolarge";
    public const string TooMany = "toomany";
    public const string Full = "full";
    public const string NameTaken = "nametaken";
    public const string Unreadable = "unreadable";
    // The server does not know campaigns yet.
    public const string NotReady = "notready";

    public static string Describe(string error)
    {
        switch (error)
        {
            case NoConnection: return Texts.Get("Der Server ist gerade nicht erreichbar. Versucht es gleich noch einmal.");
            case SignIn: return Texts.Get("Die Anmeldung ist abgelaufen. Meldet euch bitte neu an.");
            case Unknown: return Texts.Get("Diesen Boss gibt es nicht mehr.");
            case TooLarge: return Texts.Get("Der Boss ist zu groß. Entfernt ein paar Reaktionen oder Bilder.");
            case TooMany: return Texts.Get("Mehr als 20 Bosse pro Person gehen nicht. Nehmt zuerst einen anderen offline.");
            case Full: return Texts.Get("Auf dem Server ist gerade kein Platz mehr, oder eure Bilder brauchen zu viel davon.");
            case NameTaken: return Texts.Get("Diesen Namen hat schon jemand anderes. Nehmt bitte einen anderen.");
            case Unreadable: return Texts.Get("Dieser Boss braucht eine neuere Version des Spiels. Ladet die Seite neu.");
            case NotReady: return Texts.Get("Der Server ist dafür noch nicht eingerichtet.");
            default: return Texts.Get("Der Server hat den Boss nicht angenommen.");
        }
    }
}

// The same for campaigns, where the boss is not the point.
public static class CampaignErrors
{
    public static string Describe(string error)
    {
        switch (error)
        {
            case CommunityErrors.Unknown: return Texts.Get("Diese Kampagne gibt es nicht mehr.");
            case CommunityErrors.TooLarge: return Texts.Get("Die Kampagne ist zu groß. Entfernt ein paar Etappen oder Bilder.");
            case CommunityErrors.TooMany: return Texts.Get("Mehr als 10 Kampagnen pro Person gehen nicht. Nehmt zuerst eine andere offline.");
            case CommunityErrors.Unreadable: return Texts.Get("Diese Kampagne braucht eine neuere Version des Spiels. Ladet die Seite neu.");
            case CommunityErrors.NoConnection:
            case CommunityErrors.SignIn:
            case CommunityErrors.Full:
            case CommunityErrors.NameTaken:
            case CommunityErrors.NotReady: return CommunityErrors.Describe(error);
            default: return Texts.Get("Der Server hat die Kampagne nicht angenommen.");
        }
    }
}

// One boss in the list. The names match the answer of the server.
[Serializable]
public class CommunityEntry
{
    public string id = string.Empty;
    public string name = string.Empty;
    public int rank;
    public int health;
    public string author = string.Empty;
    public string banner = string.Empty;
    public string template = string.Empty;
    public string changed = string.Empty;
    public bool isMine;

    // The same form as on this device.
    public string LocalId => id.Replace("-", string.Empty);
}

[Serializable]
public class CommunityList
{
    public string error = string.Empty;
    // The name this person used last time.
    public string author = string.Empty;
    public bool hasMore;
    public List<CommunityEntry> bosses = new List<CommunityEntry>();
}

[Serializable]
public class CommunityReply
{
    public string error = string.Empty;
    public string data = string.Empty;
    public List<string> unused = new List<string>();
}

[Serializable]
public class CommunityUpload
{
    public string p_id = string.Empty;
    public string p_author = string.Empty;
    public string p_name = string.Empty;
    public int p_rank;
    public int p_health;
    public string p_banner = string.Empty;
    public string p_template = string.Empty;
    public List<string> p_pictures = new List<string>();
    public string p_data = string.Empty;
}

[Serializable]
public class CampaignEntry
{
    public string id = string.Empty;
    public string name = string.Empty;
    public string description = string.Empty;
    // Of the last boss.
    public int rank;
    public int stages;
    public string author = string.Empty;
    public string banner = string.Empty;
    public string template = string.Empty;
    public string changed = string.Empty;
    public bool isMine;

    // The same form as on this device.
    public string LocalId => id.Replace("-", string.Empty);
}

[Serializable]
public class CampaignList
{
    public string error = string.Empty;
    // The name this person used last time.
    public string author = string.Empty;
    public bool hasMore;
    public List<CampaignEntry> campaigns = new List<CampaignEntry>();
}

[Serializable]
public class CampaignUpload
{
    public string p_id = string.Empty;
    public string p_author = string.Empty;
    public string p_name = string.Empty;
    public string p_description = string.Empty;
    public int p_rank;
    public int p_stages;
    public string p_banner = string.Empty;
    public string p_template = string.Empty;
    public List<string> p_pictures = new List<string>();
    public string p_data = string.Empty;
}
