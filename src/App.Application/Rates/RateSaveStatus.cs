namespace App.Application.Rates;

/// <summary>
/// Identifies the available rate save status values.
/// </summary>
public enum RateSaveStatus
{
    /// <summary>
    /// The success option.
    /// </summary>
    Success,

    /// <summary>A business rule or a duplicate key refused the values.</summary>
    Invalid,

    /// <summary>Another session saved the row after this form loaded it.</summary>
    Conflict,

    /// <summary>The row is gone, so there is nothing left to save.</summary>
    Missing,

    /// <summary>Anything unexpected; the detail is in the log, not the message.</summary>
    Failed,
}
