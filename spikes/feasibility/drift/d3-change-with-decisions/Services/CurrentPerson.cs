namespace Workbook.Services;

/// <summary>The name of the person using this browser window (one per Blazor circuit).</summary>
public class CurrentPerson
{
    public string? Name { get; private set; }
    public event Action? Changed;

    public void Set(string? name)
    {
        Name = name;
        Changed?.Invoke();
    }
}
