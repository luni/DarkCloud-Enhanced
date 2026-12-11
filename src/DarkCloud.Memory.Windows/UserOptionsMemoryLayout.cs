using System;
using System.Collections.Generic;
using DarkCloud.Core.Options;

namespace DarkCloud.Memory.Windows
{
    /// <summary>
    /// NTSC-canonical memory layout for the user options. The persistence
    /// bytes live in the save-data region so options travel with the save
    /// file; the PNACH flag bytes live in the mod scratchpad region and are
    /// evaluated continuously by the shipped cheat patches. All addresses are
    /// translated automatically for PAL by the memory backend.
    /// </summary>
    public sealed class UserOptionsMemoryLayout : IUserOptionsMemoryLayout
    {
        public const long PersistenceBaseAddress = 0x21CE4490L;

        public const long WeaponBeepsFlagAddress = 0x21F10028L;
        public const long BattleMusicFlagAddress = 0x21F1002CL;
        public const long WidescreenFlagAddress = 0x21F10030L;
        public const long GraphicsFlagAddress = 0x21F10034L;

        private static readonly long[] AttackVoices = new long[]
        {
            0x20265DBCL, 0x20265DC2L, 0x20265DC8L, 0x20265DCEL,
            0x20265F0CL, 0x20265F12L, 0x2026605CL, 0x20266062L,
            0x202661ACL, 0x202661B8L, 0x202662FCL, 0x20266302L,
            0x20266308L, 0x2026644CL,
        };

        public long GetPersistenceAddress(UserOption option)
        {
            if (!Enum.IsDefined(typeof(UserOption), option))
                throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown user option.");

            // The enum order matches the legacy persistence byte order.
            return PersistenceBaseAddress + (int)option;
        }

        public long GetPnachFlagAddress(UserOption option)
        {
            switch (option)
            {
                case UserOption.ImprovedGraphics: return GraphicsFlagAddress;
                case UserOption.Widescreen: return WidescreenFlagAddress;
                case UserOption.DisableWeaponBeeps: return WeaponBeepsFlagAddress;
                case UserOption.DisableBattleMusic: return BattleMusicFlagAddress;
                case UserOption.DisableAttackVoices:
                case UserOption.MuteAllMusic:
                    return -1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown user option.");
            }
        }

        public long MuteMusicAddress => 0x20299F53L;

        public IReadOnlyList<long> AttackVoiceAddresses => AttackVoices;
    }
}
