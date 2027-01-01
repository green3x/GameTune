using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GameTune
{
    /// <summary>
    /// Click-to-record hotkey field used by the settings dialog.
    /// </summary>
    public class HotkeyField : Control
    {
        private Hotkey _value;
        private bool _hover;
        private bool _capturing;

        public event EventHandler CaptureRequested;

        public HotkeyField()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Panel;
            Height = 30;
            TabStop = false;
            Cursor = Cursors.Hand;
            Font = Theme.Body;
        }

        public Hotkey Value
        {
            get { return _value; }
            set
            {
                _value = Hotkey.CloneValid(value);
                Invalidate();
            }
        }

        public bool Capturing { get { return _capturing; } }

        public void BeginCapture()
        {
            _capturing = true;
            Invalidate();
        }

        public void EndCapture()
        {
            _capturing = false;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            EventHandler h = CaptureRequested;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);

            RectangleF r = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            if (r.Width <= 0 || r.Height <= 0) return;
            Color fill = _capturing ? Theme.PanelAlt : Theme.PanelAlt;
            Color border = _capturing ? Theme.Accent : (_hover ? Color.FromArgb(56, 74, 98) : Theme.Border);
            Theme.DrawRounded(g, r, 9f, fill, border, _capturing ? 1.5f : 1f);

            bool valid = _value != null && _value.IsValid;
            string text = _capturing ? "Нажмите клавишу…" : (valid ? _value.ToDisplayString() : "Не задано");
            Color color = _capturing ? Theme.Accent : (valid ? Theme.Text : Theme.TextMuted);
            Rectangle textRect = new Rectangle(12, 0, Width - 24, Height);
            TextRenderer.DrawText(g, text, Font, textRect, color, Theme.LeftMiddle);
        }
    }

    /// <summary>
    /// In-app settings: global hotkeys (quick panel and preset slots 1-9), auto mode and autostart.
    /// </summary>
    public sealed class SettingsForm : Form
    {
        private const string DefaultHintText =
            "Нажмите на поле и нажмите клавишу или сочетание. Esc — отмена, Backspace — очистить.\n" +
            "Пресеты 1–9 работают при активной игре или тесте; «Цветокоррекция» — в любой момент.";

        private const int ColorFieldIndex = 1;
        private const int PresetFieldOffset = 2;

        private readonly AppController _controller;
        private readonly ToolTip _tips = new ToolTip();
        private readonly HotkeyField[] _fields = new HotkeyField[Limits.PresetSlots + PresetFieldOffset];
        private readonly FlatButton[] _clearButtons = new FlatButton[Limits.PresetSlots + PresetFieldOffset];
        private Label _lblHint;
        private ToggleSwitch _tglAuto;
        private ToggleSwitch _tglAutostart;
        private ToggleSwitch _tglFocus;
        private ToggleSwitch _tglUpdateCheck;
        private FlatButton _btnDefaults;
        private FlatButton _btnCancel;
        private FlatButton _btnSave;
        private HotkeyField _capturingField;

        public Hotkey ResultQuickHotkey { get; private set; }
        public Hotkey ResultColorToggleHotkey { get; private set; }
        public List<Hotkey> ResultPresetHotkeys { get; private set; }
        public bool ResultAutoEnabled { get; private set; }
        public bool ResultStartWithWindows { get; private set; }
        public bool ResultApplyOnlyWhenFocused { get; private set; }
        public bool ResultAutoCheckUpdates { get; private set; }

        public SettingsForm(AppController controller)
        {
            _controller = controller;
            Text = "GameTune — настройки";
            ClientSize = new Size(660, 724);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();
            LoadValues();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkTitleBar(Handle);
        }

        private Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h, Color backColor)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.BackColor = backColor;
            l.AutoSize = false;
            l.UseMnemonic = false;
            l.Bounds = new Rectangle(x, y, w, h);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private void BuildUi()
        {
            Label title = MakeLabel("Настройки", Theme.H2, Theme.Text, 24, 12, 400, 28, Theme.Bg);
            Controls.Add(title);
            Label sub = MakeLabel("Сочетания клавиш, автонастройка, фокус игры и обновления", Theme.Small, Theme.TextDim,
                25, 40, 600, 20, Theme.Bg);
            Controls.Add(sub);

            Label hotkeySection = MakeLabel("СОЧЕТАНИЯ КЛАВИШ", Theme.TinyBold, Theme.TextMuted, 26, 72, 300, 16, Theme.Bg);
            Controls.Add(hotkeySection);

            RoundedPanel rowsPanel = new RoundedPanel();
            rowsPanel.FillColor = Theme.Panel;
            rowsPanel.StrokeColor = Theme.Border;
            rowsPanel.CornerRadius = 16;
            rowsPanel.BackColor = Theme.Bg;
            rowsPanel.Bounds = new Rectangle(24, 92, 612, 380);
            Controls.Add(rowsPanel);

            for (int i = 0; i < _fields.Length; i++)
            {
                int y = 12 + i * 32;
                string labelText = RowLabel(i);
                Label row = MakeLabel(labelText, Theme.Body, Theme.Text, 16, y, 186, 30, Theme.Panel);
                rowsPanel.Controls.Add(row);

                HotkeyField field = new HotkeyField();
                field.BackColor = Theme.Panel;
                field.Bounds = new Rectangle(214, y, 274, 30);
                field.Tag = i;
                field.CaptureRequested += OnFieldCaptureRequested;
                _fields[i] = field;
                rowsPanel.Controls.Add(field);
                _tips.SetToolTip(field, "Нажмите, чтобы назначить клавишу или сочетание. Esc — отмена, Backspace — очистить.");

                FlatButton clear = new FlatButton();
                clear.Kind = ButtonKind.Ghost;
                clear.Text = "Очистить";
                clear.Font = Theme.SmallBold;
                clear.BackColor = Theme.Panel;
                clear.Bounds = new Rectangle(496, y, 100, 30);
                clear.Tag = i;
                clear.Click += OnClearHotkeyClick;
                _clearButtons[i] = clear;
                rowsPanel.Controls.Add(clear);
            }

            _lblHint = MakeLabel(DefaultHintText, Theme.Small, Theme.TextMuted, 28, 482, 604, 36, Theme.Bg);
            _lblHint.AutoEllipsis = false;
            Controls.Add(_lblHint);

            Label generalSection = MakeLabel("ОБЩИЕ", Theme.TinyBold, Theme.TextMuted, 26, 528, 300, 16, Theme.Bg);
            Controls.Add(generalSection);

            RoundedPanel generalPanel = new RoundedPanel();
            generalPanel.FillColor = Theme.Panel;
            generalPanel.StrokeColor = Theme.Border;
            generalPanel.CornerRadius = 16;
            generalPanel.BackColor = Theme.Bg;
            generalPanel.Bounds = new Rectangle(24, 548, 612, 88);
            Controls.Add(generalPanel);

            Label autoLabel = MakeLabel("Автонастройка профилей", Theme.Body, Theme.Text, 16, 9, 226, 28, Theme.Panel);
            generalPanel.Controls.Add(autoLabel);
            _tglAuto = new ToggleSwitch();
            _tglAuto.BackColor = Theme.Panel;
            _tglAuto.Bounds = new Rectangle(250, 11, 44, 24);
            generalPanel.Controls.Add(_tglAuto);

            Panel sep = new Panel();
            sep.BackColor = Theme.BorderSoft;
            sep.Bounds = new Rectangle(316, 10, 1, 68);
            generalPanel.Controls.Add(sep);

            Label startLabel = MakeLabel("Запускать с Windows", Theme.Body, Theme.Text, 332, 9, 210, 28, Theme.Panel);
            generalPanel.Controls.Add(startLabel);
            _tglAutostart = new ToggleSwitch();
            _tglAutostart.BackColor = Theme.Panel;
            _tglAutostart.Bounds = new Rectangle(552, 11, 44, 24);
            generalPanel.Controls.Add(_tglAutostart);

            Label focusLabel = MakeLabel("Применять только когда игра в фокусе", Theme.Small, Theme.Text, 16, 50, 230, 28, Theme.Panel);
            generalPanel.Controls.Add(focusLabel);
            _tglFocus = new ToggleSwitch();
            _tglFocus.BackColor = Theme.Panel;
            _tglFocus.Bounds = new Rectangle(250, 52, 44, 24);
            generalPanel.Controls.Add(_tglFocus);
            _tips.SetToolTip(focusLabel, "Профиль игры действует, только пока окно игры активно. При Alt+Tab изображение возвращается к исходному.");
            _tips.SetToolTip(_tglFocus, "Профиль игры действует, только пока окно игры активно. При Alt+Tab изображение возвращается к исходному.");

            Label updateLabel = MakeLabel("Автопроверка обновлений", Theme.Small, Theme.Text, 332, 50, 214, 28, Theme.Panel);
            generalPanel.Controls.Add(updateLabel);
            _tglUpdateCheck = new ToggleSwitch();
            _tglUpdateCheck.BackColor = Theme.Panel;
            _tglUpdateCheck.Bounds = new Rectangle(552, 52, 44, 24);
            generalPanel.Controls.Add(_tglUpdateCheck);
            _tips.SetToolTip(updateLabel, "Проверять новые версии GameTune на GitHub при запуске. Ничего не скачивается без вашего согласия.");
            _tips.SetToolTip(_tglUpdateCheck, "Проверять новые версии GameTune на GitHub при запуске. Ничего не скачивается без вашего согласия.");

            _btnDefaults = new FlatButton();
            _btnDefaults.Kind = ButtonKind.Ghost;
            _btnDefaults.Text = "Сбросить сочетания";
            _btnDefaults.Font = Theme.SmallBold;
            _btnDefaults.BackColor = Theme.Bg;
            _btnDefaults.Bounds = new Rectangle(24, 658, 178, 40);
            _btnDefaults.Click += OnDefaultsClick;
            Controls.Add(_btnDefaults);

            _btnCancel = new FlatButton();
            _btnCancel.Kind = ButtonKind.Secondary;
            _btnCancel.Text = "Отмена";
            _btnCancel.Font = Theme.SmallBold;
            _btnCancel.BackColor = Theme.Bg;
            _btnCancel.Bounds = new Rectangle(398, 658, 104, 40);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_btnCancel);

            _btnSave = new FlatButton();
            _btnSave.Kind = ButtonKind.Primary;
            _btnSave.Text = "Сохранить";
            _btnSave.Font = Theme.BodyBold;
            _btnSave.BackColor = Theme.Bg;
            _btnSave.Bounds = new Rectangle(512, 658, 124, 40);
            _btnSave.Click += OnSaveClick;
            Controls.Add(_btnSave);
        }

        private void LoadValues()
        {
            AppSettings settings = _controller.Settings;
            _fields[0].Value = settings.QuickPanelHotkey;
            _fields[ColorFieldIndex].Value = settings.ColorToggleHotkey;
            for (int i = 0; i < Limits.PresetSlots; i++)
            {
                Hotkey h = settings.PresetHotkeys != null && i < settings.PresetHotkeys.Count ? settings.PresetHotkeys[i] : null;
                _fields[i + PresetFieldOffset].Value = h;
            }
            _tglAuto.SetCheckedSilent(settings.AutoEnabled);
            _tglAutostart.SetCheckedSilent(settings.StartWithWindows);
            _tglFocus.SetCheckedSilent(settings.ApplyOnlyWhenFocused);
            _tglUpdateCheck.SetCheckedSilent(settings.AutoCheckUpdates);
            UpdateClearButtons();
            SetHint(DefaultHintText, Theme.TextMuted);
        }

        private void UpdateClearButtons()
        {
            for (int i = 0; i < _clearButtons.Length; i++)
                _clearButtons[i].Enabled = _fields[i].Value != null && _fields[i].Value.IsValid;
        }

        private void SetHint(string text, Color color)
        {
            _lblHint.Text = text;
            _lblHint.ForeColor = color;
        }

        private static string RowLabel(int index)
        {
            if (index == 0) return "Быстрая панель";
            if (index == ColorFieldIndex) return "Цветокоррекция";
            return "Пресет " + (index - ColorFieldIndex).ToString();
        }

        private bool FindConflict(out string message)
        {
            for (int i = 0; i < _fields.Length; i++)
            {
                Hotkey a = _fields[i].Value;
                if (a == null || !a.IsValid) continue;
                for (int j = i + 1; j < _fields.Length; j++)
                {
                    Hotkey b = _fields[j].Value;
                    if (b == null || !b.IsValid) continue;
                    if (a.SameAs(b))
                    {
                        message = "Сочетание " + a.ToDisplayString() + " указано дважды: «"
                            + RowLabel(i) + "» и «" + RowLabel(j) + "».";
                        return true;
                    }
                }
            }
            message = "";
            return false;
        }

        private void ShowValidationHint(bool cleared)
        {
            string conflict;
            if (FindConflict(out conflict))
            {
                SetHint(conflict, Theme.Danger);
                return;
            }
            SetHint(cleared
                ? "Сочетание очищено. Нажмите «Сохранить», чтобы применить изменения."
                : "Сочетание назначено. Нажмите «Сохранить», чтобы применить изменения.", Theme.TextDim);
        }

        private void EndCapture()
        {
            if (_capturingField != null)
            {
                _capturingField.EndCapture();
                _capturingField = null;
            }
        }

        private void OnFieldCaptureRequested(object sender, EventArgs e)
        {
            HotkeyField field = sender as HotkeyField;
            if (field == null) return;
            if (_capturingField != null && _capturingField != field) _capturingField.EndCapture();
            _capturingField = field;
            field.BeginCapture();
            try { field.Focus(); } catch { }
            SetHint("Нажмите клавишу или сочетание. Esc — отмена, Backspace — очистить.", Theme.Accent);
        }

        private void OnClearHotkeyClick(object sender, EventArgs e)
        {
            Control c = sender as Control;
            if (c == null || !(c.Tag is int)) return;
            int index = (int)c.Tag;
            EndCapture();
            _fields[index].Value = null;
            UpdateClearButtons();
            ShowValidationHint(true);
        }

        private void OnDefaultsClick(object sender, EventArgs e)
        {
            EndCapture();
            _fields[0].Value = Hotkey.DefaultQuickPanel();
            _fields[ColorFieldIndex].Value = null;
            Hotkey[] defaults = Hotkey.CreateDefaultPresetHotkeys();
            for (int i = 0; i < defaults.Length; i++) _fields[i + PresetFieldOffset].Value = defaults[i];
            UpdateClearButtons();
            SetHint("Стандартные сочетания восстановлены. Нажмите «Сохранить», чтобы применить.", Theme.TextDim);
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            EndCapture();
            string conflict;
            if (FindConflict(out conflict))
            {
                SetHint(conflict, Theme.Danger);
                return;
            }

            ResultQuickHotkey = Hotkey.CloneValid(_fields[0].Value);
            ResultColorToggleHotkey = Hotkey.CloneValid(_fields[ColorFieldIndex].Value);
            ResultPresetHotkeys = new List<Hotkey>();
            for (int i = 0; i < Limits.PresetSlots; i++)
                ResultPresetHotkeys.Add(Hotkey.CloneValid(_fields[i + PresetFieldOffset].Value));
            ResultAutoEnabled = _tglAuto.Checked;
            ResultStartWithWindows = _tglAutostart.Checked;
            ResultApplyOnlyWhenFocused = _tglFocus.Checked;
            ResultAutoCheckUpdates = _tglUpdateCheck.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_capturingField != null)
            {
                Keys code = keyData & Keys.KeyCode;
                Keys mods = keyData & Keys.Modifiers;

                if (code == Keys.Escape && mods == Keys.None)
                {
                    EndCapture();
                    SetHint("Назначение сочетания отменено.", Theme.TextMuted);
                    return true;
                }
                if ((code == Keys.Back || code == Keys.Delete) && mods == Keys.None)
                {
                    _capturingField.Value = null;
                    EndCapture();
                    UpdateClearButtons();
                    ShowValidationHint(true);
                    return true;
                }
                if (Hotkey.IsModifierKey(code))
                {
                    return true;
                }

                int hm = 0;
                if ((mods & Keys.Control) != 0) hm |= HotkeyModifiers.Control;
                if ((mods & Keys.Shift) != 0) hm |= HotkeyModifiers.Shift;
                if ((mods & Keys.Alt) != 0) hm |= HotkeyModifiers.Alt;

                if (!Hotkey.IsBindableKey(code))
                {
                    SetHint("Клавиша " + Hotkey.KeyDisplayName(code) + " не подходит для назначения. Попробуйте другую.", Theme.Warning);
                    return true;
                }

                HotkeyField field = _capturingField;
                field.Value = new Hotkey(hm, code);
                EndCapture();
                UpdateClearButtons();
                ShowValidationHint(false);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { _tips.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Small dark-themed text prompt used for renaming presets.
    /// </summary>
    public sealed class PromptDialog : Form
    {
        private readonly TextBox _txt;
        private readonly Label _lblError;
        private readonly FlatButton _btnOk;
        private readonly FlatButton _btnCancel;
        private readonly int _maxLength;

        public string ResultText { get; private set; }

        public PromptDialog(string title, string caption, string initial, int maxLength)
        {
            _maxLength = maxLength > 0 ? maxLength : 48;
            Text = title;
            ClientSize = new Size(420, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            RoundedPanel card = new RoundedPanel();
            card.FillColor = Theme.Panel;
            card.StrokeColor = Theme.Border;
            card.CornerRadius = 14;
            card.BackColor = Theme.Bg;
            card.Bounds = new Rectangle(16, 14, 388, 92);
            Controls.Add(card);

            Label cap = new Label();
            cap.Text = caption;
            cap.Font = Theme.Small;
            cap.ForeColor = Theme.TextDim;
            cap.BackColor = Theme.Panel;
            cap.AutoSize = false;
            cap.UseMnemonic = false;
            cap.Bounds = new Rectangle(20, 13, 348, 20);
            cap.TextAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(cap);

            _txt = new TextBox();
            _txt.BorderStyle = BorderStyle.FixedSingle;
            _txt.BackColor = Theme.PanelAlt;
            _txt.ForeColor = Theme.Text;
            _txt.Font = Theme.BodyBold;
            _txt.Bounds = new Rectangle(20, 42, 348, 28);
            _txt.MaxLength = _maxLength;
            _txt.Text = initial ?? "";
            card.Controls.Add(_txt);

            _lblError = new Label();
            _lblError.Font = Theme.Small;
            _lblError.ForeColor = Theme.Danger;
            _lblError.BackColor = Theme.Bg;
            _lblError.AutoSize = false;
            _lblError.UseMnemonic = false;
            _lblError.Bounds = new Rectangle(20, 112, 380, 20);
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_lblError);

            _btnOk = new FlatButton();
            _btnOk.Kind = ButtonKind.Primary;
            _btnOk.Text = "Сохранить";
            _btnOk.Font = Theme.BodyBold;
            _btnOk.BackColor = Theme.Bg;
            _btnOk.Bounds = new Rectangle(420 - 16 - 118, 138, 118, 38);
            _btnOk.Click += delegate { Accept(); };
            Controls.Add(_btnOk);

            _btnCancel = new FlatButton();
            _btnCancel.Kind = ButtonKind.Secondary;
            _btnCancel.Text = "Отмена";
            _btnCancel.Font = Theme.SmallBold;
            _btnCancel.BackColor = Theme.Bg;
            _btnCancel.Bounds = new Rectangle(_btnOk.Left - 10 - 100, 138, 100, 38);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_btnCancel);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkTitleBar(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _txt.Focus();
            _txt.SelectAll();
        }

        private void Accept()
        {
            string value = (_txt.Text ?? "").Trim();
            if (value.Length == 0)
            {
                _lblError.Text = "Введите название.";
                _txt.Focus();
                return;
            }
            if (value.Length > _maxLength) value = value.Substring(0, _maxLength);
            ResultText = value;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                Accept();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    /// <summary>
    /// Dialog shown when a new game profile is created: lists running windowed processes
    /// that are not bound to any profile yet. Can also create an empty profile.
    /// </summary>
    public sealed class ProcessPickerDialog : Form
    {
        private readonly List<RunningWindowProcess> _items = new List<RunningWindowProcess>();
        private readonly ListBox _list;
        private readonly FlatButton _btnPick;
        private readonly FlatButton _btnBlank;
        private readonly FlatButton _btnCancel;
        private readonly Label _lblHint;

        public RunningWindowProcess SelectedProcess { get; private set; }

        public ProcessPickerDialog(List<RunningWindowProcess> processes)
        {
            if (processes != null)
            {
                for (int i = 0; i < processes.Count; i++)
                {
                    RunningWindowProcess p = processes[i];
                    if (p != null && !string.IsNullOrEmpty(p.Executable)) _items.Add(p);
                }
            }

            Text = "GameTune — новая игра";
            ClientSize = new Size(480, 436);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = MakeLabel("Новая игра", Theme.H2, Theme.Text, 24, 12, 400, 28, Theme.Bg);
            Controls.Add(title);
            Label sub = MakeLabel("Выберите запущенный процесс, чтобы создать для него профиль.",
                Theme.Small, Theme.TextDim, 25, 40, 430, 20, Theme.Bg);
            Controls.Add(sub);

            RoundedPanel card = new RoundedPanel();
            card.FillColor = Theme.PanelAlt;
            card.StrokeColor = Theme.Border;
            card.CornerRadius = 14;
            card.BackColor = Theme.Bg;
            card.Bounds = new Rectangle(24, 70, 432, 252);
            Controls.Add(card);

            _list = new ListBox();
            _list.BorderStyle = BorderStyle.None;
            _list.BackColor = Theme.PanelAlt;
            _list.ForeColor = Theme.Text;
            _list.Font = Theme.Body;
            _list.DrawMode = DrawMode.OwnerDrawFixed;
            _list.ItemHeight = 44;
            _list.IntegralHeight = false;
            _list.SelectionMode = SelectionMode.One;
            _list.Bounds = new Rectangle(10, 10, 412, 232);
            _list.DrawItem += OnDrawItem;
            _list.DoubleClick += delegate { AcceptPick(); };
            card.Controls.Add(_list);

            for (int i = 0; i < _items.Count; i++) _list.Items.Add(_items[i].Title);

            _lblHint = MakeLabel(_items.Count > 0
                    ? "Уже добавленные в профили .exe в списке не показываются."
                    : "Запущенные программы не найдены — можно создать пустой профиль.",
                Theme.Small, Theme.TextMuted, 26, 332, 430, 18, Theme.Bg);
            Controls.Add(_lblHint);

            _btnCancel = new FlatButton();
            _btnCancel.Kind = ButtonKind.Ghost;
            _btnCancel.Text = "Отмена";
            _btnCancel.Font = Theme.SmallBold;
            _btnCancel.BackColor = Theme.Bg;
            _btnCancel.Bounds = new Rectangle(24, 374, 100, 38);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_btnCancel);

            _btnBlank = new FlatButton();
            _btnBlank.Kind = ButtonKind.Secondary;
            _btnBlank.Text = "Пустой профиль";
            _btnBlank.Font = Theme.SmallBold;
            _btnBlank.BackColor = Theme.Bg;
            _btnBlank.Bounds = new Rectangle(134, 374, 140, 38);
            _btnBlank.Click += delegate { AcceptBlank(); };
            Controls.Add(_btnBlank);

            _btnPick = new FlatButton();
            _btnPick.Kind = ButtonKind.Primary;
            _btnPick.Text = "Создать профиль";
            _btnPick.Font = Theme.SmallBold;
            _btnPick.BackColor = Theme.Bg;
            _btnPick.Bounds = new Rectangle(306, 374, 150, 38);
            _btnPick.Enabled = _items.Count > 0;
            _btnPick.Click += delegate { AcceptPick(); };
            Controls.Add(_btnPick);
        }

        private static Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h, Color backColor)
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

        private void OnDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color bg = selected ? Theme.PanelHover : Theme.PanelAlt;
            using (SolidBrush brush = new SolidBrush(bg))
                e.Graphics.FillRectangle(brush, e.Bounds);
            RunningWindowProcess item = _items[e.Index];
            Rectangle titleRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 5, e.Bounds.Width - 24, 18);
            Rectangle exeRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 23, e.Bounds.Width - 24, 16);
            TextRenderer.DrawText(e.Graphics, item.Title, Theme.SmallBold, titleRect,
                selected ? Theme.Text : Color.FromArgb(226, 233, 243), Theme.LeftMiddle);
            TextRenderer.DrawText(e.Graphics, item.Executable, Theme.Small, exeRect,
                selected ? Theme.TextDim : Theme.TextMuted, Theme.LeftMiddle);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkTitleBar(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_items.Count > 0)
            {
                _list.SelectedIndex = 0;
                _list.Focus();
            }
        }

        private void AcceptPick()
        {
            if (_list.SelectedIndex < 0 || _list.SelectedIndex >= _items.Count) return;
            SelectedProcess = _items[_list.SelectedIndex];
            DialogResult = DialogResult.OK;
            Close();
        }

        private void AcceptBlank()
        {
            SelectedProcess = null;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                if (_list.SelectedIndex >= 0) AcceptPick();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
