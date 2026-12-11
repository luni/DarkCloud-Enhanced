using System;
using DarkCloud.Memory.Abstractions;

namespace DarkCloud.Core.Options
{
    /// <summary>
    /// Applies user options to game memory. Four options (improved graphics,
    /// widescreen, weapon beeps, battle music) are driven through PNACH
    /// conditional flag bytes; mute-all-music and attack voices are applied
    /// through direct memory writes.
    ///
    /// The direct-write options restore the original values captured before
    /// the first override. Captured originals are tracked per emulator process
    /// and zero bytes are never captured, so a reset or uninitialized memory
    /// cannot poison the restore values.
    /// </summary>
    public sealed class UserOptionsService
    {
        private readonly object _sync = new object();
        private readonly IUserOptionsMemoryLayout _layout;

        private bool _hasCaptureProcess;
        private int _captureProcessId;
        private bool _muteMusicCaptured;
        private ushort _muteMusicOriginal;
        private bool _attackVoicesCaptured;
        private byte[] _attackVoiceOriginals = new byte[0];
        private bool _muteAppliedByUs;
        private bool _attackVoicesAppliedByUs;

        public UserOptionsService(IUserOptionsMemoryLayout layout)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
        }

        /// <summary>
        /// Raised after options were read from memory and applied, either on a
        /// session transition or in response to <see cref="TrySetOption"/>.
        /// </summary>
        public event EventHandler<UserOptionsState> OptionsApplied;

        /// <summary>
        /// Reads the persistence bytes from the save-data region and applies
        /// the stored option set. Returns false when the memory backend is
        /// unreadable; nothing is written in that case.
        /// </summary>
        public bool TryApplyFromMemory(IGameMemory memory, out UserOptionsState state)
        {
            if (memory == null)
                throw new ArgumentNullException(nameof(memory));

            lock (_sync)
            {
                state = null;

                if (!TryReadState(memory, out UserOptionsState read))
                    return false;

                ApplyLocked(memory, read);
                state = read;
            }

            OptionsApplied?.Invoke(this, state);
            return true;
        }

        /// <summary>
        /// Writes the persistence byte for a single option and applies its
        /// effect immediately. Returns false when the persistence byte could
        /// not be written.
        /// </summary>
        public bool TrySetOption(IGameMemory memory, UserOption option, bool enabled)
        {
            if (memory == null)
                throw new ArgumentNullException(nameof(memory));

            UserOptionsState state;
            lock (_sync)
            {
                state = null;

                byte persistValue = enabled ? (byte)1 : (byte)0;
                if (!TryWriteByte(memory, _layout.GetPersistenceAddress(option), persistValue))
                    return false;

                // Muting all music only sticks when battle music is disabled
                // as well, because the battle-music switch rewrites the music
                // control value. The legacy host coupled the two checkboxes
                // the same way.
                if (enabled && option == UserOption.MuteAllMusic)
                {
                    if (!TryWriteByte(memory, _layout.GetPersistenceAddress(UserOption.DisableBattleMusic), 1))
                        return false;
                }

                if (!TryReadState(memory, out UserOptionsState read))
                    return false;

                ApplyLocked(memory, read);
                state = read;
            }

            OptionsApplied?.Invoke(this, state);
            return true;
        }

        private bool TryReadState(IGameMemory memory, out UserOptionsState state)
        {
            state = null;

            if (!TryReadByte(memory, _layout.GetPersistenceAddress(UserOption.ImprovedGraphics), out byte graphics))
                return false;
            if (!TryReadByte(memory, _layout.GetPersistenceAddress(UserOption.Widescreen), out byte widescreen))
                return false;
            if (!TryReadByte(memory, _layout.GetPersistenceAddress(UserOption.DisableWeaponBeeps), out byte beeps))
                return false;
            if (!TryReadByte(memory, _layout.GetPersistenceAddress(UserOption.DisableBattleMusic), out byte battleMusic))
                return false;
            if (!TryReadByte(memory, _layout.GetPersistenceAddress(UserOption.DisableAttackVoices), out byte attackVoices))
                return false;
            if (!TryReadByte(memory, _layout.GetPersistenceAddress(UserOption.MuteAllMusic), out byte muteMusic))
                return false;

            state = new UserOptionsState(
                graphics == 1,
                widescreen == 1,
                beeps == 1,
                battleMusic == 1,
                attackVoices == 1,
                muteMusic == 1);
            return true;
        }

