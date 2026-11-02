D:\Temp2\App\copilot-instructions.md


# Copilot Instructions

## Prefer explicit declaration types

When declaring a variable, write the type on the declaration. Do not use `var` when the type has a name you can write. That includes locals, `foreach` variables, `using` declarations, and `out` parameters.

```csharp
// Bad
var files = new List<LogFileSize>(16);
foreach (var file in files)
{
    Save(file);
}

// Good
List<LogFileSize> files = new(16);
foreach (LogFileSize file in files)
{
    Save(file);
}
```

Keep `var` when the type has no name you can write, as with anonymous types.

```csharp
var row = new { Name = file.Name, Length = file.Length };
```


## Instance field naming

Do not prefix instance or static fields with an underscore. Use camelCase field names and refer to them with `this.` inside the type.

```csharp
// Bad
private readonly IDbConnectionFactory _connectionFactory;

public RateRepository(IDbConnectionFactory connectionFactory)
{
    _connectionFactory = connectionFactory;
}

// Good
private readonly IDbConnectionFactory connectionFactory;

public RateRepository(IDbConnectionFactory connectionFactory)
{
    this.connectionFactory = connectionFactory;
    this.connectionFactory.OpenConnectionAsync();
}
```

## Blank line before if and loops

When generating or editing C#, put a blank line before an `if`, `for`, `foreach`, `while`, or `do` that follows another statement in the same block.

Do not add that blank line when the if or loop is the first statement in the block. Do not insert a blank line between `else` and `if` in `else if`.

```csharp
// Bad
int count = items.Count;

if (count == 0)
{
    return;
}
foreach (var item in items)
{
    Save(item);
}

// Good
int count = items.Count;

if (count == 0)
{
    return;
}

foreach (int item in items)
{
    Save(item);
}
```

## Blank lines around multiline statements

When generating or editing C#, add a blank line before and after a multiline statement when it appears between other statements in the same block.

Do not add a leading blank line when the multiline statement is the first statement in the block. Do not add a trailing blank line when the multiline statement is the last statement in the block.

```csharp
// Bad
LogEntry entry = GetEntry();
using JsonDocument document = JsonDocument.Parse(
    """
    {
      "a": 1
    }
    """);
Save(entry, document);

// Good
LogEntry entry = GetEntry();

using JsonDocument document = JsonDocument.Parse(
    """
    {
      "a": 1
    }
    """);

Save(entry, document);
```

## Title Case for UI text

Use Title Case for visible UI text: button text, labels, column headings, panel headings, and menu items. Capitalize the first letter of every word, including the second word in a two-word heading.

Keep acronyms in all caps (`SQL`, `CSV`, `JSON`). Do not change the casing of field names shown as data, such as `SessionId` or `RequestPath`. Do not capitalize small words like "of", "and" and "the".

```html
<!-- Bad -->
<summary>Request scope</summary>
<button>Download as csv</button>

<!-- Good -->
<summary>Request Scope</summary>
<button>Download as CSV</button>