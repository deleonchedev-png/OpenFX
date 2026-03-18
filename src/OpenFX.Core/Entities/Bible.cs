namespace OpenFX.Core.Entities;

public sealed class Bible
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Language { get; set; } = "es";
}