        private void ApplyLocked(IGameMemory memory, UserOptionsState state)
        {
            EnsureOriginalsCapturedLocked(memory);

            WritePnachFlag(memory, UserOption.ImprovedGraphics, state.ImprovedGraphics);
            WritePnachFlag(memory, UserOption.Widescreen, state.Widescreen);
            WritePnachFlag(memory, UserOption.DisableWeaponBeeps, state.DisableWeaponBeeps);
            WritePnachFlag(memory, UserOption.DisableBattleMusic, state.DisableBattleMusic);

            // Direct-write options restore captured originals only when the
            // override was applied by us. The game reinitializes these values
            // itself (for example on area changes), so writing them back
            // unconditionally could fight the game's own updates.
            if (state.MuteAllMusic)
            {
                if (TryWriteUInt16(memory, _layout.MuteMusicAddress, 0))
                    _muteAppliedByUs = true;
            }
            else if (_muteAppliedByUs)
            {
                if (_muteMusicCaptured)
                    TryWriteUInt16(memory, _layout.MuteMusicAddress, _muteMusicOriginal);
                _muteAppliedByUs = false;
            }

            var addresses = _layout.AttackVoiceAddresses;
            if (state.DisableAttackVoices)
            {
                bool wroteAny = false;
                for (int i = 0; i < addresses.Count; i++)
                    wroteAny |= TryWriteByte(memory, addresses[i], 0);
                if (wroteAny)
                    _attackVoicesAppliedByUs = true;
            }
            else if (_attackVoicesAppliedByUs)
            {
                if (_attackVoicesCaptured)
                {
                    for (int i = 0; i < addresses.Count && i < _attackVoiceOriginals.Length; i++)
                        TryWriteByte(memory, addresses[i], _attackVoiceOriginals[i]);
                }

                _attackVoicesAppliedByUs = false;
            }
        }

        private void WritePnachFlag(IGameMemory memory, UserOption option, bool enabled)
        {
            long flagAddress = _layout.GetPnachFlagAddress(option);
            if (flagAddress < 0)
                return;

            TryWriteByte(memory, flagAddress, enabled ? (byte)1 : (byte)0);
        }

        private void EnsureOriginalsCapturedLocked(IGameMemory memory)
        {
            int processId = 0;
            if (memory is IProcessIdentifiableGameMemory identifiable)
                processId = identifiable.ProcessId;

            if (!_hasCaptureProcess || processId != _captureProcessId)
            {
                _hasCaptureProcess = true;
                _captureProcessId = processId;
                _muteMusicCaptured = false;
                _attackVoicesCaptured = false;
                _muteAppliedByUs = false;
                _attackVoicesAppliedByUs = false;
            }

            if (!_muteMusicCaptured)
            {
                if (TryReadUInt16(memory, _layout.MuteMusicAddress, out ushort current) && current != 0)
                {
                    _muteMusicOriginal = current;
                    _muteMusicCaptured = true;
                }
            }

            if (!_attackVoicesCaptured)
            {
                var addresses = _layout.AttackVoiceAddresses;
                var snapshot = new byte[addresses.Count];
                bool anyNonZero = false;

                for (int i = 0; i < addresses.Count; i++)
                {
                    if (!TryReadByte(memory, addresses[i], out snapshot[i]))
                        return;

                    if (snapshot[i] != 0)
                        anyNonZero = true;
                }

                if (anyNonZero)
                {
                    _attackVoiceOriginals = snapshot;
                    _attackVoicesCaptured = true;
                }
            }
        }

        private static bool TryReadByte(IGameMemory memory, long address, out byte value)
        {
            var buffer = new byte[1];
            if (!memory.TryRead(address, buffer, 0, 1))
            {
                value = 0;
                return false;
            }

            value = buffer[0];
            return true;
        }

        private static bool TryReadUInt16(IGameMemory memory, long address, out ushort value)
        {
            var buffer = new byte[2];
            if (!memory.TryRead(address, buffer, 0, 2))
            {
                value = 0;
                return false;
            }

            value = (ushort)(buffer[0] | (buffer[1] << 8));
            return true;
        }

        private static bool TryWriteByte(IGameMemory memory, long address, byte value)
        {
            return memory.TryWrite(address, new[] { value }, 0, 1);
        }

        private static bool TryWriteUInt16(IGameMemory memory, long address, ushort value)
        {
            var buffer = new[]
            {
                (byte)(value & 0xFF),
                (byte)((value >> 8) & 0xFF)
            };
            return memory.TryWrite(address, buffer, 0, 2);
        }
    }
}
