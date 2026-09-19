namespace RazorApp.Infrastructure.Data;

/// <summary>
/// Marks an assembly whose methods should be treated as the SQL call site when
/// <see cref="LoggingDbCommand"/> walks the stack. Apply to projects that run
/// queries (repositories), not to the product name prefix of the assembly.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class SqlCallerAttribute : Attribute;
