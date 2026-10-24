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
    public DuplicateRateException(RateKey key, Exception innerException)
        : base(
            $"Rate '{key.Name}' effective {RateRules.Format(key.EffectiveDate)} already exists.",
            innerException)
    {
        Key = key;
    }

    /// <summary>
    /// Gets the k ey produced by this duplicate rate exception.
    /// </summary>
    public RateKey Key { get; }
}
