namespace GmlEdge.Core.Zfe;

/// <summary>What a new GPS point changes (EN-02, FR-003, FR-004, FR-005).</summary>
public enum ZoneEvent
{
    /// <summary>Nothing to report.</summary>
    None,

    /// <summary>The truck comes close to the zone.</summary>
    Approach,

    /// <summary>The truck enters the zone.</summary>
    Entry,

    /// <summary>The truck leaves the zone.</summary>
    Exit,
}
