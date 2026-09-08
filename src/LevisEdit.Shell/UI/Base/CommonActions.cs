using System;
using System.Threading.Tasks;
using LevisEdit.Document;
using LevisEdit.Shell.Core;

namespace LevisEdit.Shell.UI.Base;

/// <summary>
/// This class is a collection of common actions involving the UI that are
/// generally needed by more than just a single component.
/// </summary>
public static class CommonActions
{
    public static LevisDocument NewDocument()
    {
        return CoreApplication.Instance.DocumentManager.Create();
    }

    public static async Task<bool> SaveAsync()
    {
        throw new NotImplementedException();
    }

    public static async Task<bool> SaveAllAsync()
    {
        throw new NotImplementedException();
    }
}
