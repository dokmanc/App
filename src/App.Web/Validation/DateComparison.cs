namespace App.Web.Validation;

/// <summary>
/// Ordering applied by <see cref="DateCompareAttribute"/> between two dates.
/// </summary>
public enum DateComparison
{
    /// <summary>
    /// The value must equal the other date.
    /// </summary>
    Equal,

    /// <summary>
    /// The value must differ from the other date.
    /// </summary>
    NotEqual,

    /// <summary>
    /// The value must be later than the other date.
    /// </summary>
    GreaterThan,

    /// <summary>
    /// The value must be later than or equal to the other date.
    /// </summary>
    GreaterThanOrEqual,

    /// <summary>
    /// The value must be earlier than the other date.
    /// </summary>
    LessThan,

    /// <summary>
    /// The value must be earlier than or equal to the other date.
    /// </summary>
    LessThanOrEqual,
}
