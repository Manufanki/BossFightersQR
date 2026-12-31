// Tells a newly shown card from one that still lies in front of the camera, which the reader
// reports again and again.
public sealed class ScannedCodeFilter
{
    // A card counts as put away when it was not seen for this long.
    private const float CardGoneSeconds = 2f;

    private string _lastCode;
    private float _lastTime;

    // Call for every reported code, with the time in seconds.
    public bool IsNew(string code, float now)
    {
        bool isStillThere = code == _lastCode && now - _lastTime < CardGoneSeconds;
        _lastCode = code;
        _lastTime = now;
        return !isStillThere;
    }
}
