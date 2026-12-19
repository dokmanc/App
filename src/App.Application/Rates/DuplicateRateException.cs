using App.Domain;

namespace App.Application.Rates;

/// <summary>
/// Thrown by a repository when the database rejects a write because the rate
/// key already exists. This covers the gap between the service's existence
/// check and the write, which another session can slip through.
/// </summary>
public sealed class DuplicateRateException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DuplicateRateException"/> class.
    /// </summary>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="innerException">The inner exception supplied to the operation.</param>
    public DuplicateRateException(RateKey key, Exception innerException)
        : base(
            $"Rate '{key.Name}' effective {RateRules.Format(key.EffectiveDate)} already exists.",
            innerException)
    {
        this.Key = key;
    }

    /// <summary>
    /// Gets the key used by this component.
    /// </summary>
    public RateKey Key { get; }
}
