using System;
using System.Collections.Generic;
using DarkCloud.Core.Options;
using DarkCloud.Memory.Abstractions;
using Xunit;

namespace DarkCloud.Core.Tests.Options
{
    public class UserOptionsServiceTests
    {
        private const long PersistenceBase = 0x100L;
        private const long GraphicsFlag = 0x200L;
        private const long WidescreenFlag = 0x204L;
        private const long BeepsFlag = 0x208L;
        private const long BattleMusicFlag = 0x20CL;
        private const long MuteMusic = 0x300L;
        private const long AttackVoice0 = 0x400L;

        private static readonly long[] AttackVoices =
        {
            AttackVoice0, 0x402L, 0x404L,
        };

        private static InMemoryGameMemory CreateMemory()
        {
            return new InMemoryGameMemory(0x0, 0x1000, processId: 42);
        }

        private static void WriteByte(InMemoryGameMemory memory, long address, byte value)
        {
            memory.TryWrite(address, new[] { value }, 0, 1);
        }

        private static byte ReadByte(InMemoryGameMemory memory, long address)
        {
            var buffer = new byte[1];
            memory.TryRead(address, buffer, 0, 1);
            return buffer[0];
        }

        private static void WriteUInt16(InMemoryGameMemory memory, long address, ushort value)
        {
            memory.TryWrite(address, new[] { (byte)(value & 0xFF), (byte)((value >> 8) & 0xFF) }, 0, 2);
        }

        private static ushort ReadUInt16(InMemoryGameMemory memory, long address)
        {
            var buffer = new byte[2];
            memory.TryRead(address, buffer, 0, 2);
            return (ushort)(buffer[0] | (buffer[1] << 8));
        }

        [Fact]
        public void TryApplyFromMemory_WritesPnachFlagsFromPersistenceBytes()
        {
            var memory = CreateMemory();
            WriteByte(memory, PersistenceBase + 0, 1); // graphics
            WriteByte(memory, PersistenceBase + 1, 0); // widescreen
            WriteByte(memory, PersistenceBase + 2, 1); // beeps
            WriteByte(memory, PersistenceBase + 3, 0); // battle music

            var service = new UserOptionsService(new FakeLayout());

            bool applied = service.TryApplyFromMemory(memory, out UserOptionsState state);

            Assert.True(applied);
            Assert.True(state.ImprovedGraphics);
            Assert.False(state.Widescreen);
            Assert.True(state.DisableWeaponBeeps);
            Assert.False(state.DisableBattleMusic);
            Assert.Equal(1, ReadByte(memory, GraphicsFlag));
            Assert.Equal(0, ReadByte(memory, WidescreenFlag));
            Assert.Equal(1, ReadByte(memory, BeepsFlag));
            Assert.Equal(0, ReadByte(memory, BattleMusicFlag));
        }

        [Fact]
        public void TryApplyFromMemory_RaisesOptionsAppliedEvent()
        {
            var memory = CreateMemory();
            WriteByte(memory, PersistenceBase + 1, 1);

            var service = new UserOptionsService(new FakeLayout());
            UserOptionsState raised = null;
            service.OptionsApplied += (sender, state) => raised = state;

            bool applied = service.TryApplyFromMemory(memory, out _);

            Assert.True(applied);
            Assert.NotNull(raised);
            Assert.True(raised.Widescreen);
        }

        [Fact]
        public void TrySetOption_WritesPersistenceByteAndFlag()
        {
            var memory = CreateMemory();
            var service = new UserOptionsService(new FakeLayout());

            bool result = service.TrySetOption(memory, UserOption.Widescreen, true);

            Assert.True(result);
            Assert.Equal(1, ReadByte(memory, PersistenceBase + 1));
            Assert.Equal(1, ReadByte(memory, WidescreenFlag));
        }

