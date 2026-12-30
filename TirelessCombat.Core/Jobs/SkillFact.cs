namespace TirelessCombat.Core.Jobs;

public enum SkillKind
{
    Weaponskill,
    Spell,
    Ability,
}

public enum SkillShape
{
    One,
    Circle,
    Line,
    Cone,
}

/// <summary>What the rotations take for granted about a skill. The plugin compares it with the game after every patch.</summary>
/// <param name="Level">At which it is learned.</param>
/// <param name="Recast">In seconds.</param>
/// <param name="Range">In yalms. 0 is around the player, 3 is melee.</param>
/// <param name="Radius">In yalms, 0 for one enemy.</param>
public sealed record SkillFact(uint Id, string Name, int Level, SkillKind Kind, float Recast, float Range = 0, float Radius = 0, SkillShape Shape = SkillShape.One, float Cast = 0, int Charges = 1)
{
    /// <summary>What a patch has changed, for the player. Empty if nothing.</summary>
    /// <param name="game">The same skill as the game has it now. Null if it is gone.</param>
    public IEnumerable<string> Changes(SkillFact? game)
    {
        if (game is null)
        {
            yield return $"{this.Name} is gone";
            yield break;
        }

        if (game.Level != this.Level)
            yield return $"{this.Name} is learned at level {game.Level}, not {this.Level}";
        if (Differs(game.Recast, this.Recast))
            yield return $"{this.Name} is ready again after {game.Recast:0.#} s, not {this.Recast:0.#} s";
        if (Differs(game.Cast, this.Cast))
            yield return $"{this.Name} takes {game.Cast:0.#} s to cast, not {this.Cast:0.#} s";
        if (Differs(game.Range, this.Range) || Differs(game.Radius, this.Radius) || game.Shape != this.Shape)
            yield return $"{this.Name} reaches differently than before";
        if (game.Kind != this.Kind)
            yield return $"{this.Name} is another kind of skill now";
    }

    private static bool Differs(float a, float b) => Math.Abs(a - b) > 0.05f;
}

/// <summary>Where a rotation comes from.</summary>
/// <param name="Patch">Of the game, for which it was checked.</param>
/// <param name="Notes">Where the sources disagree, and what isn't known.</param>
public sealed record Sources(string Job, string Patch, string[] From, string[] Notes);
