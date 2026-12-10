using Xunit;

namespace DarkCloudEnhancedMod.IntegrationTests
{
    public class PlayerWeaponTests
    {
        [Fact]
        public void GetCurrentWeaponStats_ReadDistinctStatAddresses()
        {
            byte[] ram = SnapshotTestHelper.CreateEmptyRam();
            const int attackOffset = 0x1EA7594;
            const int enduranceOffset = 0x1EA7596;
            const int speedOffset = 0x1EA7598;

            ram[attackOffset] = 0x34;
            ram[attackOffset + 1] = 0x12;
            ram[enduranceOffset] = 0x96;
            ram[speedOffset] = 0x58;

            SnapshotTestHelper.UseSnapshot(ram);

            Assert.Equal(0x1234, Player.Weapon.GetCurrentWeaponAttack());
            Assert.Equal(0x96, Player.Weapon.GetCurrentWeaponEndurance());
            Assert.Equal(0x58, Player.Weapon.GetCurrentWeaponSpeed());
        }
    }
}
