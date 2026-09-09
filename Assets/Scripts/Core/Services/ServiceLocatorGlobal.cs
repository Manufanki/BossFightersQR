// Configures its ServiceLocator as the global scope (persists across scenes).
public class ServiceLocatorGlobal : Bootstrapper
{
    protected override void Bootstrap()
    {
        Container.ConfigureAsGlobal(true);
    }
}
