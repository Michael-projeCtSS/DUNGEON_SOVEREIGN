namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Working equipment slot list (ART-004 / U01). Body, race identity and equipment are separate layers:
    /// a race base mesh never contains armour; every slot item is an independent mesh fitted per anatomy family.
    /// </summary>
    public enum EquipmentSlot
    {
        Head = 0,
        Shoulders = 1,
        Chest = 2,
        Hands = 3,
        Wrists = 4,
        Waist = 5,
        Legs = 6,
        Feet = 7,
        Back = 8,
        MainHand = 9,
        OffHand = 10,
    }

    /// <summary>Anatomy families decide which fitted variant of an armour piece a body needs.</summary>
    public enum AnatomyFamily
    {
        Humanoid = 0,       // human proportions
        Massive = 1,        // orc: wide shoulders, short heavy legs
        Gaunt = 2,          // undead: thin, long limbs, exposed bone
        Digitigrade = 3,    // werewolf: muzzle, mane, digitigrade legs, claws
    }

    /// <summary>Rest pose recorded for later rigging and retargeting checks.</summary>
    public enum RestPose
    {
        TPose = 0,
        APose = 1,
        Irregular = 2,
    }
}
