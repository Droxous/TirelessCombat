using System.Runtime.InteropServices;

namespace WrathCombo.Data;

/// <summary>The same as in TirelessCombat/Data/JobGaugeDebugging.cs, but all of it can be filled in.</summary>
[StructLayout(LayoutKind.Explicit)]
public struct TmpBSTGauge
{
    [FieldOffset(0x08)] public byte PlayerTP;
    [FieldOffset(0x09)] public byte BeastTP;
    [FieldOffset(0x0A)] public byte LastBeastTPSpent;
    [FieldOffset(0x0B)] public byte BattleHorn;
    [FieldOffset(0x0C)] public InstinctualAffinity AffinityStatus;
    [FieldOffset(0x0D)] public InstinctualAffinity ActiveAffinity;
    [FieldOffset(0x0E)] public byte Chain;
    [FieldOffset(0x0F)] public byte Kinship;
    [FieldOffset(0x10)] public byte Instinct;

    public byte KinshipBattlehorn => (byte)(this.Kinship & 0x0F);

    public int PetInstinct => this.Instinct & 0x3;

    public int MasterInstinct => (this.Instinct & 0xC) >> 2;
}

public enum InstinctualAffinity : byte
{
    None,
    Volant,
    Rampant,
    Durant,
    Eldritch,
    Sunstrider,
    Moonstalker,
    WaveringHeart,
}
