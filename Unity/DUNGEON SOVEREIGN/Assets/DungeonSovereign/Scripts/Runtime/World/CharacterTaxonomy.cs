namespace DungeonSovereign.World
{
    /// <summary>
    /// U08 world structure: three sides of the conflict. Legendary characters are not a fourth side;
    /// each one has an individual allegiance, kept separate from its current role (CharacterRole).
    /// Crypt Lords are independent dungeon and domain rulers, not a single political organisation.
    /// </summary>
    public enum ConflictSide { Unaligned = 0, AllianceEquivalent = 1, HordeEquivalent = 2, CryptLords = 3, IndependentBorderLord = 4 }

    /// <summary>
    /// U08 asset production category. UniqueFixed: legendary leaders, unique bosses, story characters (complete authored model,
    /// weapons separate where animation needs it, story/phase variants allowed). CreatureVariants: mobs, elites, beasts, demons,
    /// undead, constructs (complete models or a few designed variants). ModularHero: simulated MMO heroes with races, sexes,
    /// faces, hair, classes and swappable equipment.
    /// </summary>
    public enum CharacterProductionCategory { ModularHero = 0, UniqueFixed = 1, CreatureVariants = 2 }
}
