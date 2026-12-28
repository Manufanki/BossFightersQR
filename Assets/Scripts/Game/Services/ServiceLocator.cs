using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Service locator with global and per-scene scopes. Consumers fetch services via
// ServiceLocator.ForSceneOf(this).Get<T>() — no FindAnyObjectByType needed.
public class ServiceLocator : MonoBehaviour
{
    private static ServiceLocator _global;
    private static Dictionary<Scene, ServiceLocator> _sceneContainers;
    private static List<GameObject> _tmpSceneGameObjects;

    private readonly ServiceManager services = new ServiceManager();

    private const string GlobalServiceLocatorName = "ServiceLocator [Global]";
    private const string SceneServiceLocatorName = "ServiceLocator [Scene]";

    internal void ConfigureAsGlobal(bool dontDestroyOnLoad)
    {
        if (_global == this)
            Debug.LogWarning("ServiceLocator.ConfigureAsGlobal: Already configured as global", this);
        else if (_global != null)
            Debug.LogError("ServiceLocator.ConfigureAsGlobal: Another ServiceLocator is already configured as global", this);
        else
        {
            _global = this;
            if (dontDestroyOnLoad)
                DontDestroyOnLoad(gameObject);
        }
    }

    internal void ConfigureForScene()
    {
        Scene scene = gameObject.scene;
        if (_sceneContainers.ContainsKey(scene))
        {
            Debug.LogError("ServiceLocator.ConfigureForScene: Another ServiceLocator is already configured for this scene", this);
            return;
        }

        _sceneContainers.Add(scene, this);
    }

    // The global ServiceLocator instance; created on demand if none exists.
    public static ServiceLocator Global
    {
        get
        {
            if (_global != null)
                return _global;

            if (FindFirstObjectByType<ServiceLocatorGlobal>() is { } found)
            {
                found.BootstrapOnDemand();
                return _global;
            }

            var container = new GameObject(GlobalServiceLocatorName, typeof(ServiceLocator));
            container.AddComponent<ServiceLocatorGlobal>().BootstrapOnDemand();
            return _global;
        }
    }

    // Returns the ServiceLocator configured for the scene of a MonoBehaviour.
    // Falls back to the global instance.
    public static ServiceLocator ForSceneOf(MonoBehaviour mb)
    {
        Scene scene = mb.gameObject.scene;
        if (_sceneContainers.TryGetValue(scene, out ServiceLocator container) && container != mb)
            return container;

        _tmpSceneGameObjects.Clear();
        scene.GetRootGameObjects(_tmpSceneGameObjects);

        foreach (GameObject go in _tmpSceneGameObjects.Where(go => go.GetComponent<ServiceLocatorScene>() != null))
        {
            if (go.TryGetComponent(out ServiceLocatorScene bootstrapper) && bootstrapper.Container != mb)
            {
                bootstrapper.BootstrapOnDemand();
                return bootstrapper.Container;
            }
        }

        return Global;
    }

    public ServiceLocator Register<T>(T service)
    {
        services.Register(service);
        return this;
    }

    public ServiceLocator Register(Type type, object service)
    {
        services.Register(type, service);
        return this;
    }

    public T Get<T>() where T : class
    {
        if (services.TryGet(out T service))
            return service;

        if (TryGetNextInHierarchy(out ServiceLocator parent))
            return parent.Get<T>();

        throw new ArgumentException($"ServiceLocator.Get: Service of type {typeof(T).FullName} not registered");
    }

    public bool TryGet<T>(out T service) where T : class
    {
        if (services.TryGet(out service))
            return true;

        return TryGetNextInHierarchy(out ServiceLocator parent) && parent.TryGet(out service);
    }

    private bool TryGetNextInHierarchy(out ServiceLocator container)
    {
        if (this == _global)
        {
            container = null;
            return false;
        }

        container = transform.parent != null
            ? transform.parent.GetComponentInParent<ServiceLocator>()
            : null;
        if (container != null)
            return true;

        container = ForSceneOf(this);
        return container != null && container != this;
    }

    private void OnDestroy()
    {
        if (this == _global)
            _global = null;
        else if (_sceneContainers.ContainsValue(this))
            _sceneContainers.Remove(gameObject.scene);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _global = null;
        _sceneContainers = new Dictionary<Scene, ServiceLocator>();
        _tmpSceneGameObjects = new List<GameObject>();
    }
}
