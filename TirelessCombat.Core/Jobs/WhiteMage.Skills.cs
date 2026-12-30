using static TirelessCombat.Core.Jobs.SkillKind;
using static TirelessCombat.Core.Jobs.SkillShape;

namespace TirelessCombat.Core.Jobs;

public sealed partial class WhiteMage
{
    public const uint
        Stone = 119,
        Cure = 120,
        Aero = 121,
        Medica = 124,
        StoneII = 127,
        CureIII = 131,
        AeroII = 132,
        MedicaII = 133,
        CureII = 135,
        PresenceOfMind = 136,
        Regen = 137,
        Holy = 139,
        Benediction = 140,
        StoneIII = 3568,
        Asylum = 3569,
        Tetragrammaton = 3570,
        Assize = 3571,
        ThinAir = 7430,
        StoneIV = 7431,
        DivineBenison = 7432,
        PlenaryIndulgence = 7433,
        AfflatusSolace = 16531,
        Dia = 16532,
        Glare = 16533,
        AfflatusRapture = 16534,
        AfflatusMisery = 16535,
        Temperance = 16536,
        GlareIII = 25859,
        HolyIII = 25860,
        Aquaveil = 25861,
        LiturgyOfTheBell = 25862,
        GlareIV = 37009,
        MedicaIII = 37010,
        DivineCaress = 37011;

    public const uint
        HasAero = 143,
        HasAeroII = 144,
        HasMedicaII = 150,
        HasPresenceOfMind = 157,
        HasRegen = 158,
        HasThinAir = 1217,
        HasDivineBenison = 1218,
        HasPlenary = 1219,
        HasDia = 1871,
        HasTemperance = 1872,
        HasAsylum = 1911,
        HasAquaveil = 2708,
        HasLiturgy = 2709,
        HasSacredSight = 3879,
        HasMedicaIII = 3880,
        HasDivineGrace = 3881,
        HasDivineCaress = 3903;

    public static readonly SkillFact[] Facts =
    [
        .. Role.Magic,
        new(Stone, "Stone", 1, Spell, 2.5f, 25, Cast: 1.5f),
        new(Cure, "Cure", 2, Spell, 2.5f, 30, Cast: 1.5f),
        new(Aero, "Aero", 4, Spell, 2.5f, 25),
        new(Medica, "Medica", 10, Spell, 2.5f, 0, 20, Circle, 2),
        new(StoneII, "Stone II", 18, Spell, 2.5f, 25, Cast: 1.5f),
        new(CureII, "Cure II", 30, Spell, 2.5f, 30, Cast: 2),
        new(PresenceOfMind, "Presence of Mind", 30, Ability, 120),
        new(Regen, "Regen", 35, Spell, 2.5f, 30),
        new(CureIII, "Cure III", 40, Spell, 2.5f, 30, 10, Circle, 2),
        new(Holy, "Holy", 45, Spell, 2.5f, 0, 8, Circle, 1.5f),
        new(AeroII, "Aero II", 46, Spell, 2.5f, 25),
        new(MedicaII, "Medica II", 50, Spell, 2.5f, 0, 20, Circle, 2),
        new(Benediction, "Benediction", 50, Ability, 180, 30),
        new(Asylum, "Asylum", 52, Ability, 90, 30, 15, Circle),
        new(AfflatusSolace, "Afflatus Solace", 52, Spell, 2.5f, 30),
        new(StoneIII, "Stone III", 54, Spell, 2.5f, 25, Cast: 1.5f),
        new(Assize, "Assize", 56, Ability, 40, 0, 20, Circle),
        new(ThinAir, "Thin Air", 58, Ability, 60, Charges: 2),
        new(Tetragrammaton, "Tetragrammaton", 60, Ability, 60, 30),
        new(StoneIV, "Stone IV", 64, Spell, 2.5f, 25, Cast: 1.5f),
        new(DivineBenison, "Divine Benison", 66, Ability, 30, 30),
        new(PlenaryIndulgence, "Plenary Indulgence", 70, Ability, 60, 0, 30, Circle),
        new(Dia, "Dia", 72, Spell, 2.5f, 25),
        new(Glare, "Glare", 72, Spell, 2.5f, 25, Cast: 1.5f),
        new(AfflatusMisery, "Afflatus Misery", 74, Spell, 2.5f, 25, 5, Circle),
        new(AfflatusRapture, "Afflatus Rapture", 76, Spell, 2.5f, 0, 20, Circle),
        new(Temperance, "Temperance", 80, Ability, 120),
        new(GlareIII, "Glare III", 82, Spell, 2.5f, 25, Cast: 1.5f),
        new(HolyIII, "Holy III", 82, Spell, 2.5f, 0, 8, Circle, 1.5f),
        new(Aquaveil, "Aquaveil", 86, Ability, 60, 30),
        new(LiturgyOfTheBell, "Liturgy of the Bell", 90, Ability, 180, 30, 1, Circle),
        new(GlareIV, "Glare IV", 92, Spell, 2.5f, 25, 5, Circle),
        new(MedicaIII, "Medica III", 96, Spell, 2.5f, 0, 20, Circle, 2),
        new(DivineCaress, "Divine Caress", 100, Ability, 1, 0, 30, Circle),
    ];

    public static readonly Sources Sources = new("White Mage and Conjurer", "7.58",
    [
        "Data of the game itself (patch 7.58), for levels, recast times, traits and strength at level 100",
        "Consolegameswiki, for the strength below level 100",
    ],
    [
    ]);
}
