// Configures its ServiceLocator for the current scene only.
public class ServiceLocatorScene : Bootstrapper
{
    protected override void Bootstrap()
    {
        Container.ConfigureForScene();
    }
}
