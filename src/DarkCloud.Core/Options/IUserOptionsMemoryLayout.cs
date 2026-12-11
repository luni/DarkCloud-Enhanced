using System.Collections.Generic;

namespace DarkCloud.Core.Options
{
    /// <summary>
    /// Supplies the memory addresses used by <see cref="UserOptionsService"/>.
    /// Addresses are NTSC canonical; the memory backend applies region
    /// translation where supported.
    /// </summary>
    public interface IUserOptionsMemoryLayout
    {
        /// <summary>
        /// Address of the persistence byte for an option inside the save-data
        /// region. A value of 1 means the option is enabled.
        /// </summary>
        long GetPersistenceAddress(UserOption option);

        /// <summary>
        /// Address of the PNACH conditional flag byte for an option, or -1
        /// when the option is applied through direct memory writes instead.
        /// </summary>
        long GetPnachFlagAddress(UserOption option);

        /// <summary>
        /// Address of the music volume/control value overridden by the
        /// mute-all-music option.
        /// </summary>
        long MuteMusicAddress { get; }

        /// <summary>
        /// Addresses of the attack voice sound ids overridden by the
        /// disable-attack-voices option.
        /// </summary>
        IReadOnlyList<long> AttackVoiceAddresses { get; }
    }
}
