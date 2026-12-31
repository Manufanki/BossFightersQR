using System;
using UnityEngine;

// Everything the players choose in the settings window, stored on the device. To add a setting
// (volume, language, ...), add a property here and a section to the window (SettingsView).
public sealed class GameSettings
{
    public const int MaxStartHealth = 99;

    private readonly string _keyPrefix;

    public event Action OnChanged;

    // Tests use their own prefix so they never touch the choices of the players.
    public GameSettings(string keyPrefix = "Settings.")
    {
        _keyPrefix = keyPrefix;
    }

    // True: the app tracks hero health and status tokens. False (default): the players use
    // their physical counters, as the rulebook describes.
    public bool TrackHeroes
    {
        get => Read("TrackHeroes", 0) != 0;
        set => Write("TrackHeroes", value ? 1 : 0);
    }

    // True: the heroes build decks before a fight and play their cards on the screen instead of
    // showing printed ones to the camera. A running fight keeps the cards it started with.
    public bool VirtualCards
    {
        get => Read("VirtualCards", 0) != 0;
        set => Write("VirtualCards", value ? 1 : 0);
    }

    // False: the picture of the camera is hidden while it runs. Cards are scanned anyway.
    public bool ShowCameraPicture
    {
        get => Read("ShowCameraPicture", 1) != 0;
        set => Write("ShowCameraPicture", value ? 1 : 0);
    }

    // True: the fight leaves out messages whose content the screen shows anyway.
    public bool OnlyNecessaryMessages
    {
        get => Read("OnlyNecessaryMessages", 0) != 0;
        set => Write("OnlyNecessaryMessages", value ? 1 : 0);
    }

    // Only for players whose hero and class cards are not known, see Player.HasKnownCards.
    public int GetStartHealth(int playerNumber) => Read(StartHealthKey(playerNumber), Player.DefaultMaxHealth);

    public void SetStartHealth(int playerNumber, int health) =>
        Write(StartHealthKey(playerNumber), Mathf.Clamp(health, 1, MaxStartHealth));

    private static string StartHealthKey(int playerNumber) => $"StartHealth.{playerNumber}";

    private int Read(string key, int defaultValue) => PlayerPrefs.GetInt(_keyPrefix + key, defaultValue);

    private void Write(string key, int value)
    {
        PlayerPrefs.SetInt(_keyPrefix + key, value);
        // Browsers may close the page at any time.
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }
}
