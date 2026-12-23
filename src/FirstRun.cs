// 처음 설정 마법사: 처음 켤 때(설정에 firstrun.done 이 없을 때) 한 번, 그 뒤엔 '설정 › 처음 설정 다시' 로.
// ① 모양 → ② 시작 → ③ 조작 → ④ 연동 → ⑤ 실험실 → ⑥ 끝. 바꾸는 즉시 저장하고, 아무것도 안 고르면 아무 값도 쓰지 않는다.
// 마우스 · 키보드(↑↓ · Tab · ←→ · Enter/Space · Esc) · 게임 컨트롤러(방향 · 스틱 · A · B · Y · Start · LB/RB)로 조작.
// 마법사 창이 앞에 있는 동안은 컨트롤러 입력을 마법사가 받고, 엔진은 마우스 · 키를 보내지 않는다(Engine.Captured).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;
using WKeys = System.Windows.Forms.Keys;

namespace ControlNow
{
    public static class FirstRun
    {
        public const string DoneKey = "firstrun.done";
        public static bool Pending => !Kit.GetBool(DoneKey, false);
        /// <summary>시험용: 레지스트리(로그인 시 시작) · 시스템 튜닝 · 관리자 다시 시작 · 네트워크를 실제로 하지 않음</summary>
        public static bool DryRun;
        static bool _running;

        /// <summary>마법사를 연다 (모달). 테마 · 언어를 바꾸면 그 모양으로 다시 연다. 끝나면 메인 창을 새로 그림</summary>
        public static void Run(Form owner, int step = 0)
        {
            if (_running) return;
            _running = true;
            try
            {
                Kit.Set(DoneKey, true);   // 열면 '본 것' (중간에 닫아도 다시 뜨지 않음)
                string look0 = Kit.Get("theme", "auto") + "|" + Kit.Get("lang", "auto");
                while (true)
                {
                    using (var w = new WizardForm(step))
                    {
                        if (owner != null && owner.Visible) w.ShowDialog(owner); else { w.StartPosition = FormStartPosition.CenterScreen; w.ShowInTaskbar = true; w.ShowDialog(); }
                        if (w.RestartAt < 0) break;
                        step = w.RestartAt;
                    }
                    I18n.Init(Kit.Get("lang", "auto")); Kit.ApplyTheme();
                }
                if (MainForm.Exiting || owner == null || owner.IsDisposed) return;
                if (Kit.Get("theme", "auto") + "|" + Kit.Get("lang", "auto") != look0) Kit.RequestRebuild();
                else (owner as KitForm)?.RefreshPage();
            }
            finally { _running = false; if (Engine.Instance != null) Engine.Instance.Captured = false; }
        }

