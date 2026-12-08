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
        Ammunition = 11,    // U07F: quiver or bolt case, worn with a bow or crossbow next to the cloak
    }

    /// <summary>
    /// Technical anatomy families (U02 working list). They decide skeleton proportions, which fitted variant of an
    /// armour piece a body needs and whether Unity Humanoid retargeting applies. Values are stable for saves.
    /// </summary>
    public enum AnatomyFamily
    {
        Humanoid = 0,       // standard humanoid: human, high elf
        Massive = 1,        // heavy humanoid: orc, ogre
        Gaunt = 2,          // undead: thin, long limbs, exposed bone (standard skeleton, own fit)
        Digitigrade = 3,    // beast/digitigrade: werewolf, minotaur hooves (generic rig, no Humanoid avatar)
        Short = 4,          // short humanoid: dwarf, goblin, gnome
        Slender = 5,        // slender humanoid: dark elf, troll (long limbs, hunched)
    }

    /// <summary>Body variant sex. Female bodies are separate models, never a scaled copy of the male body.</summary>
    public enum BodySex
    {
        Male = 0,
        Female = 1,
    }

    /// <summary>How an equipment or appearance mesh follows the body.</summary>
    public enum AttachmentMode
    {
        RigidBone = 0,  // one bone drives the whole mesh (helmet, pauldron, weapon, shield, hair cap)
        Skinned = 1,    // vertex weights on the shared skeleton (breastplate, trousers, cloak)
    }

    /// <summary>Body regions that an item can cover; covered appearance parts are hidden.</summary>
    [System.Flags]
    public enum BodyCoverage
    {
        None = 0,
        Hair = 1,
        FacialHair = 2,
        Ears = 4,
        Torso = 8,
        Arms = 16,
        Legs = 32,
        Feet = 64,
        Hands = 128,
    }

    /// <summary>Kinds of swappable appearance parts.</summary>
    public enum AppearanceKind
    {
        Hair = 0,
        FacialHair = 1,
        Face = 2,
        Marking = 3,    // scars, tattoos (future: decal/texture layer)
    }

    /// <summary>Rest pose recorded for later rigging and retargeting checks.</summary>
    public enum RestPose
    {
        TPose = 0,
        APose = 1,
        Irregular = 2,
    }
}
