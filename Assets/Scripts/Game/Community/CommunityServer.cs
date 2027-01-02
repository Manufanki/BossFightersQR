using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Talks to the database and the picture store of the players' bosses, cards and campaigns. It outlives the scenes, so
// an upload goes on when a fight starts.
public sealed class CommunityServer : MonoBehaviour, ICommunityService
{
    private const string Pictures = "storage/v1/object";
    private const string Bucket = "bosses";
    // Files never change, so the browser does not have to ask again for a year.
    private const string KeepForever = "max-age=31536000";
    private const int PageSize = 20;
    // As many as one person may have.
    private const int MostOwnCards = 100;

    [Serializable]
    private class ListRequest
    {
        public string p_search;
        public bool p_only_mine;
        public int p_offset;
        public int p_count;
    }

    [Serializable]
    private class BossRequest
    {
        public string p_id;
    }

    [Serializable]
    private class DeleteRequest
    {
        public List<string> prefixes;
    }

    private static ICommunityService _service;
    private OnlineAccount _account;

    // Tests replace it.
    public static ICommunityService Service
    {
        get
        {
            if (_service == null)
            {
                var server = new GameObject(nameof(CommunityServer)).AddComponent<CommunityServer>();
                DontDestroyOnLoad(server.gameObject);
                server._account = new OnlineAccount();
                _service = server;
            }
            return _service;
        }
        set => _service = value;
    }

    public bool CanSignIn => OnlineAccount.IsAvailable;
    public bool IsSignedIn => _account.IsSignedIn;
    public string PersonId => _account.PersonId;
    public void SignIn(string note) => OnlineAccount.SignIn(note);
    public void SignOut() => _account.SignOut();
    public void Return(Action<SignInResult> onReturned) => StartCoroutine(_account.Return(onReturned));

    public void List(string search, bool onlyMine, int offset, Action<CommunityList> onReply) => StartCoroutine(Call("boss_list",
        new ListRequest { p_search = search, p_only_mine = onlyMine, p_offset = offset, p_count = PageSize }, error => new CommunityList { error = error }, onReply));

    public void Read(string id, Action<CommunityReply> onReply) => StartCoroutine(Call("boss_read", new BossRequest { p_id = id }, Fail, onReply));

    public void Publish(CommunityUpload boss, Action<CommunityReply> onReply) => StartCoroutine(Call("boss_publish", boss, Fail, reply => Finish(reply, onReply)));

    public void Remove(string id, Action<CommunityReply> onReply) => StartCoroutine(Call("boss_remove", new BossRequest { p_id = id }, Fail, reply => Finish(reply, onReply)));

    public void ListCampaigns(string search, bool onlyMine, int offset, Action<CampaignList> onReply) => StartCoroutine(Call("campaign_list",
        new ListRequest { p_search = search, p_only_mine = onlyMine, p_offset = offset, p_count = PageSize }, error => new CampaignList { error = error }, onReply));

    public void ReadCampaign(string id, Action<CommunityReply> onReply) => StartCoroutine(Call("campaign_read", new BossRequest { p_id = id }, Fail, onReply));

    public void PublishCampaign(CampaignUpload campaign, Action<CommunityReply> onReply) => StartCoroutine(Call("campaign_publish", campaign, Fail, reply => Finish(reply, onReply)));

    public void RemoveCampaign(string id, Action<CommunityReply> onReply) => StartCoroutine(Call("campaign_remove", new BossRequest { p_id = id }, Fail, reply => Finish(reply, onReply)));

    public void ListCards(string search, bool onlyMine, int offset, Action<CardList> onReply) => StartCoroutine(Call("card_list",
        new ListRequest { p_search = search, p_only_mine = onlyMine, p_offset = offset, p_count = onlyMine ? MostOwnCards : PageSize }, error => new CardList { error = error }, onReply));

    public void PublishCard(CardUpload card, Action<CommunityReply> onReply) => StartCoroutine(Call("card_publish", card, Fail, reply => Finish(reply, onReply)));

    public void RemoveCard(string id, Action<CommunityReply> onReply) => StartCoroutine(Call("card_remove", new BossRequest { p_id = id }, Fail, reply => Finish(reply, onReply)));

    public void UploadPicture(string path, byte[] jpeg, Action<string> onReply) => StartCoroutine(Upload(path, jpeg, onReply));
    public void DownloadPicture(string path, Action<byte[]> onReply) => StartCoroutine(Download(path, onReply));

    private static CommunityReply Fail(string error) => new CommunityReply { error = error };

    private IEnumerator Call<T>(string function, object request, Func<string, T> fail, Action<T> onReply) where T : class
    {
        string token = null;
        yield return _account.GetToken(found => token = found);
        using var web = new WebCall("POST", $"rest/v1/rpc/{function}", Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)), "application/json");
        yield return web.Send(token);
        T reply = null;
        if (web.IsDone)
        {
            try
            {
                reply = JsonUtility.FromJson<T>(web.Text);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("[CommunityServer] The answer is not readable.");
            }
        }
        onReply(reply ?? fail(web.Code == 401 || web.Code == 403 ? CommunityErrors.SignIn : web.Code == 404 ? CommunityErrors.NotReady : web.IsRefused ? "refused" : CommunityErrors.NoConnection));
    }

    // The database knows which files nobody needs any longer, but only the picture store can delete them.
    private void Finish(CommunityReply reply, Action<CommunityReply> onReply)
    {
        if (reply.error.Length == 0 && reply.unused.Count > 0)
            StartCoroutine(Delete(reply.unused));
        onReply(reply);
    }

    private IEnumerator Delete(List<string> paths)
    {
        string token = null;
        yield return _account.GetToken(found => token = found);
        using var web = new WebCall("DELETE", $"{Pictures}/{Bucket}", Encoding.UTF8.GetBytes(JsonUtility.ToJson(new DeleteRequest { prefixes = paths })), "application/json");
        // What stays behind is reported again next time.
        yield return web.Send(token);
    }

    private IEnumerator Upload(string path, byte[] jpeg, Action<string> onReply)
    {
        string token = null;
        yield return _account.GetToken(found => token = found);
        if (token == null)
        {
            onReply(CommunityErrors.SignIn);
            yield break;
        }
        using var web = new WebCall("POST", $"{Pictures}/{Bucket}/{path}", jpeg, "image/jpeg");
        web.SetHeader("cache-control", KeepForever);
        yield return web.Send(token);
        // The rules only refuse pictures of this person if there is no room left.
        onReply(web.IsDone ? string.Empty : web.IsRefused ? CommunityErrors.Full : CommunityErrors.NoConnection);
    }

    private IEnumerator Download(string path, Action<byte[]> onReply)
    {
        using var web = new WebCall("GET", $"{Pictures}/public/{Bucket}/{path}");
        yield return web.Send(null);
        onReply(web.IsDone ? web.Bytes : null);
    }

    // Static fields survive entering Play Mode without a domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => _service = null;
}
