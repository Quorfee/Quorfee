namespace Workbook.Services;

/// <summary>The name of the person using this browser tab's connection to the screens.</summary>
public class UserState
{
    public Guid? SessionId { get; set; }
    public string? Name { get; set; }
    public bool Loaded { get; set; }
    public event Action? Changed;
    public void NotifyChanged() => Changed?.Invoke();
}