        [Fact]
        public void MuteAllMusic_WhenEnabled_WritesZero_AndRestoresCapturedOriginalWhenDisabled()
        {
            var memory = CreateMemory();
            WriteUInt16(memory, MuteMusic, 25637);

            var service = new UserOptionsService(new FakeLayout());

            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, true));
            Assert.Equal(0, ReadUInt16(memory, MuteMusic));

            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, false));
            Assert.Equal(25637, ReadUInt16(memory, MuteMusic));
        }

        [Fact]
        public void MuteAllMusic_DoesNotCaptureZeroAsOriginal()
        {
            var memory = CreateMemory();
            // Memory starts zeroed (game not initialized yet).

            var service = new UserOptionsService(new FakeLayout());
            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, true));

            // Game initializes the music value afterwards.
            WriteUInt16(memory, MuteMusic, 25637);

            // Disabling must not overwrite the initialized value with a
            // poisoned zero capture.
            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, false));
            Assert.Equal(25637, ReadUInt16(memory, MuteMusic));
        }

        [Fact]
        public void AttackVoices_WhenDisabled_WritesZeros_AndRestoresCapturedOriginalsWhenEnabled()
        {
            var memory = CreateMemory();
            WriteByte(memory, AttackVoice0, 68);
            WriteByte(memory, 0x402, 69);
            WriteByte(memory, 0x404, 70);

            var service = new UserOptionsService(new FakeLayout());

            Assert.True(service.TrySetOption(memory, UserOption.DisableAttackVoices, true));
            Assert.Equal(0, ReadByte(memory, AttackVoice0));
            Assert.Equal(0, ReadByte(memory, 0x402));
            Assert.Equal(0, ReadByte(memory, 0x404));

            Assert.True(service.TrySetOption(memory, UserOption.DisableAttackVoices, false));
            Assert.Equal(68, ReadByte(memory, AttackVoice0));
            Assert.Equal(69, ReadByte(memory, 0x402));
            Assert.Equal(70, ReadByte(memory, 0x404));
        }

        [Fact]
        public void CapturedOriginals_ResetWhenProcessChanges()
        {
            var memory = CreateMemory();
            WriteUInt16(memory, MuteMusic, 25637);

            var service = new UserOptionsService(new FakeLayout());
            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, true));
            Assert.Equal(0, ReadUInt16(memory, MuteMusic));

            // A new emulator process starts with freshly initialized memory.
            var restarted = new InMemoryGameMemory(0x0, 0x1000, processId: 43);
            WriteUInt16(restarted, MuteMusic, 11111);
            WriteByte(restarted, PersistenceBase + 5, 1); // mute still enabled in save

            // Applying on the new process must capture the new original rather
            // than reusing the stale capture from the old process.
            Assert.True(service.TryApplyFromMemory(restarted, out _));
            Assert.Equal(0, ReadUInt16(restarted, MuteMusic));

            Assert.True(service.TrySetOption(restarted, UserOption.MuteAllMusic, false));
            Assert.Equal(11111, ReadUInt16(restarted, MuteMusic));
        }

        [Fact]
        public void MuteAllMusic_WhenEnabled_AlsoEnablesBattleMusicDisable()
        {
            var memory = CreateMemory();
            WriteUInt16(memory, MuteMusic, 25637);

            var service = new UserOptionsService(new FakeLayout());
            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, true));

            Assert.Equal(1, ReadByte(memory, PersistenceBase + 3));
            Assert.Equal(1, ReadByte(memory, BattleMusicFlag));
        }

        [Fact]
        public void ApplyFromMemory_WhenMuteNeverEnabled_DoesNotTouchMusicMemory()
        {
            var memory = CreateMemory();
            WriteUInt16(memory, MuteMusic, 25637);
            // All persistence bytes are zero (option never enabled).

            var service = new UserOptionsService(new FakeLayout());
            Assert.True(service.TryApplyFromMemory(memory, out _));

            Assert.Equal(25637, ReadUInt16(memory, MuteMusic));
        }

        [Fact]
        public void ApplyFromMemory_WhenGameReinitializedMusic_DoesNotFightGameValue()
        {
            var memory = CreateMemory();
            WriteUInt16(memory, MuteMusic, 25637);

            var service = new UserOptionsService(new FakeLayout());
            Assert.True(service.TrySetOption(memory, UserOption.MuteAllMusic, true));
            Assert.Equal(0, ReadUInt16(memory, MuteMusic));

            // The game itself reinitializes the music value (area change) and
            // the user disables the option in the save before the next apply.
            WriteUInt16(memory, MuteMusic, 9999);
            WriteByte(memory, PersistenceBase + 5, 0);

            Assert.True(service.TryApplyFromMemory(memory, out _));

            // Restore uses the original capture, not the game's current value.
            Assert.Equal(25637, ReadUInt16(memory, MuteMusic));

            // A further apply with the option still off must leave the memory
            // alone entirely, even if the game changes the value again.
            WriteUInt16(memory, MuteMusic, 7777);
            Assert.True(service.TryApplyFromMemory(memory, out _));
            Assert.Equal(7777, ReadUInt16(memory, MuteMusic));
        }

        [Fact]
        public void TryApplyFromMemory_PersistenceBytesAreNotModified()
        {
            var memory = CreateMemory();
            WriteByte(memory, PersistenceBase + 0, 1);
            WriteByte(memory, PersistenceBase + 4, 1);

            var service = new UserOptionsService(new FakeLayout());
            Assert.True(service.TryApplyFromMemory(memory, out _));

            Assert.Equal(1, ReadByte(memory, PersistenceBase + 0));
            Assert.Equal(0, ReadByte(memory, PersistenceBase + 1));
            Assert.Equal(1, ReadByte(memory, PersistenceBase + 4));
        }

        private sealed class FakeLayout : IUserOptionsMemoryLayout
        {
            public long GetPersistenceAddress(UserOption option)
            {
                return PersistenceBase + (int)option;
            }

            public long GetPnachFlagAddress(UserOption option)
            {
                switch (option)
                {
                    case UserOption.ImprovedGraphics: return GraphicsFlag;
                    case UserOption.Widescreen: return WidescreenFlag;
                    case UserOption.DisableWeaponBeeps: return BeepsFlag;
                    case UserOption.DisableBattleMusic: return BattleMusicFlag;
                    default: return -1;
                }
            }

            public long MuteMusicAddress => MuteMusic;

            public IReadOnlyList<long> AttackVoiceAddresses => AttackVoices;
        }
    }
}
