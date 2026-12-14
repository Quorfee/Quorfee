using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace QfWorkbook.Services;

/// <summary>The name of the person using this browser tab; remembered in the browser.</summary>
public class PersonState(ProtectedLocalStorage storage)
{
    private const string Key = "qf-person";

    public string? Name { get; private set; }
    public bool Loaded { get; private set; }
    public event Action? Changed;

    public async Task LoadAsync()
    {
        try
        {
            var r = await storage.GetAsync<string>(Key);
            Name = r.Success ? Workbook.CleanPersonName(r.Value) : null;
        }
        catch
        {
            Name = null; // unreadable (for example, from an older key); ask again
        }
        Loaded = true;
        Changed?.Invoke();
    }

    public async Task SetAsync(string name)
    {
        Name = Workbook.CleanPersonName(name);
        if (Name != null) await storage.SetAsync(Key, Name);
        Changed?.Invoke();
    }

    public async Task ForgetAsync()
    {
        Name = null;
        await storage.DeleteAsync(Key);
        Changed?.Invoke();
    }
}
