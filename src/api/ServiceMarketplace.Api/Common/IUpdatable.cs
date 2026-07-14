namespace ServiceMarketplace.Api.Common;

/// <summary>
/// Marks an entity whose <see cref="UpdatedAt"/> is bumped automatically in
/// <c>AppDbContext.SaveChanges</c> on every modification.
/// </summary>
public interface IUpdatable
{
    DateTime UpdatedAt { get; set; }
}
