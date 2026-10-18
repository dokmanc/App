namespace App.Application.Logging;

using System.Web;

public sealed record LogEntryDto(
    DateTimeOffset Timestamp,       //0
    string Level,                   //1
    string Message,                 //2
    string? Exception,              //3
    string? SourceContext,          //4        
    string? Sql,                    //5
    double? ElapsedSeconds,         //6
    string? Parameters,             //7
    string? CallerMethod,           //8
    string? CallerFile,             //9
    int? CallerLine,                //10
    string? RequestId,              //11
    string? SessionId,              //12
    string? Commit,                 //13
    IReadOnlyDictionary<string, string> Extras)
{

}
