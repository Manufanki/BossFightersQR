using System;
using NUnit.Framework;
using UnityEngine;

// The tests read German texts, whatever language this computer uses and the players chose.
public sealed class GermanTexts : IDisposable
{
    private const string Key = "Settings.Language";

    private readonly int? _chosen = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : (int?)null;
    private readonly Func<SystemLanguage> _device = GameLanguage.GetDeviceLanguage;

    public GermanTexts()
    {
        PlayerPrefs.DeleteKey(Key);
        GameLanguage.GetDeviceLanguage = () => SystemLanguage.German;
        GameLanguage.Apply();
    }

    public void Dispose()
    {
        if (_chosen is int chosen)
            PlayerPrefs.SetInt(Key, chosen);
        else
            PlayerPrefs.DeleteKey(Key);
        GameLanguage.GetDeviceLanguage = _device;
        GameLanguage.Apply();
    }
}

[SetUpFixture]
public class GermanPlayModeTests
{
    private GermanTexts _german;

    [OneTimeSetUp]
    public void SetUp() => _german = new GermanTexts();

    [OneTimeTearDown]
    public void TearDown() => _german.Dispose();
}
