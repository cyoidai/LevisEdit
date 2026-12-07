using System;

namespace LevisEdit.Shell.Core;

/// <summary>
/// Singleton class that is responsible for managing the state of the
/// application and providing access to various services and managers. Minimize
/// calling this class directly, instead prefer dependency injection of
/// services you need.
/// </summary>
public class CoreApplication : IDisposable
{
    private static CoreApplication? s_instance = null;
    public static string ApplicationName { get; set; } = "LevisEdit";

    private readonly DocumentManager m_documentManager;

    public static CoreApplication Instance
    {
        get
        {
            if (s_instance is null)
                s_instance = new CoreApplication();
            return s_instance;
        }
    }

    protected CoreApplication()
    {
        m_documentManager = new DocumentManager();
    }

    public DocumentManager DocumentManager => m_documentManager;

    public void Dispose()
    {
        m_documentManager.Dispose();
        s_instance = null;
    }
}
