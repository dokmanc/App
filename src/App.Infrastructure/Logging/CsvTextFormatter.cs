using System.Globalization;
using System.Text;
using Serilog.Events;
using Serilog.Formatting;

namespace App.Infrastructure.Logging;

public sealed class CsvTextFormatter : ITextFormatter
{
    public const string Header = "Timestamp,Level,Message,Exception,SourceContext,Sql,ElapsedSeconds,Parameters,CallerMethod,CallerFile,CallerLine,RequestId,SessionId,Commit";

    public void Format(LogEvent logEvent, TextWriter output)
    {
        TryWriteHeader(output);

        //0
        output.Write(Escape(logEvent.Timestamp.ToString("o", CultureInfo.InvariantCulture))); //Keep the ISO 8601 format in CSV ("o") because it includes timezone offset (-04:00) — no ambiguity
        output.Write(',');

        //1
        output.Write(Escape(logEvent.Level.ToString()));
        output.Write(',');

        //2     
        output.Write(Escape(logEvent.RenderMessage(CultureInfo.InvariantCulture)));
        output.Write(',');
        
        //3
        output.Write(Escape(logEvent.Exception?.ToString()));
        output.Write(',');
        
        //4
        output.Write(Escape(GetScalar(logEvent, "SourceContext")));
        output.Write(',');

        //5
        output.Write(Escape(GetScalar(logEvent, "Sql")));
        output.Write(',');

        //6
        output.Write(Escape(GetScalar(logEvent, "ElapsedSeconds")));
        output.Write(',');

        //7
        output.Write(Escape(GetScalar(logEvent, "Parameters")));
        output.Write(',');

        //8
        output.Write(Escape(GetScalar(logEvent, "CallerMethod")));
        output.Write(',');

        //9
        output.Write(Escape(GetScalar(logEvent, "CallerFile")));
        output.Write(',');

        //10
        output.Write(Escape(GetScalar(logEvent, "CallerLine")));
        output.Write(',');

        //11
        output.Write(Escape(GetScalar(logEvent, "RequestId")));
        output.Write(',');

        //12
        output.Write(Escape(GetScalar(logEvent, "SessionId")));
        output.Write(',');

        //13
        output.Write(Escape(GetScalar(logEvent, "Commit")));
        output.WriteLine();
    }



    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var needsQuotes = false;

        foreach (var ch in value)
        {
            if (ch is ',' or '"' or '\r' or '\n')
            {
                needsQuotes = true;
                break;
            }
        }

        if (!needsQuotes)
        {
            return value;
        }

        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');

        foreach (var ch in value)
        {
            if (ch == '"')
            {
                builder.Append('"');
            }

            builder.Append(ch);
        }

        builder.Append('"');
        return builder.ToString();
    }


    private static void TryWriteHeader(TextWriter output)
    {
        if (output is StreamWriter streamWriter &&
            streamWriter.BaseStream.CanSeek &&
            streamWriter.BaseStream.Position == 0)
        {
            output.WriteLine(Header);
        }
    }


    private static string? GetScalar(LogEvent logEvent, string propertyName)
    {
        if (!logEvent.Properties.TryGetValue(propertyName, out var value))
        {
            return null;
        }

        if (value is ScalarValue scalar)
        {
            return scalar.Value?.ToString();
        }

        return value.ToString().Trim('"');
    }
}
