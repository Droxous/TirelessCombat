namespace TirelessCombat.Core;

/// <summary>Where the next attack wants the player to stand, for plugins that show it or move the character.</summary>
public readonly record struct PositionalHint
{
    public PositionalDirection Direction { get; init; }
    public uint ActionId { get; init; }
    public int GcdsUntil { get; init; }
    public uint TargetObjectId { get; init; }
    public int ExpiresInMs { get; init; }
    public byte CurrentAngle { get; init; }
    public bool IsSatisfied { get; init; }

    /// <summary>The seven numbers other plugins read, in the order they know.</summary>
    public uint[] ToNumbers() =>
        [(uint)this.Direction, this.ActionId, (uint)this.GcdsUntil, this.TargetObjectId, (uint)this.ExpiresInMs, this.CurrentAngle, this.IsSatisfied ? 1u : 0u];
}
