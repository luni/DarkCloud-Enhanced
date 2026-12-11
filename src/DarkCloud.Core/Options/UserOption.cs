namespace DarkCloud.Core.Options
{
    /// <summary>
    /// User-facing toggleable options. The numeric values match the legacy
    /// persistence byte order starting at the options base address in the
    /// save-data region.
    /// </summary>
    public enum UserOption
    {
        ImprovedGraphics = 0,
        Widescreen = 1,
        DisableWeaponBeeps = 2,
        DisableBattleMusic = 3,
        DisableAttackVoices = 4,
        MuteAllMusic = 5,
    }
}