        // ── 개발 · 검수용 (포터블 사본에서만: 이 PC 의 실제 설정을 건드리지 않게) ──
        static bool PortableOnly(string what)
        {
            if (Kit.Portable) return true;
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "ControlNow-" + what + ".txt"), "refused: run from a portable copy (portable.txt next to the exe)");
            return false;
        }

        /// <summary>--shot-wizard &lt;폴더&gt; [--en] : 단계마다 라이트 · 다크를 화면 밖에서 찍음</summary>
        public static int DevShots(string[] args)
        {
            if (!PortableOnly("shot-wizard")) return 3;
            DryRun = true; DevShot.On = true;
            string dir = args[1]; Directory.CreateDirectory(dir);
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            bool en = args.Contains("--en");
            I18n.Init(en ? "en" : "ko");
            string keep = Kit.Get("theme", "auto");
            try
            {
                foreach (var th in new[] { "light", "dark", "claude-light" })
                {
                    Kit.Set("theme", th); Kit.ApplyTheme();
                    for (int i = 0; i < WizardForm.Steps.Length; i++)
                    {
                        using (var w = new WizardForm(i) { Offscreen = true })
                        {
                            w.Show(); Pump(700);
                            if (i == 1) { w.FocusAt(1); Pump(150); }   // 포커스 테두리도 보이게
                            w.CaptureTo(Path.Combine(dir, $"ControlNow-wizard{i + 1}-{th}{(en ? "-en" : "")}.png"));
                            w.Close();
                        }
                        Pump(150);
                    }
                    // 설정 페이지의 '처음 설정 다시' 카드
                    MainForm.Demo();
                    var mf = new MainForm { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false };
                    mf.Location = new Point(SystemInformation.VirtualScreen.Right + 200, SystemInformation.VirtualScreen.Top + 50);
                    mf.Show(); Pump(600); mf.ShowPage("settings"); Pump(500);
                    WizardForm.CaptureWindow(mf, Path.Combine(dir, $"ControlNow-settings-{th}{(en ? "-en" : "")}.png"));
                    mf.MarkRebuilding(); mf.Close(); mf.Dispose(); Pump(150);
                }
            }
            finally { Kit.Set("theme", keep); }
            return 0;
        }

        /// <summary>--wizard-test : 키보드 · 컨트롤러 조작과 '안 고르면 안 바뀜'을 화면 밖 창으로 시험 (결과: data\wizard-test.txt)</summary>
        public static int DevTest()
        {
            if (!PortableOnly("wizard-test")) return 3;
            DryRun = true; DevShot.On = true;
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            I18n.Init("ko"); Kit.ApplyTheme();
            var log = new List<string>(); bool ok = true;
            void Check(bool c, string what) { log.Add((c ? "PASS " : "FAIL ") + what); ok &= c; }
            string setPath = Path.Combine(Kit.DataDir, "settings.json");
            Dictionary<string, object> Snap() { try { return File.Exists(setPath) ? MiniJson.Obj(MiniJson.Parse(File.ReadAllText(setPath))) ?? new Dictionary<string, object>() : new Dictionary<string, object>(); } catch { return new Dictionary<string, object>(); } }
            string Diff(Dictionary<string, object> a, Dictionary<string, object> b) => string.Join(",", a.Keys.Union(b.Keys).Where(k => !(a.TryGetValue(k, out var x) && b.TryGetValue(k, out var y) && Equals(Convert.ToString(x), Convert.ToString(y)))));
            PadState P(Pad b = Pad.None, float lx = 0, float ly = 0) => new PadState { Connected = true, Buttons = b, LX = lx, LY = ly };
            void Tap(WizardForm w, Pad b) { w.PadInput(P(), 0.016); w.PadInput(P(b), 0.016); w.PadInput(P(), 0.016); Pump(60); }

            // 1) 다음만 눌러 끝까지: 설정 값이 하나도 바뀌지 않아야 (완료 표시 말고)
            Kit.Set(DoneKey, null);
            var before = Snap();
            using (var w = new WizardForm(0) { Offscreen = true })
            {
                w.Show(); Pump(500); w.PadInput(P(), 0.016);
                for (int i = 0; i < WizardForm.Steps.Length - 1; i++) Tap(w, Pad.Start);
                Check(w.Step == WizardForm.Steps.Length - 1, $"Start x5 walks to the last step (step {w.Step + 1})");
                Tap(w, Pad.Start);
                Check(w.IsDisposed || !w.Visible, "Start on the last step closes the wizard ('시작하기')");
            }
            Pump(100);
            Check(Diff(before, Snap()) == "", "walking through without choosing anything changes no setting (" + Diff(before, Snap()) + ")");

            // 2) 컨트롤러: 이동 · 고르기 · 뒤로 · 건너뛰기
            bool rum0 = Engine.RumbleOn;
            using (var w = new WizardForm(0) { Offscreen = true })
            {
                w.Show(); Pump(500); w.PadInput(P(), 0.016);
                int f0 = w.FocusIndex;
                Tap(w, Pad.Down);
                Check(w.FocusIndex == f0 + 1, $"D-pad down moves focus ({f0} → {w.FocusIndex})");
                w.PadInput(P(ly: -1), 0.016); w.PadInput(P(), 0.016);
                Check(w.FocusIndex == f0 + 2, $"left stick down also moves focus (→ {w.FocusIndex})");
                Tap(w, Pad.Up); Tap(w, Pad.Up);
                Check(w.FocusIndex == f0, "D-pad up moves back");
                Tap(w, Pad.RB);
                Check(w.Step == 1, "RB = next step");
                w.FocusAt(1);
                Check(w.Focused_ is TCheck, "step 2 item 2 is a switch (" + w.Focused_?.Text + ")");
                Tap(w, Pad.A);
                Check(Engine.RumbleOn == !rum0, "A toggles the focused switch (vibration " + Engine.RumbleOn + ")");
                Tap(w, Pad.A);
                Check(Engine.RumbleOn == rum0, "A again toggles back");
                Tap(w, Pad.B);
                Check(w.Step == 0, "B = back");
                Tap(w, Pad.Y);
                Check(w.Step == WizardForm.Steps.Length - 1, "Y = skip to the end");
                // 길게 누르면 반복 (0.4초 뒤부터)
                w.ShowStep(2); Pump(200); w.FocusAt(0);
                int g0 = w.FocusIndex; for (int i = 0; i < 50; i++) w.PadInput(P(Pad.Down), 0.016); w.PadInput(P(), 0.016);
                Check(w.FocusIndex - g0 >= 3, $"holding down repeats ({w.FocusIndex - g0} moves in 0.8 s)");
                // 슬라이더: ←→ 로 값 바꿈
                var sl = w.FocusFirst<TSlider>();
                double sp0 = Engine.Speed;
                Tap(w, Pad.Right);
                Check(sl != null && Math.Abs(Engine.Speed - (sp0 + 100)) < 0.5, $"right on the speed slider = +100 ({sp0} → {Engine.Speed})");
                Tap(w, Pad.Left);
                Check(Math.Abs(Engine.Speed - sp0) < 0.5, "left = back");
                // 키보드
                w.ShowStep(0); Pump(200);
                int k0 = w.FocusIndex; w.Key(WKeys.Down);
                Check(w.FocusIndex == k0 + 1, "keyboard ↓ moves focus");
                w.Key(WKeys.Tab | WKeys.Shift);
                Check(w.FocusIndex == k0, "Shift+Tab moves back");
                w.Key(WKeys.PageDown);
                Check(w.Step == 1, "PageDown = next step");
                w.FocusAt(1); w.Key(WKeys.Space);
                Check(Engine.RumbleOn == !rum0, "Space toggles the focused switch");
                w.Key(WKeys.Enter);
                Check(Engine.RumbleOn == rum0, "Enter toggles back");
                w.Key(WKeys.Escape);
                Check(w.IsDisposed || !w.Visible, "Esc closes");
            }
            if (Engine.RumbleOn == rum0 && !before.ContainsKey("rumble")) Kit.Set("rumble", null);
            if (!before.ContainsKey("mouse.speed")) Kit.Set("mouse.speed", null);

            // 3) 마법사가 앞에 있는 동안 엔진은 마우스 · 키를 보내지 않음
            var sink = new RecordSink(); var e = new Engine(sink);
            void Run(PadState s, double secs) { for (double t = 0; t < secs; t += 0.008) e.Process(s, 0.008); }
            e.Captured = true; Run(P(Pad.A), 0.1); Run(P(lx: 1), 0.2); Run(P(), 0.05);
            Check(sink.Log.Count == 0, "engine sends nothing while the wizard has the controller");
            Run(P(Pad.A), 0.05); e.Captured = false; Run(P(Pad.A), 0.05); Run(P(), 0.05);
            Check(!sink.Log.Contains("mouse left down"), "a button still held when the wizard closes does not fire");
            Run(P(Pad.A), 0.05); Run(P(), 0.05);
            Check(sink.Log.Contains("mouse left down") && sink.Log.Contains("mouse left up"), "after the wizard: A clicks again");

            // 4) 진짜 첫 실행 흐름: 메인 창이 뜨면 마법사가 한 번 열리고 '본 것'으로 표시, 다음엔 안 열림 (창은 화면 밖)
            Kit.Set(DoneKey, null);
            DevShot.On = false;
            int opened = 0;
            var tm = new Timer { Interval = 200 };
            tm.Tick += (s, e2) => { var wz = Application.OpenForms.OfType<WizardForm>().FirstOrDefault(); if (wz != null) { opened++; wz.Close(); } };
            tm.Start();
            for (int round = 0; round < 2; round++)
            {
                var mf = new MainForm { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false };
                mf.Location = new Point(SystemInformation.VirtualScreen.Right + 200, SystemInformation.VirtualScreen.Top + 50);
                mf.Show(); Pump(2000);
                mf.MarkRebuilding(); mf.Close(); mf.Dispose(); Pump(100);
            }
            tm.Stop(); tm.Dispose(); MainForm.HideTray(); DevShot.On = true;
            Check(opened == 1 && !Pending, $"first start opens the wizard once and marks it seen (opened {opened}x, done {!Pending})");
            Kit.Set(DoneKey, before.ContainsKey(DoneKey) ? before[DoneKey] : null);

            log.Add(ok ? "ALL PASS" : "SOME FAILED");
            File.WriteAllText(Path.Combine(Kit.DataDir, "wizard-test.txt"), string.Join(Environment.NewLine, log));
            return ok ? 0 : 1;
        }

        internal static void Pump(int ms) { var end = DateTime.Now.AddMilliseconds(ms); while (DateTime.Now < end) { Application.DoEvents(); System.Threading.Thread.Sleep(10); } }
    }

    /// <summary>단계 표시 띠: ● 1 모양 — ● 2 시작 — …</summary>
    sealed class StepBar : Control
    {
        public int Current;
        public StepBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = T.Fh(56);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var t = T.Cur; var g = e.Graphics;
            Theme.HQ(g);
            using (var b = new SolidBrush(t.Window)) g.FillRectangle(b, ClientRectangle);
            int n = WizardForm.Steps.Length, pad = T.Dpi(28);
            float w = (Width - pad * 2f) / n, cy = Height / 2f, d = T.Dpi(24);
            for (int i = 0; i < n; i++)
            {
                float x = pad + i * w;
                bool done = i < Current, cur = i == Current;
                if (i < n - 1) using (var pen = new Pen(i < Current ? t.Accent : t.Border, T.Dpi(2))) g.DrawLine(pen, x + d + T.Dpi(4) + TextRenderer.MeasureText(I18n.T(WizardForm.Steps[i]), cur ? t.Bold : t.Font).Width + T.Dpi(6), cy, x + w - T.Dpi(6), cy);
                var r = new RectangleF(x, cy - d / 2, d, d);
                if (done || cur) using (var b = new SolidBrush(t.Accent)) g.FillEllipse(b, r);
                else using (var pen = new Pen(t.Border, T.Dpi(2))) g.DrawEllipse(pen, r);
                TextRenderer.DrawText(g, done ? "✓" : (i + 1).ToString(), t.Small, Rectangle.Round(r), done || cur ? t.AccentText : t.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, I18n.T(WizardForm.Steps[i]), cur ? t.Bold : t.Font, new Rectangle((int)(x + d + T.Dpi(6)), 0, (int)w, Height), cur ? t.Text : t.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    public sealed class WizardForm : ThemedForm
    {
        public static readonly string[] Steps = { "모양", "시작", "조작", "연동", "실험실", "끝" };
        public int Step { get; private set; }
        /// <summary>테마 · 언어를 바꿔 이 단계로 다시 열어야 함 (-1 = 아님)</summary>
        public int RestartAt = -1;
        public bool Offscreen;
        static bool DryRun => FirstRun.DryRun;

        readonly StepBar _bar = new StepBar { Dock = DockStyle.Top };
        readonly Panel _bottom;
        readonly Label _hint;
        readonly FlowLayoutPanel _btns;
        Control _host;
        readonly Panel[] _ring = new Panel[4];
        readonly Timer _pad = new Timer { Interval = 16 };
        readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        double _lastTick;
        Action _live;   // 단계마다 0.25초에 한 번 고칠 것 (컨트롤러 상태)

        // 이동할 수 있는 항목 (순서대로) + 고르기 · 값 바꾸기
        readonly List<Control> _items = new List<Control>();
        readonly Dictionary<Control, Action> _act = new Dictionary<Control, Action>();
        readonly Dictionary<Control, Action<int>> _adj = new Dictionary<Control, Action<int>>();
        int _fi;
        public int FocusIndex => _fi;
        public Control Focused_ => _fi >= 0 && _fi < _items.Count ? _items[_fi] : null;

        public WizardForm(int step)
        {
            T.DpiScale = T.FormScale(this);
            var t = T.Cur;
            Text = I18n.T("ControlNow 처음 설정");
            ShowMinMax = false; MinimizeBox = MaximizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            try { Icon = Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { }
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(Math.Min(T.Dpi(900), wa.Width - 40), Math.Min(T.Dpi(680), wa.Height - 40));
            MinimumSize = new Size(Math.Min(T.Dpi(720), wa.Width - 40), Math.Min(T.Dpi(520), wa.Height - 40));
            KeyPreview = true;

            _bottom = new Panel { Dock = DockStyle.Bottom, Height = Math.Max(T.Fh(70), T.Ch(32) + T.Dpi(30)), BackColor = Kit.Mix(t.Window, t.Text, t.Dark ? 0.04 : 0.03), Padding = new Padding(T.Dpi(24), T.Dpi(12), T.Dpi(18), T.Dpi(12)) };
            _btns = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0, T.Dpi(4), 0, 0) };
            _hint = new Label { Dock = DockStyle.Fill, ForeColor = t.SubText, Font = t.Small, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft,
                Text = I18n.T("🎮 방향 · 왼쪽 스틱 = 이동 · ←→ = 값 바꾸기 · A = 고르기 · B = 뒤로 · Y = 건너뛰기 · Start = 다음") + "\n" + I18n.T("⌨ ↑↓ · Tab = 이동 · ←→ = 값 바꾸기 · Enter · Space = 고르기 · PageUp/PageDown = 단계 · Esc = 닫기") };
            _bottom.Controls.Add(_hint); _bottom.Controls.Add(_btns);
            Controls.Add(_bar); Controls.Add(_bottom);
            for (int i = 0; i < 4; i++) { _ring[i] = new Panel { BackColor = t.Accent, Visible = false, Size = new Size(1, 1) }; Controls.Add(_ring[i]); }

            Activated += (s, e) => { if (Engine.Instance != null && !Offscreen) Engine.Instance.Captured = true; };
            Deactivate += (s, e) => { if (Engine.Instance != null) Engine.Instance.Captured = false; };
            FormClosed += (s, e) => { _pad.Stop(); _pad.Dispose(); if (Engine.Instance != null) Engine.Instance.Captured = false; };
            _pad.Tick += (s, e) =>
            {
                double now = _clock.Elapsed.TotalSeconds, dt = Math.Min(0.1, now - _lastTick); _lastTick = now;
                if (Form.ActiveForm != this) { _first = true; return; }   // 경고 창 등이 앞에 있으면 그쪽이 받음
                var m = new PadState { Connected = false };
                for (int i = 0; i < 4; i++)
                {
                    var s1 = XInput.Read(i); if (!s1.Connected) continue;
                    m.Connected = true; m.Buttons |= s1.Buttons;
                    if (Math.Abs(s1.LX) > Math.Abs(m.LX)) m.LX = s1.LX; if (Math.Abs(s1.LY) > Math.Abs(m.LY)) m.LY = s1.LY;
                    if (Math.Abs(s1.RY) > Math.Abs(m.RY)) m.RY = s1.RY;
                    m.LT = Math.Max(m.LT, s1.LT); m.RT = Math.Max(m.RT, s1.RT);
                }
                PadInput(m, dt);
            };
            var liveT = new Timer { Interval = 250 };
            liveT.Tick += (s, e) => _live?.Invoke();
            FormClosed += (s, e) => liveT.Dispose();
            Shown += (s, e) => { if (!Offscreen) { _pad.Start(); liveT.Start(); } UpdateRing(); };
            ShowStep(Math.Max(0, Math.Min(Steps.Length - 1, step)));
        }

        protected override void OnLoad(EventArgs e)
        {
            if (Offscreen)
            {
                // 화면 밖 (사용자 화면에 안 보이게) — 모든 모니터 오른쪽 바깥
                StartPosition = FormStartPosition.Manual;
                Location = new Point(SystemInformation.VirtualScreen.Right + 200, SystemInformation.VirtualScreen.Top + 50);
            }
            base.OnLoad(e);
        }

        // ── 단계 ──
        public void ShowStep(int i)
        {
            Step = i; _bar.Current = i; _bar.Invalidate();
            _items.Clear(); _act.Clear(); _adj.Clear(); _live = null;
            var old = _host;
            _host = KitForm.CardHost(f =>
            {
                switch (i)
                {
                    case 0: BuildLook(f); break;
                    case 1: BuildStart(f); break;
                    case 2: BuildControl(f); break;
                    case 3: BuildLink(f); break;
                    case 4: BuildLabs(f); break;
                    default: BuildDone(f); break;
                }
            });
            _host.Dock = DockStyle.Fill;
            SuspendLayout();
            if (old != null) { Controls.Remove(old); old.Dispose(); }
            Controls.Add(_host); _host.BringToFront();
            foreach (var r in _ring) r.BringToFront();
            ResumeLayout(true);
            if (_host.Tag is Action relayout) relayout();
            if (_host is ScrollableControl sc) sc.Scroll += (s, e) => UpdateRing();
            _host.MouseWheel += (s, e) => BeginInvoke(new Action(UpdateRing));

            // 아래 버튼: 뒤로 · 건너뛰기 · 다음(시작하기)
            _btns.Controls.Clear();
            bool last = i == Steps.Length - 1;
            var next = Btn(last ? "시작하기" : "다음", BtnKind.Primary, Next, false);
            next.Margin = new Padding(T.Dpi(6), 0, 0, 0);
            TButton skip = null, back = null;
            if (!last) { skip = Btn("건너뛰기", BtnKind.Normal, Skip, false); skip.Margin = new Padding(T.Dpi(6), 0, 0, 0); }
            if (i > 0) { back = Btn("뒤로", BtnKind.Normal, Back, false); back.Margin = new Padding(T.Dpi(6), 0, 0, 0); }
            _btns.Controls.Add(next); if (skip != null) _btns.Controls.Add(skip); if (back != null) _btns.Controls.Add(back);
            if (back != null) Reg(back, Back); if (skip != null) Reg(skip, Skip); Reg(next, Next);
            _live?.Invoke();
            FocusAt(last ? _items.Count - 1 : 0);   // 끝 단계는 '시작하기'에
        }

        void Next() { if (Step >= Steps.Length - 1) { Close(); return; } ShowStep(Step + 1); }
        void Back() { if (Step > 0) ShowStep(Step - 1); }
        void Skip() { if (Step < Steps.Length - 1) ShowStep(Steps.Length - 1); }   // 나머지를 그대로 두고 '끝'으로

        // ── 이동 · 고르기 ──
        T Reg<T>(T c, Action act = null, Action<int> adj = null) where T : Control
        {
            _items.Add(c);
            if (act != null) _act[c] = act;
            if (adj != null) _adj[c] = adj;
            c.MouseDown += (s, e) => { int k = _items.IndexOf(c); if (k >= 0) { _fi = k; UpdateRing(); } };
            return c;
        }
        TButton Btn(string text, BtnKind kind, Action a, bool reg = true)
        {
            var b = new TButton(text, kind, "");
            b.Click += (s, e) => a();
            if (reg) Reg(b, a);
            return b;
        }
        TCheck Check(string text, bool value, Action<bool> changed)
        {
            var c = new TCheck(text) { Checked = value };
            c.CheckedChanged += (s, e) => changed(c.Checked);
            return Reg(c, () => c.Checked = !c.Checked);
        }
        TCombo Combo(int width, object[] items, int sel, Action<int> changed)
        {
            var c = new TCombo(width, items) { SelectedIndex = Math.Max(0, sel) };
            c.SelectedIndexChanged += (s, e) => changed(c.SelectedIndex);
            return Reg(c, () => c.SelectedIndex = (c.SelectedIndex + 1) % c.Items.Count, d => c.SelectedIndex = Math.Max(0, Math.Min(c.Items.Count - 1, c.SelectedIndex + d)));
        }
        TSlider Slider(int min, int max, int value, int step, Func<int, string> fmt, Action<int> changed)
        {
            var s = new TSlider(min, max, 320) { Value = value };
            if (fmt != null) s.Format = fmt;
            s.ValueChanged += (o, e) => changed(s.Value);
            return Reg(s, null, d => s.Value += d * step);
        }

        public void FocusAt(int i)
        {
            if (_items.Count == 0) { _fi = -1; UpdateRing(); return; }
            _fi = Math.Max(0, Math.Min(_items.Count - 1, i));
            var c = _items[_fi];
            if (c is TInput ti) ti.Box.Focus(); else if (ContainsFocus && ActiveControl is TextBox) ActiveControl = null;
            if (_host is ScrollableControl sc && _host.Contains(c)) sc.ScrollControlIntoView(c);
            UpdateRing();
        }
        public T FocusFirst<T>() where T : Control { int k = _items.FindIndex(x => x is T); if (k >= 0) FocusAt(k); return k >= 0 ? (T)_items[k] : null; }
        void MoveFocus(int d) { if (_items.Count > 0) FocusAt((_fi + d + _items.Count) % _items.Count); }
        void Adjust(int d)
        {
            var c = Focused_;
            if (c != null && _adj.TryGetValue(c, out var a)) a(d);
            else if (c is TButton && _btns.Contains(c)) MoveFocus(d);   // 아래 버튼 줄에서는 ←→ 로 옆 버튼
        }
        void ActivateFocused()
        {
            var c = Focused_;
            if (c == null) return;
            if (_act.TryGetValue(c, out var a)) a();
            else if (c is TInput ti) ti.Box.Focus();
        }

        void UpdateRing()
        {
            if (IsDisposed) return;
            var c = Focused_;
            bool show = c != null && !c.IsDisposed && c.Visible && c.IsHandleCreated;
            Rectangle r = Rectangle.Empty;
            if (show)
            {
                r = RectangleToClient(c.RectangleToScreen(c.ClientRectangle));
                r.Inflate(T.Dpi(4), T.Dpi(3));
                // 내용 칸(스크롤) 안이면 그 밖으로 나간 부분은 그리지 않음
                var clip = _host != null && _host.Contains(c) ? RectangleToClient(_host.RectangleToScreen(_host.ClientRectangle)) : ClientRectangle;
                if (!clip.IntersectsWith(r)) show = false;
                else r = Rectangle.Intersect(r, new Rectangle(clip.X - T.Dpi(2), clip.Y, clip.Width + T.Dpi(4), clip.Height));
            }
            int k = Math.Max(2, T.Dpi(2));
            if (show)
            {
                _ring[0].Bounds = new Rectangle(r.X, r.Y, r.Width, k);
                _ring[1].Bounds = new Rectangle(r.X, r.Bottom - k, r.Width, k);
                _ring[2].Bounds = new Rectangle(r.X, r.Y, k, r.Height);
                _ring[3].Bounds = new Rectangle(r.Right - k, r.Y, k, r.Height);
            }
            foreach (var p in _ring) { p.Visible = show; if (show) p.BringToFront(); }
        }

        // ── 키보드 ──
        protected override bool ProcessCmdKey(ref Message msg, WKeys keyData) => Key(keyData) || base.ProcessCmdKey(ref msg, keyData);
        /// <summary>처리했으면 true</summary>
        public bool Key(WKeys k)
        {
            bool typing = ActiveControl is TextBox;
            switch (k)
            {
                case WKeys.Up: MoveFocus(-1); return true;
                case WKeys.Down: MoveFocus(1); return true;
                case WKeys.Tab: MoveFocus(1); return true;
                case WKeys.Tab | WKeys.Shift: MoveFocus(-1); return true;
                case WKeys.Escape: Close(); return true;
                case WKeys.PageDown: Next(); return true;
                case WKeys.PageUp: Back(); return true;
            }
            if (typing) return false;   // 입력 칸: ←→ · Space · 글자는 그 칸으로
            switch (k)
            {
                case WKeys.Left: Adjust(-1); return true;
                case WKeys.Right: Adjust(1); return true;
                case WKeys.Enter: case WKeys.Space: ActivateFocused(); return true;
            }
            return false;
        }

        // ── 컨트롤러 ──
        Pad _prevPad; bool _first = true; int _dir; double _dirT;
        public void PadInput(PadState s, double dt)
        {
            var b = s.Connected ? s.Buttons : Pad.None;
            if (_first) { _first = false; _prevPad = b; _dir = -1; return; }   // 마법사를 연 버튼을 아직 누르고 있으면 무시
            int dir = (b & Pad.Up) != 0 || s.LY > 0.55f ? 1 : (b & Pad.Down) != 0 || s.LY < -0.55f ? 2 : (b & Pad.Left) != 0 || s.LX < -0.55f ? 3 : (b & Pad.Right) != 0 || s.LX > 0.55f ? 4 : 0;
            if (dir != _dir) { bool fresh = _dir >= 0; _dir = dir; _dirT = 0; if (dir != 0 && fresh) Dir(dir); }
            else if (dir != 0) { _dirT += dt; if (_dirT >= 0.4) { _dirT -= 0.1; Dir(dir); } }
            if (Math.Abs(s.RY) > 0.25f && _host is ScrollableControl sc)
            {
                var p = sc.AutoScrollPosition;
                sc.AutoScrollPosition = new Point(-p.X, Math.Max(0, -p.Y - (int)(s.RY * T.Dpi(900) * dt)));
                UpdateRing();
            }
            Pad pressed = b & ~_prevPad; _prevPad = b;
            if (pressed == 0 || IsDisposed) return;
            if ((pressed & Pad.A) != 0) ActivateFocused();
            else if ((pressed & Pad.B) != 0 || (pressed & Pad.LB) != 0) Back();
            else if ((pressed & Pad.Y) != 0) Skip();
            else if ((pressed & Pad.Start) != 0 || (pressed & Pad.RB) != 0) Next();
        }
        void Dir(int d) { if (d == 1) MoveFocus(-1); else if (d == 2) MoveFocus(1); else Adjust(d == 3 ? -1 : 1); }

        // ── 화면 밖 캡처 (검수용) ──
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
        public void CaptureTo(string path) => CaptureWindow(this, path);
        public static void CaptureWindow(Form f, string path)
        {
            using (var bmp = new Bitmap(f.Width, f.Height))
            {
                using (var g = Graphics.FromImage(bmp)) { var hdc = g.GetHdc(); try { PrintWindow(f.Handle, hdc, 2); } finally { g.ReleaseHdc(hdc); } }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // ═══ ① 모양 ═══
        void BuildLook(FlowLayoutPanel f)
        {
            KitForm.Header(f, "ControlNow 에 오신 것을 환영합니다", "게임 컨트롤러로 PC 를 조작하기 전에 몇 가지만 정합니다. 모두 건너뛰어도 되고, 나중에 '설정 › 처음 설정 다시'로 다시 열 수 있습니다.");
            var c = new TCard("모양", "화면 테마와 언어");
            var choices = Kit.ThemeChoices;
            KitForm.Row(c, "테마", Combo(300, choices.Select(Kit.ThemeLabel).Cast<object>().ToArray(), Array.IndexOf(choices, Kit.Get("theme", "auto")), k =>
            {
                Kit.Set("theme", choices[k]); RestartAt = 0; BeginInvoke(new Action(Close));
            }));
            var langs = new[] { "auto", "ko", "en" };
            KitForm.Row(c, "언어", Combo(300, new object[] { "자동 (Windows 언어)", "한국어", "English" }, Array.IndexOf(langs, Kit.Get("lang", "auto")), k =>
            {
                Kit.Set("lang", langs[k]); RestartAt = 0; BeginInvoke(new Action(Close));
            }));
            KitForm.Full(c, KitForm.Sub("기본은 '자동' — Windows 의 밝은/어두운 모드와 표시 언어를 따라갑니다."));
            f.Controls.Add(c);
            var pc = new TCard("컨트롤러로 이 창 조작", "이 창이 앞에 있는 동안은 컨트롤러가 마우스 대신 이 창을 움직입니다.");
            KitForm.Full(pc, L.Text("방향 버튼 · 왼쪽 스틱으로 항목을 옮기고, A 로 고르고, ←→ 로 값을 바꿉니다. Start 는 다음, B 는 뒤로, Y 는 나머지 건너뛰기입니다.", true, 760));
            f.Controls.Add(pc);
        }

        // ═══ ② 시작 ═══
        void BuildStart(FlowLayoutPanel f)
        {
            KitForm.Header(f, "시작", "ControlNow 는 알림 영역에서 조용히 돌며 컨트롤러 입력을 마우스 · 키로 바꿉니다.");
            var c = new TCard("Windows 와 함께");
            KitForm.Full(c, Check("Windows 에 로그인하면 알림 영역에서 시작", DryRun ? false : MainForm.AutoRun, v => { if (!DryRun) MainForm.AutoRun = v; }));
            KitForm.Full(c, Check("켜고 끌 때 진동으로 알리기", Engine.RumbleOn, v => Engine.RumbleOn = v));
            KitForm.Full(c, Check("무선 컨트롤러 배터리가 부족하면 알리기", Engine.BatteryAlert, v => Engine.BatteryAlert = v));
            KitForm.Full(c, Check("업데이트를 자동으로 확인 (하루 한 번)", Updater.AutoCheck, v => Kit.Set("update.auto", v)));
            f.Controls.Add(c);
            if (!Kit.IsAdmin)
            {
                var a = new TCard("관리자 권한 (선택)", "작업 관리자 · 일부 게임 런처처럼 관리자로 실행된 창은, ControlNow 도 관리자 권한이어야 조작할 수 있습니다.");
                var btn = Btn("관리자 권한으로 다시 시작", BtnKind.Normal, () =>
                {
                    if (DryRun) return;
                    // UAC 를 허락하면 관리자로 다시 켜고 이 마법사의 다음 단계부터 이어서
                    if (Kit.RelaunchElevated("--setup " + (Step + 2))) { MainForm.ExitForRelaunch(); }
                });
                KitForm.Full(a, L.Row(btn, L.Text("지금만 해당 (권한 요청 창이 뜹니다). 필요할 때 '설정'에서도 할 수 있습니다.", true, 460)));
                f.Controls.Add(a);
            }
            var h = new TCard("켜기 · 끄기");
            KitForm.Full(h, L.Text("컨트롤러의 가이드(Xbox) 버튼, 또는 Back + Start 를 1초 누르면 켜고 끕니다 (진동으로 알려 줌).", true, 760));
            KitForm.Full(h, L.Text("창을 닫아도 알림 영역에서 계속 동작합니다. 끝내려면 아이콘을 오른쪽 클릭하세요.", true, 760));
            f.Controls.Add(h);
        }

        // ═══ ③ 조작 ═══
        void BuildControl(FlowLayoutPanel f)
        {
            KitForm.Header(f, "조작", "자주 바꾸는 것만 모았습니다. 버튼마다 할 일 · 매크로 · 앱별 프로필은 메인 창의 '버튼' · '매크로' 탭에서 정합니다.");
            var st = new TCard("컨트롤러");
            var conn = L.Text("", true, 760);
            KitForm.Full(st, conn);
            _live = () =>
            {
                if (conn.IsDisposed) return;
                if (DevShot.On) { conn.Text = I18n.T("● 1개 연결됨 · 배터리 보통"); return; }
                int n = 0, bat = -1;
                for (int i = 0; i < 4; i++) { var s = XInput.Read(i); if (!s.Connected) continue; n++; if (bat < 0) bat = XInput.Battery(i); }
                conn.Text = n == 0 ? I18n.T("○ 연결된 컨트롤러가 없습니다 — Xbox 컨트롤러(XInput)를 USB · 무선으로 연결하세요. DualSense · 스위치 프로는 Steam Input 이나 DS4Windows 로.")
                    : "● " + I18n.F("{0}개 연결됨 · 배터리 {1}", n, Program.BatteryText(bat));
            };
            f.Controls.Add(st);

            var roles = new[] { "mouse", "scroll", "arrows", "none" };
            object[] roleNames = { "마우스", "스크롤", "방향키", "없음" };
            var c = new TCard("스틱");
            KitForm.Row(c, "왼쪽 스틱", Combo(220, roleNames, Array.IndexOf(roles, Engine.LeftRole), k => Engine.LeftRole = roles[k]));
            if (Array.IndexOf(roles, Engine.RightRole) >= 0)   // 🧪 튕기기 제스처를 쓰는 중이면 여기서 건드리지 않음
                KitForm.Row(c, "오른쪽 스틱", Combo(220, roleNames, Array.IndexOf(roles, Engine.RightRole), k => Engine.RightRole = roles[k]));
            KitForm.Row(c, "마우스 빠르기 (px/초)", L.Stack(Slider(200, 4000, (int)Engine.Speed, 100, v => v.ToString(), v => Engine.Speed = v), L.Text("스틱을 끝까지 밀 때 1초에 움직이는 거리 (기본 1400)", true)));
            KitForm.Row(c, "스크롤", Check("방향 반대로", Engine.ScrollInvert, v => Engine.ScrollInvert = v));
            f.Controls.Add(c);

            var g = new TCard("게임 중 자동 멈춤", "게임에서는 컨트롤러가 게임에 그대로 가야 하므로, 맨 앞 창이 전체 화면 게임이면 ControlNow 가 잠시 멈춥니다.");
            KitForm.Full(g, Check("전체 화면 게임 · 목록의 프로그램이 앞에 있으면 멈춤", Engine.AutoPause, v => Engine.AutoPause = v));
            f.Controls.Add(g);

            var q = new TCard("기본 배치");
            KitForm.Full(q, L.Text("왼쪽 스틱 = 마우스 · 오른쪽 스틱 = 스크롤 · A = 클릭 · B = 오른쪽 클릭 · X = 지우기 · Y = 화상 키보드 · 방향 = 방향키 · LB/RB = 뒤로/앞으로 · LT/RT = 볼륨 · Back = 작업 보기 · Start = Win 키 · RS = Enter", true, 760));
            f.Controls.Add(q);
        }

        // ═══ ④ 연동 ═══
        void BuildLink(FlowLayoutPanel f)
        {
            KitForm.Header(f, "연동", "Now 시리즈 앱과 이어 씁니다. 없어도 ControlNow 는 그대로 동작하니 건너뛰어도 됩니다.");
            var rn = new TCard("ReNow", "리플레이 녹화기 — 버튼에 'ReNow › 리플레이 저장'을 걸면 게임 중에도 컨트롤러로 저장합니다");
            bool rnOk = !DryRun && Integrations.ReNowAvailable;
            KitForm.Full(rn, L.Text(rnOk ? I18n.T("● ReNow 가 켜져 있어 바로 연동됩니다.") : I18n.T("○ ReNow 가 꺼져 있거나 로컬 API 가 꺼져 있습니다 (ReNow › 연동 · 공유)."), !rnOk, 760));
            KitForm.Full(rn, L.Row(Btn("ReNow 받기", BtnKind.Normal, () => { if (!DryRun) Kit.Open("https://kgy9948.github.io/ReNow/"); })));
            f.Controls.Add(rn);

            var dc = new TCard("DeckNow", "PC 컨트롤 덱 — 폰과 같은 방식으로 PIN 을 넣어 연결하면, 덱 버튼을 컨트롤러 버튼에 걸 수 있습니다");
            bool paired = Integrations.DeckToken.Length > 0;
            var status = L.Text(paired ? I18n.T("● 연결됨") : I18n.T("○ 연결 안 됨 — DeckNow 창의 PIN 6자리를 넣으세요"), !paired, 760);
            var pin = Reg(new TInput(140));
            TButton pairBtn = null;
            pairBtn = Btn(paired ? "다시 연결" : "연결", BtnKind.Primary, async () =>
            {
                if (DryRun) return;
                pairBtn.Enabled = false; status.Text = I18n.T("연결 중…");
                var err = await Integrations.PairDeck(pin.Text);
                if (IsDisposed) return;
                pairBtn.Enabled = true;
                if (err != null) { status.Text = err; return; }
                try
                {
                    var list = await Integrations.DeckButtons();
                    Kit.Set("deck.cache", string.Join("\n", list.Select(x => x.id + "\t" + x.label.Replace("\t", " "))));
                    if (!IsDisposed) status.Text = I18n.F("● 덱 버튼 {0}개를 불러왔습니다 — '버튼' 탭에서 'DeckNow 버튼'으로 고르세요", list.Count);
                }
                catch (Exception ex) { if (!IsDisposed) status.Text = ex.Message; }
            });
            pin.Box.KeyDown += (s, e) => { if (e.KeyCode == WKeys.Enter) { e.SuppressKeyPress = true; _act[pairBtn](); } };
            KitForm.Row(dc, "PIN", L.Row(pin, pairBtn));
            KitForm.Full(dc, status);
            KitForm.Full(dc, L.Row(Btn("DeckNow 받기", BtnKind.Normal, () => { if (!DryRun) Kit.Open("https://kgy9948.github.io/DeckNow/"); })));
            f.Controls.Add(dc);
        }

        // ═══ ⑤ 실험실 ═══
        void BuildLabs(FlowLayoutPanel f)
        {
            var t = T.Cur;
            KitForm.Header(f, "실험실", "아직 다듬는 중인 기능입니다. 모두 기본으로 꺼져 있고, 꺼 두면 ControlNow 동작에 아무 영향이 없습니다. 지금 켜지 않아도 메인 창 '실험실'에서 언제든 켤 수 있습니다.");
            var warn = new TCard("주의");
            var wl = L.Text(I18n.T(Labs.Warning), false, 760); wl.ForeColor = t.Warn; wl.Font = t.Bold;
            KitForm.Full(warn, wl);
            f.Controls.Add(warn);

            var c = new TCard("실험 기능");
            void Lab(string key, string name, string desc)
            {
                KitForm.Full(c, Check("🧪 " + I18n.T(name), Labs.On(key), v => Labs.Set(key, v)));
                var d = KitForm.Sub(I18n.T(desc)); d.MaximumSize = new Size(T.Dpi(740), 0);
                d.Margin = new Padding(T.Dpi(30), 0, 0, T.Dpi(8));
                c.Body.Controls.Add(d, 0, c.Body.RowCount++); c.Body.SetColumnSpan(d, 2);
            }
            Lab(Labs.Smooth, "커서 부드럽게", "스틱 마우스 입력을 아주 짧게 평균 내어 손떨림과 급한 꺾임을 줄입니다. 커서가 조금 늦게 따라올 수 있습니다.");
            Lab(Labs.Gesture, "오른쪽 스틱 튕기기 제스처", "켜면 '스틱 · 트리거'에서 오른쪽 스틱 역할로 '튕기기 제스처'를 고를 수 있습니다. 스틱을 끝까지 튕기면 그 방향의 동작을 한 번 합니다 (아래에서 정함). 끄면 스크롤로 돌아갑니다.");
            Lab(Labs.ClickRumble, "누를 때 진동", "버튼 동작이 실행될 때마다 컨트롤러가 짧게 떨려 눌렸음을 알려 줍니다. 배터리를 조금 더 씁니다.");
            Lab(Labs.Wrap, "화면 끝 넘기기", "스틱 마우스로 커서를 화면 끝까지 밀면 반대쪽 끝으로 넘어갑니다 (여러 모니터는 전체를 한 화면으로 봄). 일부 게임 · 원격 데스크톱에서는 이상하게 움직일 수 있습니다.");
            Lab(Labs.FastPoll, "빠른 입력 읽기", "컨트롤러를 약 4 ms 마다 읽어(기본은 약 16 ms) 누른 뒤 반응까지의 지연을 줄입니다. 이 앱 안의 고해상도 타이머만 쓰고 시스템 전체 타이머는 바꾸지 않지만, CPU · 배터리를 조금 더 씁니다.");
            f.Controls.Add(c);

            // 🧪 시스템 튜닝: 메인 창과 똑같이 경고 창 → 원래 값 백업 → 바꿈
            var sc = new TCard("🧪 " + I18n.T("시스템 튜닝"), "Windows 설정을 바꾸는 실험 기능입니다. 켤 때 무엇을 바꾸는지 경고가 나오고, 바꾸기 전 값을 백업해 두었다가 끄면 정확히 되돌립니다.");
            foreach (var tw in SysLabs.All)
            {
                var tweak = tw;
                TCheck ck = null; bool busy = false;
                ck = Check("🧪 ⚙ " + I18n.T(tw.Name), !DryRun && Labs.On(tw.Id) && SysLabs.Changed(tw), v =>
                {
                    if (busy || DryRun) return;
                    string err;
                    if (v) { if (!MainForm.SysWarning(this, tweak)) { busy = true; ck.Checked = false; busy = false; return; } err = SysLabs.Enable(tweak); }
                    else err = SysLabs.Disable(tweak);
                    if (err == null) return;
                    busy = true; ck.Checked = !v; busy = false;
                    Dialogs.Error(this, I18n.T(v ? "바꾸지 못해 원래대로 두었습니다." : "원래 값으로 되돌리지 못했습니다. 백업은 그대로 남아 있으니 나중에 다시 끄거나 '모두 되돌리기'를 눌러 보세요.") + "\n\n" + err
                        + (Kit.IsAdmin ? "" : "\n\n" + I18n.T("관리자 권한이 필요할 수 있습니다. 설정 › '관리자 권한으로 다시 시작' 뒤 다시 해 보세요.")));
                });
                KitForm.Full(sc, ck);
                var d = KitForm.Sub(I18n.T(tw.Desc)); d.MaximumSize = new Size(T.Dpi(740), 0);
                d.Margin = new Padding(T.Dpi(30), 0, 0, T.Dpi(8));
                sc.Body.Controls.Add(d, 0, sc.Body.RowCount++); sc.Body.SetColumnSpan(d, 2);
            }
            f.Controls.Add(sc);
        }

        // ═══ ⑥ 끝 ═══
        void BuildDone(FlowLayoutPanel f)
        {
            KitForm.Header(f, "준비 끝", "아래처럼 정했습니다. 모두 '설정'과 각 탭에서 언제든 바꿀 수 있고, '설정 › 처음 설정 다시'로 이 마법사를 다시 열 수 있습니다.");
            var c = new TCard("요약");
            string On(bool b) => I18n.T(b ? "켬" : "끔");
            string Role(string r) => I18n.T(r == "mouse" ? "마우스" : r == "scroll" ? "스크롤" : r == "arrows" ? "방향키" : r == "gesture" ? "튕기기 제스처" : "없음");
            string lang = Kit.Get("lang", "auto");
            void R(string k, string v) => KitForm.Row(c, k, L.Text(v, false, 520));
            R("테마", I18n.T(Kit.ThemeLabel(Kit.Get("theme", "auto"))));
            R("언어", lang == "ko" ? "한국어" : lang == "en" ? "English" : I18n.T("자동 (Windows 언어)"));
            R("로그인할 때 시작", On(!DryRun && MainForm.AutoRun));
            R("진동 · 배터리 알림", On(Engine.RumbleOn) + " · " + On(Engine.BatteryAlert));
            R("스틱", I18n.T("왼쪽") + " " + Role(Engine.LeftRole) + " · " + I18n.T("오른쪽") + " " + Role(Engine.RightRole) + " · " + (int)Engine.Speed + " px/s" + (Engine.ScrollInvert ? " · " + I18n.T("스크롤 반대로") : ""));
            R("게임 중 자동 멈춤", On(Engine.AutoPause));
            R("DeckNow", Integrations.DeckToken.Length > 0 ? I18n.T("연결됨") : I18n.T("연결 안 됨"));
            int labs = Labs.Plain.Count(Labs.On) + SysLabs.All.Count(x => Labs.On(x.Id));
            R("실험 기능", labs == 0 ? I18n.T("모두 끔") : I18n.F("{0}개 켬", labs));
            f.Controls.Add(c);
            var h = new TCard("바로 써 보기");
            KitForm.Full(h, L.Text("'시작하기'를 누르면 컨트롤러가 바로 마우스 · 키보드가 됩니다. 왼쪽 스틱으로 커서를 움직이고 A 로 클릭해 보세요.", true, 760));
            KitForm.Full(h, L.Text("켜기 · 끄기: 가이드(Xbox) 버튼, 또는 Back + Start 1초", true, 760));
            f.Controls.Add(h);
        }
    }
}
