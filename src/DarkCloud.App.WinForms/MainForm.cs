using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DarkCloud.App.WinForms.Configuration;
using DarkCloud.Core.Configuration;
using DarkCloud.Core.Logging;
using DarkCloud.Core.Options;
using DarkCloud.Core.Session;
using DarkCloud.Memory.Windows;

namespace DarkCloud.App.WinForms
{
    public partial class MainForm : Form
    {
        private readonly TextBoxModLogger _logger;
        private readonly IModStatusSink _statusSink;
        private readonly FileLockModInstanceProvider _modInstanceProvider;
        private readonly CancellationTokenSource _runnerCts;
        private readonly Task _runnerTask;
        private readonly UserOptionsService _userOptions;
        private bool _suppressOptionEvents;

        public Label StatusLabel { get; private set; }
        public Label SubStatusLabel { get; private set; }
        public TextBox LogTextBox { get; private set; }
        public GroupBox OptionsGroupBox { get; private set; }
        public CheckBox GraphicsCheckBox { get; private set; }
        public CheckBox WidescreenCheckBox { get; private set; }
        public CheckBox WeaponBeepsCheckBox { get; private set; }
        public CheckBox BattleMusicCheckBox { get; private set; }
        public CheckBox MuteMusicCheckBox { get; private set; }
        public CheckBox AttackVoicesCheckBox { get; private set; }

        public MainForm()
        {
            InitializeComponent();
            Text = "Dark Cloud Enhanced - Modern Host";

            _logger = new TextBoxModLogger(LogTextBox);
            _statusSink = new MainFormStatusSink(this);
            _modInstanceProvider = new FileLockModInstanceProvider();

            var configStore = new JsonModConfigurationStore(_logger);
            ModConfiguration configuration = configStore.TryLoad(out ModConfiguration loaded)
                ? loaded
                : ModConfigurationDefaults.Create();

            _userOptions = new UserOptionsService(new UserOptionsMemoryLayout());
            _userOptions.OptionsApplied += OnUserOptionsApplied;

            var memoryProvider = new ModWindowGameMemoryProvider(_logger);
            var detector = new GameSessionDetector(_modInstanceProvider);
            var clock = new SystemClock();
            var observer = new ModernHostGameSessionObserver(_statusSink, clock, _logger, configuration, _userOptions);
            var runner = new GameSessionRunner(
                memoryProvider,
                detector,
                observer,
                clock,
                logger: _logger);

            _runnerCts = new CancellationTokenSource();
            _runnerTask = Task.Run(() => runner.RunAsync(_runnerCts.Token));
        }

        private void InitializeComponent()
        {
            StatusLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "No emulator detected",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new System.Windows.Forms.Padding(4)
            };

            SubStatusLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "Waiting...",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new System.Windows.Forms.Padding(4)
            };

            GraphicsCheckBox = CreateOptionCheckBox("Improved graphics (draw distance, LOD, deinterlace - experimental)");
            WidescreenCheckBox = CreateOptionCheckBox("Widescreen 16:9 (set PCSX2 aspect ratio to 16:9)");
            WeaponBeepsCheckBox = CreateOptionCheckBox("Disable low weapon HP beeping");
            BattleMusicCheckBox = CreateOptionCheckBox("Disable battle music");
            MuteMusicCheckBox = CreateOptionCheckBox("Mute all music (updates after changing area)");
            AttackVoicesCheckBox = CreateOptionCheckBox("Disable character attack voices");

            GraphicsCheckBox.CheckedChanged += (sender, args) => OnOptionToggled(UserOption.ImprovedGraphics, GraphicsCheckBox.Checked);
            WidescreenCheckBox.CheckedChanged += (sender, args) => OnOptionToggled(UserOption.Widescreen, WidescreenCheckBox.Checked);
            WeaponBeepsCheckBox.CheckedChanged += (sender, args) => OnOptionToggled(UserOption.DisableWeaponBeeps, WeaponBeepsCheckBox.Checked);
            BattleMusicCheckBox.CheckedChanged += (sender, args) => OnOptionToggled(UserOption.DisableBattleMusic, BattleMusicCheckBox.Checked);
            MuteMusicCheckBox.CheckedChanged += (sender, args) => OnOptionToggled(UserOption.MuteAllMusic, MuteMusicCheckBox.Checked);
            AttackVoicesCheckBox.CheckedChanged += (sender, args) => OnOptionToggled(UserOption.DisableAttackVoices, AttackVoicesCheckBox.Checked);

