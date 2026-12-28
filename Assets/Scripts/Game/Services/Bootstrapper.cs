using UnityEngine;

// Base class for components that register services into a ServiceLocator scope.
[DisallowMultipleComponent]
[RequireComponent(typeof(ServiceLocator))]
public abstract class Bootstrapper : MonoBehaviour
{
    private ServiceLocator _container;
    internal ServiceLocator Container => _container != null ? _container : (_container = GetComponent<ServiceLocator>());

    private bool _hasBeenBootstrapped;

    private void Awake() => BootstrapOnDemand();

    public void BootstrapOnDemand()
    {
        if (_hasBeenBootstrapped)
            return;

        _hasBeenBootstrapped = true;
        Bootstrap();
    }

    protected abstract void Bootstrap();
}
