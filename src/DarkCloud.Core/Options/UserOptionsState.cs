using System;

namespace DarkCloud.Core.Options
{
    /// <summary>
    /// Immutable snapshot of the six user option flags.
    /// </summary>
    public sealed class UserOptionsState
    {
        public static readonly UserOptionsState AllOff = new UserOptionsState(false, false, false, false, false, false);

        public UserOptionsState(
            bool improvedGraphics,
            bool widescreen,
            bool disableWeaponBeeps,
            bool disableBattleMusic,
            bool disableAttackVoices,
            bool muteAllMusic)
        {
            ImprovedGraphics = improvedGraphics;
            Widescreen = widescreen;
            DisableWeaponBeeps = disableWeaponBeeps;
            DisableBattleMusic = disableBattleMusic;
            DisableAttackVoices = disableAttackVoices;
            MuteAllMusic = muteAllMusic;
        }

        public bool ImprovedGraphics { get; }
        public bool Widescreen { get; }
        public bool DisableWeaponBeeps { get; }
        public bool DisableBattleMusic { get; }
        public bool DisableAttackVoices { get; }
        public bool MuteAllMusic { get; }

        public bool IsSet(UserOption option)
        {
            switch (option)
            {
                case UserOption.ImprovedGraphics: return ImprovedGraphics;
                case UserOption.Widescreen: return Widescreen;
                case UserOption.DisableWeaponBeeps: return DisableWeaponBeeps;
                case UserOption.DisableBattleMusic: return DisableBattleMusic;
                case UserOption.DisableAttackVoices: return DisableAttackVoices;
                case UserOption.MuteAllMusic: return MuteAllMusic;
                default: throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown user option.");
            }
        }

        public UserOptionsState With(UserOption option, bool value)
        {
            return new UserOptionsState(
                option == UserOption.ImprovedGraphics ? value : ImprovedGraphics,
                option == UserOption.Widescreen ? value : Widescreen,
                option == UserOption.DisableWeaponBeeps ? value : DisableWeaponBeeps,
                option == UserOption.DisableBattleMusic ? value : DisableBattleMusic,
                option == UserOption.DisableAttackVoices ? value : DisableAttackVoices,
                option == UserOption.MuteAllMusic ? value : MuteAllMusic);
        }
    }
}
