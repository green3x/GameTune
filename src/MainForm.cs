using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace GameTune
{
    public sealed partial class MainForm : Form
    {
        private readonly AppController _controller;
        private readonly QuickPanelForm _quickPanel;
        private readonly ToolTip _tips = new ToolTip();

        private Panel _sidebar;
        private Panel _mainPanel;
        private Panel _bottomBar;
        private Panel _profileListHost;
        private FlowLayoutPanel _profileFlow;
        private FlowLayoutPanel _exeFlow;
        private FlowLayoutPanel _monitorFlow;
        private RoundedPanel _statusCard;
        private RoundedPanel _headerCard;
        private RoundedPanel _editorCard;

        private TextBox _txtName;
        private ToggleSwitch _tglAuto;
        private ToggleSwitch _tglProfileEnabled;
        private ToggleSwitch _tglMonitorEnabled;
        private ToggleSwitch _tglAutostart;
        private FlatButton _btnAddProfile;
        private FlatButton _btnExportProfiles;
        private FlatButton _btnImportProfiles;
        private FlatButton _btnAddExe;
        private FlatButton _btnDelete;
        private FlatButton _btnHotkey;
        private FlatButton _btnQuick;
        private FlatButton _btnSettings;
        private FlatButton _btnTest;
        private FlatButton _btnResetMonitor;
        private readonly FlatButton[] _presetButtons = new FlatButton[4];
        private ChipStrip _presetStrip;
        private Label _lblPresetCaption;
        private FlatButton _btnAddPreset;
        private FlatButton _btnRenamePreset;
        private FlatButton _btnDeletePreset;

        private Label _lblStatusTitle;
        private Label _lblStatusDetail;
        private Label _lblProfileCount;
        private Label _lblAutoCaption;
        private Label _lblAutostart;
        private Label _lblMonitorTitle;
        private Label _lblMonitorSub;
        private Label _lblMonitorApply;
        private Label _lblNoExe;
        private Label _lblInfoTitle;
        private Label _lblInfoDetail;
        private Label _lblHdrWarning;
        private readonly Label[] _rowLabels = new Label[5];
        private readonly NumericValueBox[] _valueBoxes = new NumericValueBox[5];
        private readonly ModernSlider[] _sliders = new ModernSlider[5];

        private NotifyIcon _tray;
        private ToolStripMenuItem _trayAuto;
        private ToolStripMenuItem _trayColor;
        private ToolStripMenuItem _trayQuick;
        private ToolStripMenuItem _traySettings;
        private Icon _appIcon;
        private bool _allowExit;
        private bool _trayBalloonShown;
        private bool _hotkeyRegistered;
        private bool _colorHotkeyRegistered;
        private readonly bool[] _presetHotkeyRegistered = new bool[Limits.PresetSlots];
        private bool _presetHotkeysActive;
        private bool _syncing;
        private bool _displayChangeQueued;
        private bool _resumeQueued;
        private Timer _resumeTimer;
        private bool _hidingToTray;
        private string _selectedMonitorId = "";

        private const int SidebarWidth = 296;
        private const int IndexBrightness = 0;
        private const int IndexContrast = 1;
        private const int IndexGamma = 2;
        private const int IndexTemperature = 3;
        private const int IndexVibrance = 4;

        public MainForm(AppController controller)
        {
            _controller = controller;

            Text = "GameTune — настройка изображения для игр";
            ClientSize = new Size(1280, 840);
            MinimumSize = new Size(1160, 840);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;

            try
            {
                _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (_appIcon != null) Icon = _appIcon;
            }
            catch { }

            BuildSidebar();
            BuildMainArea();
            BuildTray();

            _controller.ProfilesListChanged += OnProfilesListChanged;
            _controller.SelectionChanged += OnSelectionChanged;
            _controller.ProfileEdited += OnProfileEdited;
            _controller.StateChanged += OnStateChanged;
            _controller.MonitorsChanged += OnMonitorsChanged;
            _controller.SettingsChanged += OnSettingsChanged;

            EnsureSelectedMonitor();
            RebuildProfileList();
            RebuildMonitorTabs();
            ApplySelectionToEditor();
            RefreshStateUi();

            _quickPanel = new QuickPanelForm(_controller);

            // Force handle creation so the global hotkey works even when starting minimized in tray.
            _mainPanel.TabStop = true;
            IntPtr handle = Handle;
            UpdateTrayAutoChecked();
            RefreshStateUi();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            BeginInvoke(new MethodInvoker(delegate
            {
                if (IsDisposed) return;
                _txtName.Select(0, 0);
                _mainPanel.Focus();
            }));
        }

        private void BuildSidebar()
        {
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = SidebarWidth;
            _sidebar.BackColor = Theme.Sidebar;

            BrandMark mark = new BrandMark();
            mark.Location = new Point(20, 22);
            mark.Size = new Size(38, 38);
            mark.BackColor = Theme.Sidebar;
            _sidebar.Controls.Add(mark);

            Label title = MakeLabel("GameTune", Theme.H1, Theme.Text, 68, 17, 200, 34, _sidebar.BackColor);
            _sidebar.Controls.Add(title);
            Label sub = MakeLabel("настройка изображения", Theme.Small, Theme.TextMuted, 70, 48, 200, 20, _sidebar.BackColor);
            _sidebar.Controls.Add(sub);

            _statusCard = new RoundedPanel();
            _statusCard.Bounds = new Rectangle(18, 90, 260, 164);
            _statusCard.FillColor = Theme.Panel;
            _statusCard.StrokeColor = Theme.Border;
            _statusCard.CornerRadius = 16;
            _statusCard.BackColor = Theme.Sidebar;
            _sidebar.Controls.Add(_statusCard);

            _lblAutoCaption = MakeLabel("АВТОНАСТРОЙКА", Theme.TinyBold, Theme.TextMuted, 16, 13, 170, 18, Theme.Panel);
            _statusCard.Controls.Add(_lblAutoCaption);
            _tglAuto = new ToggleSwitch();
            _tglAuto.Location = new Point(200, 10);
            _tglAuto.BackColor = Theme.Panel;
            _tglAuto.CheckedChanged += OnAutoToggleChanged;
            _statusCard.Controls.Add(_tglAuto);

            _lblStatusTitle = MakeLabel("Ожидание игры", Theme.H3, Theme.Text, 16, 40, 228, 24, Theme.Panel);
            _statusCard.Controls.Add(_lblStatusTitle);
            _lblStatusDetail = MakeLabel("", Theme.Small, Theme.TextDim, 16, 64, 228, 48, Theme.Panel);
            _lblStatusDetail.AutoEllipsis = false;
            _statusCard.Controls.Add(_lblStatusDetail);

            Panel sep = new Panel();
            sep.Location = new Point(16, 118);
            sep.Size = new Size(228, 1);
            sep.BackColor = Theme.BorderSoft;
            _statusCard.Controls.Add(sep);

            Label hot = MakeLabel("Быстрая панель", Theme.Small, Theme.TextMuted, 16, 127, 108, 24, Theme.Panel);
            _statusCard.Controls.Add(hot);
            _btnHotkey = new FlatButton();
            _btnHotkey.Kind = ButtonKind.Chip;
            _btnHotkey.Text = "Ctrl+Shift+O";
            _btnHotkey.Font = Theme.TinyBold;
            _btnHotkey.Bounds = new Rectangle(126, 125, 118, 24);
            _btnHotkey.BackColor = Theme.Panel;
            _btnHotkey.Click += delegate { ToggleQuickPanel(); };
            _statusCard.Controls.Add(_btnHotkey);

            _lblProfileCount = MakeLabel("ПРОФИЛИ", Theme.TinyBold, Theme.TextMuted, 22, 268, 180, 18, Theme.Sidebar);
            _sidebar.Controls.Add(_lblProfileCount);

            _profileListHost = new Panel();
            _profileListHost.BackColor = Theme.Sidebar;
            _profileListHost.AutoScroll = true;
            _profileListHost.Bounds = new Rectangle(18, 292, 260, 360);
            _sidebar.Controls.Add(_profileListHost);

            _profileFlow = new FlowLayoutPanel();
            _profileFlow.FlowDirection = FlowDirection.TopDown;
            _profileFlow.WrapContents = false;
            _profileFlow.BackColor = Theme.Sidebar;
            _profileFlow.Location = new Point(0, 0);
            _profileFlow.Size = new Size(244, 100);
            _profileFlow.AutoScroll = false;
            _profileFlow.Padding = new Padding(0);
            _profileListHost.Controls.Add(_profileFlow);

            _btnAddProfile = new FlatButton();
            _btnAddProfile.Kind = ButtonKind.Primary;
            _btnAddProfile.Text = "+  Добавить игру";
            _btnAddProfile.Font = Theme.BodyBold;
            _btnAddProfile.BackColor = Theme.Sidebar;
            _btnAddProfile.Bounds = new Rectangle(18, 660, 260, 42);
            _btnAddProfile.Click += OnAddProfileClick;
            _sidebar.Controls.Add(_btnAddProfile);

            _btnExportProfiles = new FlatButton();
            _btnExportProfiles.Kind = ButtonKind.Ghost;
            _btnExportProfiles.Text = "Экспорт";
            _btnExportProfiles.Font = Theme.SmallBold;
            _btnExportProfiles.BackColor = Theme.Sidebar;
            _btnExportProfiles.Click += OnExportProfilesClick;
            _sidebar.Controls.Add(_btnExportProfiles);
            _tips.SetToolTip(_btnExportProfiles, "Сохранить все профили и их настройки в файл .json");

            _btnImportProfiles = new FlatButton();
            _btnImportProfiles.Kind = ButtonKind.Ghost;
            _btnImportProfiles.Text = "Импорт";
            _btnImportProfiles.Font = Theme.SmallBold;
            _btnImportProfiles.BackColor = Theme.Sidebar;
            _btnImportProfiles.Click += OnImportProfilesClick;
            _sidebar.Controls.Add(_btnImportProfiles);
            _tips.SetToolTip(_btnImportProfiles, "Загрузить профили из файла .json (настройки мониторов подстроятся под текущие мониторы)");

            _lblAutostart = MakeLabel("Запускать с Windows", Theme.Small, Theme.TextDim, 22, 712, 190, 24, Theme.Sidebar);
            _sidebar.Controls.Add(_lblAutostart);
            _tglAutostart = new ToggleSwitch();
            _tglAutostart.BackColor = Theme.Sidebar;
            _tglAutostart.Bounds = new Rectangle(234, 712, 44, 24);
            _tglAutostart.CheckedChanged += OnAutostartToggleChanged;
            _sidebar.Controls.Add(_tglAutostart);

            _sidebar.Resize += delegate { LayoutSidebar(); };
            LayoutSidebar();
        }

        private void LayoutSidebar()
        {
            if (_sidebar == null || _btnAddProfile == null) return;
            int h = _sidebar.ClientSize.Height;
            int bottomRowY = h - 44;
            _lblAutostart.Location = new Point(22, bottomRowY);
            _tglAutostart.Location = new Point(234, bottomRowY);
            _btnAddProfile.Location = new Point(18, bottomRowY - 52);
            int transferY = bottomRowY - 52 - 40;
            if (_btnExportProfiles != null) _btnExportProfiles.Bounds = new Rectangle(18, transferY, 126, 32);
            if (_btnImportProfiles != null) _btnImportProfiles.Bounds = new Rectangle(152, transferY, 126, 32);
            int listTop = 292;
            int listBottom = transferY - 10;
            int listHeight = Math.Max(80, listBottom - listTop);
            _profileListHost.Bounds = new Rectangle(18, listTop, 260, listHeight);
        }

        private void BuildMainArea()
        {
            _mainPanel = new Panel();
            _mainPanel.Dock = DockStyle.Fill;
            _mainPanel.BackColor = Theme.Bg;

            _headerCard = new RoundedPanel();
            _headerCard.FillColor = Theme.Panel;
            _headerCard.StrokeColor = Theme.Border;
            _headerCard.CornerRadius = 18;
            _headerCard.BackColor = Theme.Bg;
            _mainPanel.Controls.Add(_headerCard);

            Label monitorCaption = MakeLabel("МОНИТОР", Theme.TinyBold, Theme.TextMuted, 32, 152, 200, 18, Theme.Bg);
            monitorCaption.Name = "monitorCaption";
            _mainPanel.Controls.Add(monitorCaption);

            _monitorFlow = new FlowLayoutPanel();
            _monitorFlow.BackColor = Theme.Bg;
            _monitorFlow.FlowDirection = FlowDirection.LeftToRight;
            _monitorFlow.WrapContents = false;
            _monitorFlow.AutoScroll = false;
            _mainPanel.Controls.Add(_monitorFlow);

            _editorCard = new RoundedPanel();
            _editorCard.FillColor = Theme.Panel;
            _editorCard.StrokeColor = Theme.Border;
            _editorCard.CornerRadius = 18;
            _editorCard.BackColor = Theme.Bg;
            _mainPanel.Controls.Add(_editorCard);

            _bottomBar = new Panel();
            _bottomBar.BackColor = Theme.Bg;
            _mainPanel.Controls.Add(_bottomBar);

            Controls.Add(_mainPanel);
            Controls.Add(_sidebar);

            LayoutMainArea();
            _mainPanel.Resize += delegate { LayoutMainArea(); };

            BuildHeaderCard();
            BuildEditorCard();
            BuildBottomBar();
        }

        private void LayoutMainArea()
        {
            if (_mainPanel == null || _headerCard == null) return;
            int w = _mainPanel.ClientSize.Width;
            int h = _mainPanel.ClientSize.Height;
            _headerCard.Bounds = new Rectangle(26, 22, Math.Max(400, w - 52), 114);
            _monitorFlow.Bounds = new Rectangle(26, 172, Math.Max(300, w - 52), 70);
            _bottomBar.Bounds = new Rectangle(0, h - 68, w, 68);
            int editorH = Math.Max(300, h - 254 - 82);
            _editorCard.Bounds = new Rectangle(26, 254, Math.Max(400, w - 52), editorH);
            Control[] all = _mainPanel.Controls.Find("monitorCaption", false);
            if (all.Length > 0) all[0].Location = new Point(32, 152);
        }

        private Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h, Color backColor)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.BackColor = backColor;
            l.AutoSize = false;
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            l.Bounds = new Rectangle(x, y, w, h);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

    }
}
