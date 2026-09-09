using UnityEngine;

// Registers the scene's GameManager in the scene-level service locator, so other
// components (HUD, installers, etc.) fetch it instead of using FindAnyObjectByType.
[DisallowMultipleComponent]
[RequireComponent(typeof(GameManager))]
public class GameManagerInstaller : MonoBehaviour
{
    private void Awake()
    {
        ServiceLocator.ForSceneOf(this).Register(GetComponent<GameManager>());
    }
}