            var optionsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new System.Windows.Forms.Padding(4)
            };

            optionsFlow.Controls.Add(GraphicsCheckBox);
            optionsFlow.Controls.Add(WidescreenCheckBox);
            optionsFlow.Controls.Add(WeaponBeepsCheckBox);
            optionsFlow.Controls.Add(BattleMusicCheckBox);
            optionsFlow.Controls.Add(MuteMusicCheckBox);
            optionsFlow.Controls.Add(AttackVoicesCheckBox);
            optionsFlow.Controls.Add(new Label
            {
                Text = "Options are stored in the save file and apply when a save is loaded.",
                AutoSize = true,
                ForeColor = System.Drawing.SystemColors.GrayText,
                Padding = new System.Windows.Forms.Padding(0, 6, 0, 0)
            });

            OptionsGroupBox = new GroupBox
            {
                Dock = DockStyle.Top,
                Height = 176,
                Text = "Options",
                Enabled = false
            };
            OptionsGroupBox.Controls.Add(optionsFlow);

            LogTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new System.Drawing.Font("Consolas", 9F)
            };

            Controls.Add(LogTextBox);
            Controls.Add(OptionsGroupBox);
            Controls.Add(SubStatusLabel);
            Controls.Add(StatusLabel);

            Size = new System.Drawing.Size(800, 560);
            MinimumSize = new System.Drawing.Size(400, 320);
            StartPosition = FormStartPosition.CenterScreen;

            FormClosing += MainForm_FormClosing;
        }

        private static CheckBox CreateOptionCheckBox(string text)
        {
            return new CheckBox
            {
                Text = text,
                AutoSize = true
            };
        }

        /// <summary>
        /// Enables or disables the options panel depending on whether a game
        /// session is active. Called by <see cref="MainFormStatusSink"/>.
        /// </summary>
        public void SetOptionsEnabled(bool enabled)
        {
            if (IsDisposed)
                return;

            var action = new Action(() =>
            {
                if (!IsDisposed)
                    OptionsGroupBox.Enabled = enabled;
            });

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);
                }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
            else
            {
                action();
            }
        }

        private void OnOptionToggled(UserOption option, bool enabled)
        {
            if (_suppressOptionEvents)
                return;

            var memory = new LegacyProcessGameMemory();
            if (!_userOptions.TrySetOption(memory, option, enabled))
                _logger.Warning($"Could not write option '{option}' to game memory; is the game running?");
        }

        private void OnUserOptionsApplied(object sender, UserOptionsState state)
        {
            if (IsDisposed)
                return;

            var action = new Action(() =>
            {
                if (IsDisposed)
                    return;

                _suppressOptionEvents = true;
                try
                {
                    GraphicsCheckBox.Checked = state.ImprovedGraphics;
                    WidescreenCheckBox.Checked = state.Widescreen;
                    WeaponBeepsCheckBox.Checked = state.DisableWeaponBeeps;
                    BattleMusicCheckBox.Checked = state.DisableBattleMusic;
                    MuteMusicCheckBox.Checked = state.MuteAllMusic;
                    AttackVoicesCheckBox.Checked = state.DisableAttackVoices;
                }
                finally
                {
                    _suppressOptionEvents = false;
                }
            });

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);
                }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
            else
            {
                action();
            }
        }

        private async void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _runnerCts?.Cancel();
            if (_runnerTask != null)
            {
                try
                {
                    await _runnerTask;
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception exception)
                {
                    _logger?.Error(exception, "Session runner shutdown error.");
                }
            }

            _modInstanceProvider?.Dispose();
        }
    }
}
