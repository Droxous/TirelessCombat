namespace Dalamud.Game.ClientState.JobGauge.Enums;

public enum DeliriumStep
{
    ScarletDelirium = 0,
    Comeuppance = 1,
    Torcleaver = 2,
}

public enum DismissedFairy : byte
{
    Eos = 6,
    Selene = 7,
}

public enum Mudras : byte
{
    Ten = 1,
    Chi = 2,
    Jin = 3,
}

public enum PetGlam : byte
{
    None = 0,
    Emerald = 1,
    Topaz = 2,
    Ruby = 3,
    Carbuncle = 4,
    Ifrit = 5,
    Titan = 6,
    Garuda = 7,
}

public enum SummonAttunement
{
    None = 0,
    Ifrit = 1,
    Titan = 2,
    Garuda = 3,
}

public enum SummonPet : byte
{
    None = 0,
    Carbuncle = 23,
}

public enum BeastChakra : byte
{
    None = 0,
    OpoOpo = 1,
    Raptor = 2,
    Coeurl = 3,
}

[Flags]
public enum CanvasFlags : byte
{
    Pom = 1,
    Wing = 2,
    Claw = 4,
    Maw = 8,
    Weapon = 16,
    Landscape = 32,
}

public enum CardType
{
    None = 0,
    Balance = 1,
    Bole = 2,
    Arrow = 3,
    Spear = 4,
    Ewer = 5,
    Spire = 6,
    Lord = 7,
    Lady = 8,
}

[Flags]
public enum CreatureFlags : byte
{
    Pom = 1,
    Wings = 2,
    Claw = 4,
    MooglePortait = 16,
    MadeenPortrait = 32,
}

public enum DrawType : byte
{
    Astral = 0,
    Umbral = 1,
}

public enum DreadCombo : byte
{
    Dreadwinder = 1,
    HuntersCoil = 2,
    SwiftskinsCoil = 3,
    PitOfDread = 4,
    HuntersDen = 5,
    SwiftskinsDen = 6,
}

public enum Kaeshi : byte
{
    Higanbana = 1,
    Goken = 2,
    Setsugekka = 3,
    Namikiri = 4,
}

[Flags]
public enum Nadi : byte
{
    Lunar = 1,
    Solar = 2,
}

[Flags]
public enum Sen : byte
{
    None = 0,
    Setsu = 1,
    Getsu = 2,
    Ka = 4,
}

public enum SerpentCombo : byte
{
    DeathRattle = 1,
    LastLash = 2,
    FirstLegacy = 3,
    SecondLegacy = 4,
    ThirdLegacy = 5,
    FourthLegacy = 6,
}

[Flags]
public enum Song : byte
{
    None = 0,
    MagesBallad = 1,
    ArmysPaeon = 2,
    WanderersMinuet = 3,
    MagesBalladLastPlayed = 4,
    ArmysPaeonLastPlayed = 8,
    WanderersMinuetLastPlayed = 12,
    MagesBalladCoda = 16,
    ArmysPaeonCoda = 32,
    WanderersMinuetCoda = 64,
}

[Flags]
public enum AetherFlags : byte
{
    None = 0,
    Aetherflow1 = 1,
    Aetherflow2 = 2,
    Aetherflow = 3,
    PhoenixPrimed = 4,
    SolarBahamutFirstPrimed = 8,
    SolarBahamutSecondPrimed = 12,
    IfritReady = 32,
    TitanReady = 64,
    GarudaReady = 128,
}
