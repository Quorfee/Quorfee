namespace Workbook.Services;

public record ActorInput(string? Name, string? Description, int? Version = null);
public record ProcessInput(string? Name, string? Description, List<int>? ActorIds, int? Version = null);
public record RequirementInput(string? Title, string? Statement, string? Rationale, string? Priority, string? Status, int? ProcessId, int? Version = null);
public record CommentInput(string? Text);

public record NamedRef(int Id, string Name);

public record ActorView(int Id, string Name, string? Description, int ProcessCount, List<NamedRef> Processes, int Version);
public record ProcessView(int Id, string Name, string? Description, List<NamedRef> Actors, int RequirementCount, int Version);

public record RequirementSummary(string Reference, int Number, string Title, string Priority, string Status, int? ProcessId, string? ProcessName);
public record RequirementView(string Reference, int Number, string Title, string Statement, string? Rationale,
    string Priority, string Status, int? ProcessId, string? ProcessName, int Version);

public record CommentView(int Id, string Text, string Author, DateTime WrittenAt);
public record ChangeDetailView(string Detail, string? Before, string? After);
public record ChangeView(int Id, string ChangedBy, DateTime ChangedAt, bool Created, List<ChangeDetailView> Changes);
