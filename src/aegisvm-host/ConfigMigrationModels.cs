namespace AegisVM.Host;

public sealed record ConfigMigrationReport(
    DateTimeOffset TimestampUtc,
    int FromSchemaVersion,
    int ToSchemaVersion,
    IReadOnlyList<string> AppliedSteps,
    string? BackupPath,
    IReadOnlyList<string> Messages)
{
    public bool Changed => AppliedSteps.Count > 0 || FromSchemaVersion != ToSchemaVersion;
}
