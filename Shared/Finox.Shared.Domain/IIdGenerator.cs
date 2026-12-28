namespace Finox.Shared.Domain;

/// <summary>
/// Generates time-ordered unique GUIDv7 identifiers for created entities.
/// Avoids B-tree page-split fragmentation in PostgreSQL while remaining standard UUIDs.
/// </summary>
public interface IIdGenerator
{
    Guid NewId();
}

/// <summary>
/// Default collision-resistant implementation emitting RFC 9562 UUIDv7 values.
/// </summary>
public sealed class GuidIdGenerator : IIdGenerator
{
    public Guid NewId() => Guid.CreateVersion7();
}
