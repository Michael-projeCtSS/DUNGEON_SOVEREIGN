using System;

namespace DungeonSovereign.Characters
{
    // U07F: item data for modular equipment sets, loot and best-in-slot choices. Values are stable for saves:
    // append new members at the end only.

    public enum ArmorWeight { None = 0, Cloth = 1, Leather = 2, Mail = 3, Plate = 4 }

    public enum WeaponKind
    {
        None = 0, Sword = 1, Axe = 2, Mace = 3, Dagger = 4, Fist = 5, Polearm = 6, Staff = 7, Wand = 8,
        Bow = 9, Crossbow = 10, Shield = 11, OffhandFocus = 12, Greatsword = 13,
    }

    public enum Handedness { None = 0, OneHand = 1, TwoHand = 2, MainHandOnly = 3, OffHandOnly = 4 }

    public enum ItemRarity { Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4 }

    /// <summary>Named sockets on a body. Weapons have one point in hand and one when stowed.</summary>
    public enum AttachmentPoint
    {
        None = 0, HandRight = 1, HandLeft = 2, ForearmLeft = 3, BackTwoHand = 4, BackDiagonal = 5,
        HipLeft = 6, HipRight = 7, Quiver = 8, Head = 9, Spine = 10, ShoulderRight = 11, ShoulderLeft = 12,
    }

    public enum StatId
    {
        Stamina = 0, Strength = 1, Agility = 2, Intellect = 3, Spirit = 4, Armor = 5,
        CriticalStrike = 6, Haste = 7, Mastery = 8, Block = 9, Dodge = 10, SpellPower = 11, AttackPower = 12,
    }

    public enum ClassArchetype
    {
        Warrior = 0, Paladin = 1, Mage = 2, Priest = 3, Hunter = 4, Rogue = 5,
        UndeadWarrior = 6, UndeadMage = 7, SovereignEliteGuard = 8,
    }

    public enum CombatRole { Tank = 0, Healer = 1, MeleeDps = 2, RangedDps = 3, CasterDps = 4 }

    [Serializable]
    public struct StatValue
    {
        public StatId stat;
        public float value;
        public StatValue(StatId stat, float value) { this.stat = stat; this.value = value; }
    }
}
