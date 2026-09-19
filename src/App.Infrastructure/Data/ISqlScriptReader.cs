namespace App.Infrastructure.Data;

public interface ISqlScriptReader
{
    string Read(string storeName, string scriptName);
}
