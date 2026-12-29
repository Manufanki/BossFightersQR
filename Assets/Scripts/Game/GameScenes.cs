using UnityEngine.SceneManagement;

public static class GameScenes
{
    public const string Menu = "MainMenu";
    public const string Fight = "BattleSimulation";

    public static void OpenMenu() => SceneManager.LoadScene(Menu);

    public static void OpenFight(FightRequest request)
    {
        FightRequest.Current = request;
        SceneManager.LoadScene(Fight);
    }
}
