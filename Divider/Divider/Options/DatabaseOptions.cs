namespace Divider.Options;

/// <summary>
/// Connection string do banco, lida de "ConnectionStrings:DefaultConnection".
/// </summary>
public sealed class DatabaseOptions
{
    public const string ConnectionStringName = "DefaultConnection";

    public string ConnectionString { get; set; } = string.Empty;
}
