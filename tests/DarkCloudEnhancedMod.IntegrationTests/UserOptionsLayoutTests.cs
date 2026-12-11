using DarkCloud.Core.Options;
using DarkCloud.Memory.Windows;
using Xunit;

namespace DarkCloudEnhancedMod.IntegrationTests
{
    public class UserOptionsLayoutTests
    {
        private readonly UserOptionsMemoryLayout _layout = new UserOptionsMemoryLayout();

        [Fact]
        public void PersistenceAddressesMatchLegacyByteOrder()
        {
            Assert.Equal(0x21CE4490L, _layout.GetPersistenceAddress(UserOption.ImprovedGraphics));
            Assert.Equal(0x21CE4491L, _layout.GetPersistenceAddress(UserOption.Widescreen));
            Assert.Equal(0x21CE4492L, _layout.GetPersistenceAddress(UserOption.DisableWeaponBeeps));
            Assert.Equal(0x21CE4493L, _layout.GetPersistenceAddress(UserOption.DisableBattleMusic));
            Assert.Equal(0x21CE4494L, _layout.GetPersistenceAddress(UserOption.DisableAttackVoices));
            Assert.Equal(0x21CE4495L, _layout.GetPersistenceAddress(UserOption.MuteAllMusic));
        }

        [Fact]
        public void PnachFlagAddressesMatchShippedPatches()
        {
            Assert.Equal(0x21F10034L, _layout.GetPnachFlagAddress(UserOption.ImprovedGraphics));
            Assert.Equal(0x21F10030L, _layout.GetPnachFlagAddress(UserOption.Widescreen));
            Assert.Equal(0x21F10028L, _layout.GetPnachFlagAddress(UserOption.DisableWeaponBeeps));
            Assert.Equal(0x21F1002CL, _layout.GetPnachFlagAddress(UserOption.DisableBattleMusic));
        }

        [Fact]
        public void DirectWriteOptionsHaveNoPnachFlag()
        {
            Assert.Equal(-1L, _layout.GetPnachFlagAddress(UserOption.DisableAttackVoices));
            Assert.Equal(-1L, _layout.GetPnachFlagAddress(UserOption.MuteAllMusic));
        }

        [Fact]
        public void DirectWriteAddressesMatchLegacyValues()
        {
            Assert.Equal(0x20299F53L, _layout.MuteMusicAddress);
            Assert.Equal(14, _layout.AttackVoiceAddresses.Count);
            Assert.Equal(0x20265DBCL, _layout.AttackVoiceAddresses[0]);
            Assert.Equal(0x2026644CL, _layout.AttackVoiceAddresses[13]);
        }
    }
}
