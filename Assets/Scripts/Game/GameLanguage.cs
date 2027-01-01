using System;
using UnityEngine;

// Loads the language of the players. Every scene calls Apply before it shows anything.
public static class GameLanguage
{
    private const string Key = "Settings.Language";

    private static Language? _applied;

    // Until the players choose, German devices get German and all others English. Tests replace it.
    public static Func<SystemLanguage> GetDeviceLanguage { get; set; } = () => Application.systemLanguage;

    public static Language Current => PlayerPrefs.HasKey(Key) ? (Language)PlayerPrefs.GetInt(Key)
        : GetDeviceLanguage() == SystemLanguage.German ? Language.German : Language.English;

    public static void Choose(Language language)
    {
        PlayerPrefs.SetInt(Key, (int)language);
        // Browsers may close the page at any time.
        PlayerPrefs.Save();
        Apply();
    }

    public static void Apply()
    {
        Language language = Current;
        if (_applied == language && Texts.Language == language)
            return;

        Texts.Use(language, language == Language.German ? null : Load("Texts/en"));
        _applied = language;
    }

    public static PoFile Load(string resource)
    {
        var asset = Resources.Load<TextAsset>(resource);
        if (asset == null)
        {
            Debug.LogError($"[GameLanguage] The translation '{resource}' is missing.");
            return null;
        }
        return PoFile.Read(asset.text);
    }

    // Static fields survive entering Play Mode without a domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => _applied = null;
}
