using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using NowKit;
using NowKit.UI;

namespace ControlNow
{
    public sealed class MainForm : KitForm
    {
        public static MainForm Current;
        static NotifyIcon _tray;
        static bool _exit, _demo;
        readonly Timer _live = new Timer { Interval = 100 };

        public MainForm() : base(1100, 760)
        {
            Current = this;
            AddPage("home", "상태", "\uE9D9", BuildHome);
            AddPage("buttons", "버튼", "\uE7FC", BuildButtons);
            AddPage("sticks", "스틱 · 트리거", "\uE7C2", BuildSticks);
            AddPage("macros", "매크로", "\uE7C8", BuildMacros);
            AddPage("link", "연동", "\uE71B", BuildLink);
            AddPage("labs", "실험실", "\uE9CA", BuildLabs);
            AddSettingsPage();
            ExtraSettings = BuildExtraSettings;
            EnsureTray();
            WatchForeground();
            if (Engine.Instance != null) Engine.Instance.Notice += OnNotice;
            FormClosed += (s, e) => { _live.Dispose(); if (Engine.Instance != null) Engine.Instance.Notice -= OnNotice; if (Current == this) Current = null; };
        }

        void OnNotice(string msg) { try { if (!Visible && _tray != null) _tray.ShowBalloonTip(2500, "GripOn", msg, ToolTipIcon.Info); } catch { } }

        public static void Demo() { _demo = true; }

        // ── 알림 영역 ──
        void EnsureTray()
        {
            if (_tray != null) return;
            _tray = new NotifyIcon { Icon = Icon, Text = "GripOn", Visible = !_demo }; NoFlicker.KeepTrayIcon(_tray);
            var m = new ContextMenuStrip();
            m.Items.Add(I18n.T("열기"), null, (s, e) => ShowMain());
            m.Items.Add(I18n.T("켜기 · 끄기"), null, (s, e) => Engine.Instance?.Toggle());
            m.Items.Add(I18n.T("끝내기"), null, (s, e) => { _exit = true; _tray.Visible = false; foreach (Form f in Application.OpenForms.Cast<Form>().ToList()) f.Close(); });
            _tray.ContextMenuStrip = m;
            _tray.DoubleClick += (s, e) => ShowMain();
        }
        static void ShowMain() { var f = Current; if (f == null) return; f.Show(); f.WindowState = FormWindowState.Normal; f.Activate(); f.MaybeFirstRun(); }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Program.StartHidden && !DevShot.On) { Program.StartHidden = false; NoFlicker.HideAtStart(this); return; }
            MaybeFirstRun();
        }

        /// <summary>처음 설정 마법사: 처음 켤 때 (완료 표시가 없을 때) 또는 --setup N 으로 켰을 때. 알림 영역으로 시작했으면 창을 처음 열 때</summary>
        void MaybeFirstRun()
        {
            if (DevShot.On || _demo || !Visible) return;
            int step = Program.SetupStep;
            if (step < 0 && !FirstRun.Pending) return;
            Program.SetupStep = -1;
            BeginInvoke(new Action(() => { if (!IsDisposed && Visible) FirstRun.Run(this, Math.Max(0, step)); }));
        }
        public static bool Exiting => _exit;
        internal static void HideTray() { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); _tray = null; } }
        /// <summary>관리자로 다시 켰으니 이 프로세스는 끝냄</summary>
        public static void ExitForRelaunch() { _exit = true; if (_tray != null) _tray.Visible = false; Application.Exit(); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exit && !Rebuilding && !DevShot.On && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; Hide();
                if (!Kit.GetBool("tray.told", false)) { Kit.Set("tray.told", true); _tray.ShowBalloonTip(4000, "GripOn", I18n.T("알림 영역에서 계속 동작합니다. 끝내려면 아이콘을 오른쪽 클릭하세요."), ToolTipIcon.Info); }
                return;
            }
            base.OnFormClosing(e);
        }

        static string PadName(Pad p)
        {
            switch (p)
            {
                case Pad.LB: return I18n.T("LB (왼쪽 범퍼)"); case Pad.RB: return I18n.T("RB (오른쪽 범퍼)");
                case Pad.LT: return I18n.T("LT (왼쪽 트리거)"); case Pad.RT: return I18n.T("RT (오른쪽 트리거)");
                case Pad.Up: return I18n.T("방향 ↑"); case Pad.Down: return I18n.T("방향 ↓"); case Pad.Left: return I18n.T("방향 ←"); case Pad.Right: return I18n.T("방향 →");
                case Pad.Back: return I18n.T("Back (보기)"); case Pad.Start: return I18n.T("Start (메뉴)");
                case Pad.LS: return I18n.T("LS (왼쪽 스틱 누르기)"); case Pad.RS: return I18n.T("RS (오른쪽 스틱 누르기)"); case Pad.Guide: return I18n.T("가이드 (Xbox 버튼)");
            }
            return p.ToString();
        }

        // ── 상태 ──
        Action _liveAction;
        void LiveTick(object s, EventArgs e) => _liveAction?.Invoke();
        protected override void OnLeavePage(string key) { if (key == "home") _live.Stop(); base.OnLeavePage(key); }

        void BuildHome(FlowLayoutPanel f)
        {
            var eng = Engine.Instance;
            Header(f, "게임 컨트롤러로 PC 조작", "Xbox 컨트롤러(XInput)를 연결하면 바로 마우스 · 키보드처럼 씁니다. DualSense · 스위치 프로는 Steam Input 이나 DS4Windows 로 연결하세요.");
            var c = new TCard("지금");
            var on = new TCheck("GripOn 켜기") { Checked = _demo || eng == null || eng.Enabled };
            on.CheckedChanged += (s, e) => { if (eng != null && eng.Enabled != on.Checked) eng.Toggle(); };
            Row(c, "켜기", L.Stack(on, L.Text("컨트롤러의 가이드(Xbox) 버튼, 또는 Back + Start 를 1초 누르면 켜고 끕니다 (진동으로 알려 줌).", true)));
            var conn = L.Text("");
            var live = L.Text("", true);
            Row(c, "컨트롤러", conn);
            Row(c, "입력", live);
            f.Controls.Add(c);
            void Tick()
            {
                if (conn.IsDisposed) return;
                if (_demo) { conn.Text = I18n.T("1개 연결됨 · 배터리 보통"); live.Text = "A · RT   L(0.62, -0.10)  R(0.00, 0.45)  LT 0.00  RT 0.91"; return; }
                if (eng == null) return;
                var s = eng.Last;
                conn.Text = eng.Connected == 0 ? I18n.T("연결된 컨트롤러가 없습니다") : I18n.F("{0}개 연결됨 · 배터리 {1}", eng.Connected, Program.BatteryText(s.Battery))
                    + (eng.PausedBy.Length > 0 ? "   ·   " + I18n.F("게임 중이라 멈춤 ({0})", eng.PausedBy) : !eng.Enabled ? "   ·   " + I18n.T("꺼짐") : "")
                    + (Engine.ActiveProfile.Length > 0 ? "   ·   " + I18n.F("프로필: {0}", Engine.ActiveProfile) : "")
                    + (eng.Precision ? "   ·   " + I18n.T("정밀 모드") : "");
                var names = string.Join(" · ", Engine.Buttons.Where(b => (s.Buttons & b) != 0).Select(b => b.ToString()));
                live.Text = (names.Length > 0 ? names : "—") + $"   L({s.LX:0.00}, {s.LY:0.00})  R({s.RX:0.00}, {s.RY:0.00})  LT {s.LT:0.00}  RT {s.RT:0.00}";
                if (on.Checked != eng.Enabled) on.Checked = eng.Enabled;
            }
            _live.Tick -= LiveTick; _liveAction = Tick; _live.Tick += LiveTick; _live.Start(); Tick();

            var g = new TCard("게임 중 자동 멈춤", "게임에서는 컨트롤러가 게임에 그대로 가야 하므로, 맨 앞 창이 전체 화면 게임이면 GripOn 이 잠시 멈춥니다.");
            var ap = new TCheck("전체 화면 게임 · 아래 목록의 프로그램이 앞에 있으면 멈춤") { Checked = Engine.AutoPause };
            ap.CheckedChanged += (s, e) => { if (!_demo) Engine.AutoPause = ap.Checked; };
            Full(g, ap);
            var games = new TInput(520) { Text = Engine.GameList };
            games.Box.TextChanged += (s, e) => { if (!_demo) Engine.GameList = games.Text; };
            Row(g, "프로그램 이름", L.Stack(games, L.Text("쉼표로 구분 (예: eldenring, RocketLeague). 전체 화면이 아닌 게임을 넣으세요. 브라우저 · 동영상 전체 화면은 멈추지 않습니다.", true)));
            f.Controls.Add(g);

            var q = new TCard("기본 배치");
            Full(q, L.Text("왼쪽 스틱 = 마우스 · 오른쪽 스틱 = 스크롤 · A = 클릭 · B = 오른쪽 클릭 · X = 지우기 · Y = 화상 키보드 · 방향 = 방향키 · LB/RB = 뒤로/앞으로 · LT/RT = 볼륨 · Back = 작업 보기 · Start = Win 키 · RS = Enter", true, 900));
            var btn = new TButton("버튼 바꾸기", BtnKind.Normal, ""); btn.Click += (s, e) => ShowPage("buttons");
            Full(q, L.Row(btn));
            f.Controls.Add(q);
        }

        // ── 버튼 ──
        static string _editProfile = "";   // 버튼 탭에서 고치는 배치 ("" = 기본 배치)

        /// <summary>동작 고르기: 종류 콤보 + 값(콤보 · 입력). 바꿀 때마다 save("종류:값")</summary>
        static Control ActionPicker(string current, Action<string> save, List<(string id, string label)> deckCache, List<string> macros)
        {
            var types = ControlNow.Actions.Types;
            ControlNow.Actions.Split(current, out var ty, out var val);
            var type = new TCombo(200, types.Select(x => (object)I18n.T(x.label)).ToArray());
            type.SelectedIndex = Math.Max(0, Array.FindIndex(types, x => x.type == ty));
            var holder = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
            void Save(string a) { if (!_demo) save(a); }
            void BuildValue(string cur)
            {
                holder.Controls.Clear();
                var tt = types[Math.Max(0, type.SelectedIndex)];
                string[] opts = tt.values ?? (tt.type == "macro" ? macros.ToArray() : tt.type == "deck" && deckCache.Count > 0 ? deckCache.Select(d => d.id).ToArray() : null);
                if (opts != null && opts.Length > 0)
                {
                    var labels = opts.Select(o => (object)(tt.type == "deck" ? deckCache.First(d => d.id == o).label : tt.type == "macro" ? o : ControlNow.Actions.ValueLabel(tt.type, o))).ToArray();
                    var cb = new TCombo(280, labels) { SelectedIndex = Math.Max(0, Array.IndexOf(opts, cur)) };
                    cb.SelectedIndexChanged += (s, e) => Save(tt.type + ":" + opts[Math.Max(0, cb.SelectedIndex)]);
                    holder.Controls.Add(cb);
                    if (cur == null || Array.IndexOf(opts, cur) < 0) Save(tt.type + ":" + opts[0]);
                }
                else if (tt.type != "none" && tt.type != "control")
                {
                    var box = new TInput(280) { Text = cur ?? "" };
                    box.Box.TextChanged += (s, e) => Save(tt.type + ":" + box.Text.Trim());
                    holder.Controls.Add(box);
                }
                else if (cur == null) Save(tt.type == "control" ? "control:toggle" : "none");
                if (!string.IsNullOrEmpty(tt.hint)) holder.Controls.Add(L.Text(tt.hint, true, 360));
            }
            type.SelectedIndexChanged += (s, e) => BuildValue(null);
            BuildValue(val);
            return L.Row(type, holder);
        }

        void BuildButtons(FlowLayoutPanel f)
        {
            Header(f, "버튼 배치", "버튼마다 할 일을 고릅니다. 마우스 버튼 · 키는 누르는 동안 눌린 채로, 키 하나짜리는 꾹 누르면 반복합니다.");
            var deckCache = DeckCache();
            var macros = Macros.All.Keys.ToList();
            var profiles = _demo && Engine.Profiles.Count == 0 ? new List<string> { "VLC" } : Engine.Profiles;
            if (_editProfile.Length > 0 && !profiles.Contains(_editProfile)) _editProfile = "";
            string prof = _editProfile;

            // 앱별 프로필
            var pc = new TCard("앱별 프로필", "맨 앞 프로그램에 따라 버튼 배치를 바꿉니다. 목록에 없는 프로그램에서는 기본 배치를 씁니다.");
            var names = new List<string> { "" }; names.AddRange(profiles);
            var pick = new TCombo(240, names.Select(n => (object)(n.Length == 0 ? I18n.T("기본 배치") : n)).ToArray()) { SelectedIndex = Math.Max(0, names.IndexOf(prof)) };
            pick.SelectedIndexChanged += (s, e) => { _editProfile = names[Math.Max(0, pick.SelectedIndex)]; RefreshPage(); };
            var add = new TButton("새 프로필", BtnKind.Normal, "");
            add.Click += (s, e) =>
            {
                var n = Dialogs.Input(this, "프로필 이름", "", "새 프로필");
                n = (n ?? "").Trim().Replace("\n", " ").Replace(".", " ");
                if (n.Length == 0) return;
                if (Engine.Profiles.Contains(n)) { Dialogs.Info(this, "같은 이름이 있습니다."); return; }
                if (!_demo) Engine.CreateProfile(n, "");
                _editProfile = n; RefreshPage();
            };
            Row(pc, "고칠 배치", L.Row(pick, add));
            if (prof.Length > 0)
            {
                var apps = new TInput(420) { Text = _demo ? "vlc, PotPlayerMini64" : Engine.ProfileApps(prof) };
                apps.Box.TextChanged += (s, e) => { if (!_demo) Engine.SetProfileApps(prof, apps.Text); };
                Row(pc, "쓸 프로그램", L.Stack(apps, L.Text("프로그램 이름을 쉼표로 구분 (예: vlc, chrome). 이 프로그램이 앞에 있으면 이 배치를 쓰고, 전체 화면이어도 자동 멈춤하지 않습니다.", true)));
                var cur = new TButton("지금 앞에 있던 프로그램 넣기", BtnKind.Normal, "");
                cur.Click += (s, e) =>
                {
                    var last = _lastForeground;
                    if (last.Length == 0) { Dialogs.Info(this, "GripOn 창을 열기 전에 앞에 있던 프로그램을 찾지 못했습니다."); return; }
                    var list = apps.Text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                    if (!list.Any(x => string.Equals(x, last, StringComparison.OrdinalIgnoreCase))) list.Add(last);
                    apps.Text = string.Join(", ", list);
                };
                var del = new TButton("프로필 지우기", BtnKind.Normal, "");
                del.Click += (s, e) =>
                {
                    if (!Dialogs.Confirm(this, I18n.F("'{0}' 프로필을 지울까요?", prof), "지우기", "취소", true)) return;
                    if (!_demo) Engine.DeleteProfile(prof);
                    _editProfile = ""; RefreshPage();
                };
                Full(pc, L.Row(cur, del, L.Text(_lastForeground.Length > 0 ? I18n.F("최근 앞 프로그램: {0}", _lastForeground) : "", true)));
            }
            f.Controls.Add(pc);

            var c = new TCard(prof.Length == 0 ? I18n.T("기본 배치") : I18n.F("'{0}' 프로필", prof));
            foreach (var p in Engine.Buttons)
            {
                var pad = p;
                Row(c, PadName(p), ActionPicker(Engine.Binding(prof, p), a => Engine.SetBinding(prof, pad, a), deckCache, macros));
            }
            f.Controls.Add(c);

            // 꾹 누르기 동작
            var lc = new TCard("꾹 누르기 동작", "버튼을 꾹 누르면 다른 동작을 합니다. 걸어 둔 버튼은 원래 동작을 뗄 때 하므로 끌기 · 키 반복은 되지 않습니다.");
            var lt = new TSlider(25, 150, 320) { Value = (int)Math.Round(Engine.LongTime * 100), Format = v => (v / 100.0).ToString("0.00") + I18n.T("초") };
            lt.ValueChanged += (s, e) => { if (!_demo) Engine.LongTime = lt.Value / 100.0; };
            Row(lc, "꾹 누름으로 볼 시간", lt);
            foreach (var p in Engine.Buttons)
            {
                if (p == Pad.Guide) continue;
                var pad = p;
                var curLong = _demo && p == Pad.A ? "mouse:right" : Engine.LongBinding(prof, p);
                Row(lc, PadName(p), ActionPicker(Engine.HasLong(curLong) ? curLong : "none", a => Engine.SetLongBinding(prof, pad, a), deckCache, macros));
            }
            f.Controls.Add(lc);

            var reset = new TButton("모두 기본값으로", BtnKind.Normal, "");
            reset.Click += (s, e) =>
            {
                if (!Dialogs.Confirm(this, prof.Length == 0 ? "모든 버튼을 기본 배치로 되돌릴까요?" : I18n.F("'{0}' 프로필의 버튼을 모두 기본 배치와 같게 되돌릴까요?", prof), "되돌리기")) return;
                if (!_demo) foreach (var p in Engine.Buttons) { Kit.Set(prof.Length == 0 ? "bind." + p : "p." + prof + ".bind." + p, null); Kit.Set(prof.Length == 0 ? "long." + p : "p." + prof + ".long." + p, null); }
                RefreshPage();
            };
            var rc = new TCard(null); Full(rc, L.Row(reset)); f.Controls.Add(rc);
        }

        // 앱별 프로필에 넣을 '앞에 있던 프로그램' (ControlNow 창이 앞에 오기 전)
        static string _lastForeground = "";
        static readonly Timer _fgWatch = new Timer { Interval = 1000 };
        static void WatchForeground()
        {
            if (_fgWatch.Enabled) return;
            _fgWatch.Tick += (s, e) => { var n = Engine.ForegroundProcess(out _); if (n.Length > 0) _lastForeground = n; };
            _fgWatch.Start();
        }

        static List<(string id, string label)> DeckCache() =>
            Kit.Get("deck.cache", "").Split('\n').Where(x => x.Contains('\t')).Select(x => { var a = x.Split('\t'); return (a[0], a[1]); }).ToList();

        // ── 스틱 · 트리거 ──
        void BuildSticks(FlowLayoutPanel f)
        {
            Header(f, "스틱 · 트리거", "스틱마다 역할과 빠르기를 정합니다.");
            var roles = new[] { "mouse", "scroll", "arrows", "none" };
            object[] roleNames = { I18n.T("마우스"), I18n.T("스크롤"), I18n.T("방향키"), I18n.T("없음") };
            // 🧪 스틱 튕기기는 실험실에서 켰을 때만 오른쪽 스틱에 고를 수 있음
            bool gesture = Labs.On(Labs.Gesture);
            var rroles = gesture ? roles.Concat(new[] { "gesture" }).ToArray() : roles;
            var rnames = gesture ? roleNames.Concat(new object[] { "🧪 " + I18n.T("튕기기 제스처") }).ToArray() : roleNames;
            var c = new TCard("역할");
            var l = new TCombo(200, roleNames) { SelectedIndex = Math.Max(0, Array.IndexOf(roles, Engine.LeftRole)) };
            var r = new TCombo(200, rnames) { SelectedIndex = Math.Max(0, Array.IndexOf(rroles, Engine.RightRole)) };
            l.SelectedIndexChanged += (s, e) => { if (!_demo) Engine.LeftRole = roles[l.SelectedIndex]; };
            r.SelectedIndexChanged += (s, e) => { if (!_demo) Engine.RightRole = rroles[r.SelectedIndex]; };
            Row(c, "왼쪽 스틱", l); Row(c, "오른쪽 스틱", r);
            f.Controls.Add(c);
            var m = new TCard("마우스");
            var sp = new TSlider(200, 4000, 320) { Value = (int)Engine.Speed, Format = v => v.ToString() };
            sp.ValueChanged += (s, e) => { if (!_demo) Engine.Speed = sp.Value; };
            Row(m, "빠르기 (px/초)", sp);
            var cv = new TSlider(10, 40, 320) { Value = (int)Math.Round(Engine.Curve * 10), Format = v => (v / 10.0).ToString("0.0") };
            cv.ValueChanged += (s, e) => { if (!_demo) Engine.Curve = cv.Value / 10.0; };
            Row(m, "가속 곡선", L.Stack(cv, L.Text("1.0 = 미는 만큼 그대로 · 클수록 살살 밀 때 더 정밀하게", true)));
            var dz = new TSlider(5, 40, 320) { Value = (int)Math.Round(Engine.Deadzone * 100) };
            dz.ValueChanged += (s, e) => { if (!_demo) Engine.Deadzone = dz.Value / 100.0; };
            Row(m, "데드존", L.Stack(dz, L.Text("스틱을 놓아도 커서가 조금씩 움직이면 올리세요.", true)));
            var pr = new TSlider(5, 90, 320) { Value = (int)Math.Round(Engine.PrecisionFactor * 100), Format = v => v + "%" };
            pr.ValueChanged += (s, e) => { if (!_demo) Engine.PrecisionFactor = pr.Value / 100.0; };
            Row(m, "정밀 모드 빠르기", L.Stack(pr, L.Text("버튼에 'GripOn › 정밀 모드'를 걸면, 누르는 동안 커서가 이 비율로 느려집니다 (작은 버튼 · 글자 사이 클릭용).", true)));
            f.Controls.Add(m);
            var sc = new TCard("스크롤");
            var ss = new TSlider(2, 40, 320) { Value = (int)Engine.ScrollSpeed, Format = v => v.ToString() };
            ss.ValueChanged += (s, e) => { if (!_demo) Engine.ScrollSpeed = ss.Value; };
            Row(sc, "빠르기 (칸/초)", ss);
            var inv = new TCheck("방향 반대로") { Checked = Engine.ScrollInvert };
            inv.CheckedChanged += (s, e) => { if (!_demo) Engine.ScrollInvert = inv.Checked; };
            Row(sc, "방향", inv);
            f.Controls.Add(sc);
            var tc = new TCard("트리거");
            var ta = new TSlider(10, 95, 320) { Value = (int)Math.Round(Engine.TriggerAt * 100) };
            ta.ValueChanged += (s, e) => { if (!_demo) Engine.TriggerAt = ta.Value / 100.0; };
            Row(tc, "누름으로 볼 깊이", ta);
            f.Controls.Add(tc);
        }

        // ── 매크로 ──
        void BuildMacros(FlowLayoutPanel f)
        {
            Header(f, "매크로", "버튼 한 번에 여러 입력을. 한 줄에 하나: key ctrl+c · down shift · up shift · text 글자 · wait 200 · click left · move 100 0 · wheel -120");
            foreach (var kv in Macros.All.ToList())
            {
                var name = kv.Key;
                var c = new TCard(name);
                var body = new TInput(640) { Text = kv.Value.Replace("\n", "\r\n") };
                body.Box.Multiline = true; body.Box.AcceptsReturn = true;
                body.Height = T.Fh(22) * 5 + T.Dpi(10); body.Box.Height = body.Height - T.Dpi(10);
                Full(c, body);
                var status = L.Text("", true);
                var save = new TButton("저장", BtnKind.Primary, "");
                save.Click += (s, e) =>
                {
                    var text = body.Text.Replace("\r\n", "\n").Trim();
                    var bad = Macros.Check(text);
                    if (bad.Count > 0) { status.Text = I18n.F("알 수 없는 줄: {0}", string.Join(", ", bad)); status.ForeColor = T.Cur.Warn; return; }
                    var a = Macros.All; a[name] = text; if (!_demo) Macros.All = a; status.Text = I18n.T("저장했습니다"); status.ForeColor = T.Cur.SubText;
                };
                var del = new TButton("지우기", BtnKind.Normal, "");
                del.Click += (s, e) => { if (!Dialogs.Confirm(this, I18n.F("'{0}' 매크로를 지울까요?", name), "지우기", "취소", true)) return; var a = Macros.All; a.Remove(name); if (!_demo) Macros.All = a; RefreshPage(); };
                Full(c, L.Row(save, del, status));
                f.Controls.Add(c);
            }
            var add = new TButton("새 매크로", BtnKind.Primary, "");
            add.Click += (s, e) =>
            {
                var n = Dialogs.Input(this, "매크로 이름", "", "새 매크로");
                if (string.IsNullOrWhiteSpace(n)) return;
                var a = Macros.All; if (a.ContainsKey(n.Trim())) { Dialogs.Info(this, "같은 이름이 있습니다."); return; }
                a[n.Trim()] = "key ctrl+c"; if (!_demo) Macros.All = a; RefreshPage();
            };
            var nc = new TCard(null); Full(nc, Actions(add, L.Text("만든 매크로는 '버튼' 탭에서 '매크로'로 고르면 버튼에 걸립니다.", true))); f.Controls.Add(nc);
        }

        // ── 연동 ──
        void BuildLink(FlowLayoutPanel f)
        {
            Header(f, "연동", "Rewynd 로 리플레이를 저장하고, TapDeck 의 덱 버튼을 컨트롤러로 누릅니다.");
            var rn = new TCard("Rewynd", "리플레이 녹화기 — 버튼에 'Rewynd › 리플레이 저장'을 걸면 게임 중에도 컨트롤러로 저장합니다");
            bool rnOk = _demo || Integrations.ReNowAvailable;
            Full(rn, L.Text(rnOk ? I18n.T("● Rewynd 가 켜져 있어 바로 연동됩니다.") : I18n.T("○ Rewynd 가 꺼져 있거나 로컬 API 가 꺼져 있습니다 (Rewynd › 연동 · 공유)."), !rnOk));
            var site = new TButton("Rewynd 받기", BtnKind.Normal, ""); site.Click += (s, e) => Kit.Open("https://kgy9948.github.io/Rewynd/");
            Full(rn, L.Row(site));
            f.Controls.Add(rn);

            var dc = new TCard("TapDeck", "PC 컨트롤 덱 — 폰과 같은 방식으로 PIN 을 넣어 연결하면, 덱 버튼을 컨트롤러 버튼에 걸 수 있습니다");
            bool paired = _demo || Integrations.DeckToken.Length > 0;
            var pin = new TInput(140);
            var status = L.Text(paired ? I18n.T("● 연결됨") : I18n.T("○ 연결 안 됨 — TapDeck 창의 PIN 6자리를 넣으세요"), !paired);
            var pairBtn = new TButton(paired ? "다시 연결" : "연결", BtnKind.Primary, "");
            pairBtn.Click += async (s, e) =>
            {
                if (_demo) return;
                pairBtn.Enabled = false; status.Text = I18n.T("연결 중…");
                var err = await Integrations.PairDeck(pin.Text);
                pairBtn.Enabled = true;
                status.Text = err ?? I18n.T("● 연결됨 — 덱 버튼을 불러오세요");
                if (err == null) await LoadDeck(status);
            };
            Row(dc, "PIN", L.Row(pin, pairBtn));
            Full(dc, status);
            var load = new TButton("덱 버튼 불러오기", BtnKind.Normal, ""); load.Click += async (s, e) => await LoadDeck(status);
            var open = new TButton("TapDeck 받기", BtnKind.Normal, ""); open.Click += (s, e) => Kit.Open("https://kgy9948.github.io/TapDeck/");
            Full(dc, L.Row(load, open));
            var cache = _demo ? new List<(string id, string label)> { ("b1", "기본 · 리플레이 저장"), ("b2", "기본 · 마이크 음소거"), ("b3", "기본 · 디스코드") } : DeckCache();
            if (cache.Count > 0) Full(dc, L.Text(I18n.F("불러온 덱 버튼 {0}개: ", cache.Count) + string.Join(" · ", cache.Take(8).Select(x => x.label)) + (cache.Count > 8 ? " …" : ""), true, 900));
            f.Controls.Add(dc);
        }

        async System.Threading.Tasks.Task LoadDeck(Label status)
        {
            if (_demo) return;
            try
            {
                var list = await Integrations.DeckButtons();
                Kit.Set("deck.cache", string.Join("\n", list.Select(x => x.id + "\t" + x.label.Replace("\t", " "))));
                status.Text = I18n.F("● 덱 버튼 {0}개를 불러왔습니다 — '버튼' 탭에서 'TapDeck 버튼'으로 고르세요", list.Count);
            }
            catch (Exception ex) { status.Text = ex.Message; }
        }

        // ── 실험실 ──
        void BuildLabs(FlowLayoutPanel f)
        {
            var t = T.Cur;
            Header(f, "실험실", "아직 다듬는 중인 기능입니다. 모두 기본으로 꺼져 있고, 꺼 두면 GripOn 동작에 아무 영향이 없습니다.");
            var warn = new TCard("주의");
            var wl = L.Text(I18n.T(Labs.Warning), false, 640); wl.ForeColor = t.Warn; wl.Font = t.Bold;
            Full(warn, wl);
            f.Controls.Add(warn);

            var c = new TCard("실험 기능");
            void Lab(string key, string name, string desc, string confirm = null, Action changed = null)
            {
                var ck = new TCheck("🧪 " + I18n.T(name)) { Checked = _demo ? key == Labs.Gesture : Labs.On(key) };
                bool busy = false;
                ck.CheckedChanged += (s, e) =>
                {
                    if (busy || _demo) return;
                    if (ck.Checked && confirm != null && !Dialogs.Confirm(this, confirm, "켜기", "취소", true)) { busy = true; ck.Checked = false; busy = false; return; }
                    Labs.Set(key, ck.Checked);
                    changed?.Invoke();
                };
                Full(c, ck);
                var d = Sub(I18n.T(desc));
                d.Margin = new Padding(T.Dpi(30), 0, 0, T.Dpi(10));
                c.Body.Controls.Add(d, 0, c.Body.RowCount++); c.Body.SetColumnSpan(d, 2);
            }
            Lab(Labs.Smooth, "커서 부드럽게", "스틱 마우스 입력을 아주 짧게 평균 내어 손떨림과 급한 꺾임을 줄입니다. 커서가 조금 늦게 따라올 수 있습니다.");
            Lab(Labs.Gesture, "오른쪽 스틱 튕기기 제스처", "켜면 '스틱 · 트리거'에서 오른쪽 스틱 역할로 '튕기기 제스처'를 고를 수 있습니다. 스틱을 끝까지 튕기면 그 방향의 동작을 한 번 합니다 (아래에서 정함). 끄면 스크롤로 돌아갑니다.", null, RefreshPage);
            Lab(Labs.ClickRumble, "누를 때 진동", "버튼 동작이 실행될 때마다 컨트롤러가 짧게 떨려 눌렸음을 알려 줍니다. 배터리를 조금 더 씁니다.");
            Lab(Labs.Wrap, "화면 끝 넘기기", "스틱 마우스로 커서를 화면 끝까지 밀면 반대쪽 끝으로 넘어갑니다 (여러 모니터는 전체를 한 화면으로 봄). 일부 게임 · 원격 데스크톱에서는 이상하게 움직일 수 있습니다.");
            Lab(Labs.FastPoll, "빠른 입력 읽기", "컨트롤러를 약 4 ms 마다 읽어(기본은 약 16 ms) 누른 뒤 반응까지의 지연을 줄입니다. 이 앱 안의 고해상도 타이머만 쓰고 시스템 전체 타이머는 바꾸지 않지만, CPU · 배터리를 조금 더 씁니다.");
            f.Controls.Add(c);

            // 🧪 시스템 튜닝: Windows 설정을 바꿈 → 켤 때 경고, 원래 값 백업, 끄면 정확히 되돌림
            var sc = new TCard("🧪 " + I18n.T("시스템 튜닝"), "Windows 설정을 바꾸는 실험 기능입니다. 켤 때 무엇을 바꾸는지 경고가 나오고, 바꾸기 전 값을 백업해 두었다가 끄면 정확히 되돌립니다.");
            foreach (var tw in SysLabs.All)
            {
                var ck = new TCheck("🧪 ⚙ " + I18n.T(tw.Name)) { Checked = !_demo && Labs.On(tw.Id) && SysLabs.Changed(tw) };
                bool busy = false;
                ck.CheckedChanged += (s, e) =>
                {
                    if (busy || _demo) return;
                    string err = null;
                    if (ck.Checked) { if (!SysWarning(this, tw)) { busy = true; ck.Checked = false; busy = false; return; } err = SysLabs.Enable(tw); }
                    else err = SysLabs.Disable(tw);
                    if (err != null)
                    {
                        busy = true; ck.Checked = !ck.Checked; busy = false;
                        Dialogs.Error(this, I18n.T(ck.Checked ? "원래 값으로 되돌리지 못했습니다. 백업은 그대로 남아 있으니 나중에 다시 끄거나 '모두 되돌리기'를 눌러 보세요." : "바꾸지 못해 원래대로 두었습니다.") + "\n\n" + err
                            + (Kit.IsAdmin ? "" : "\n\n" + I18n.T("관리자 권한이 필요할 수 있습니다. 설정 › '관리자 권한으로 다시 시작' 뒤 다시 해 보세요.")));
                    }
                };
                Full(sc, ck);
                var d = Sub(I18n.T(tw.Desc));
                d.Margin = new Padding(T.Dpi(30), 0, 0, T.Dpi(10));
                sc.Body.Controls.Add(d, 0, sc.Body.RowCount++); sc.Body.SetColumnSpan(d, 2);
            }
            Full(sc, RevertAllRow());
            f.Controls.Add(sc);

            if (_demo || Labs.On(Labs.Gesture))
            {
                var gc = new TCard("🧪 " + I18n.T("튕기기 제스처 동작"), "오른쪽 스틱 역할이 '튕기기 제스처'일 때 방향마다 할 일");
                var deckCache = DeckCache(); var macros = Macros.All.Keys.ToList();
                string[] dirNames = { "위로 튕기기", "아래로 튕기기", "왼쪽으로 튕기기", "오른쪽으로 튕기기" };
                for (int i = 0; i < Labs.Dirs.Length; i++)
                {
                    var dir = Labs.Dirs[i];
                    Row(gc, dirNames[i], ActionPicker(Labs.GestureAction(dir), a => Labs.SetGestureAction(dir, a), deckCache, macros));
                }
                f.Controls.Add(gc);
            }
        }

        /// <summary>켜기 전 경고: 무엇을 바꾸는지 · 생길 수 있는 문제 · 되돌리는 법. 위험이 큰 것은 문구 입력</summary>
        internal static bool SysWarning(IWin32Window owner, SysTweak tw)
        {
            string Bullets(IEnumerable<string> xs) => string.Join("\n", xs.Select(x => "• " + I18n.T(x)));
            string text = I18n.T("이 실험 기능은 Windows 설정을 바꿉니다. 읽어 보고 켜 주세요.")
                + "\n\n" + I18n.T("바꾸는 값") + "\n" + Bullets(tw.Changes)
                + "\n\n" + I18n.T("생길 수 있는 문제") + "\n" + Bullets(tw.Risks)
                + "\n\n" + I18n.T("되돌리는 법") + "\n" + Bullets(new[] { "이 항목을 끄면 바꾸기 전 값(백업)으로 정확히 되돌립니다.", "'설정 › 실험실 › 모두 되돌리기' 또는 명령 줄 'gripon labs restore' 로도 되돌립니다.", "GripOn 을 지우기 전에 먼저 되돌려 주세요." });
            string word = I18n.En ? "turn on" : "켭니다";
            return Dialogs.Custom(owner, "⚠ " + I18n.T(tw.Name), text, new[] { I18n.T("이해했고 켭니다"), I18n.T("취소") }, b =>
            {
                if (!tw.TypeConfirm) return;
                var t = T.Cur;
                var lbl = new Label { Text = I18n.F("위험이 조금 더 큰 항목입니다. 확인하려면 아래 칸에 '{0}' 를 입력하세요.", word), AutoSize = true, ForeColor = t.Warn, Font = t.Bold, BackColor = Color.Transparent, Margin = new Padding(0, T.Dpi(4), 0, T.Dpi(6)) };
                var inp = new TInput(220);
                b.Body.Controls.Add(lbl); b.Body.Controls.Add(inp);
                b.CanClose = r => { bool ok = r != 0 || string.Equals(inp.Text.Trim(), word, StringComparison.OrdinalIgnoreCase); if (!ok) inp.Box.Focus(); return ok; };
            }, 620) == 0;
        }

        /// <summary>'모두 되돌리기' 버튼 줄 (실험실 · 설정 둘 다)</summary>
        Control RevertAllRow()
        {
            int n = _demo ? 0 : SysLabs.All.Count(SysLabs.Changed);
            var btn = new TButton("모두 되돌리기", BtnKind.Normal, "");
            btn.Click += (s, e) =>
            {
                if (_demo || !Dialogs.Confirm(this, I18n.T("실험 기능을 모두 끄고, 실험 기능이 바꾼 Windows 설정을 바꾸기 전 값으로 되돌릴까요?"), I18n.T("모두 되돌리기"), I18n.T("취소"))) return;
                var errs = SysLabs.RestoreAll();
                if (errs.Count == 0) Dialogs.Info(this, I18n.T("실험 기능을 모두 껐고, 바꾼 Windows 설정을 원래 값으로 되돌렸습니다."));
                else Dialogs.Error(this, I18n.T("일부를 되돌리지 못했습니다 (백업은 남아 있음):") + "\n" + string.Join("\n", errs));
                RefreshPage();
            };
            return L.Row(btn, L.Text(n > 0 ? I18n.F("실험 기능이 바꾼 Windows 설정 {0}개 (원래 값 백업됨)", n) : I18n.T("실험 기능이 바꾼 Windows 설정이 없습니다."), true));
        }

        // ── 설정 ──
        void BuildExtraSettings(FlowLayoutPanel f)
        {
            var c = new TCard("GripOn");
            var auto = new TCheck("Windows 에 로그인하면 알림 영역에서 시작") { Checked = AutoRun };
            auto.CheckedChanged += (s, e) => { if (!_demo) AutoRun = auto.Checked; };
            Full(c, auto);
            var rum = new TCheck("켜고 끌 때 진동으로 알리기") { Checked = Engine.RumbleOn };
            rum.CheckedChanged += (s, e) => { if (!_demo) Engine.RumbleOn = rum.Checked; };
            Full(c, rum);
            var bat = new TCheck("무선 컨트롤러 배터리가 부족하면 알리기") { Checked = Engine.BatteryAlert };
            bat.CheckedChanged += (s, e) => { if (!_demo) Engine.BatteryAlert = bat.Checked; };
            Full(c, bat);
            if (!Kit.IsAdmin)
            {
                var adm = new TButton("관리자 권한으로 다시 시작", BtnKind.Normal, "");
                adm.Click += (s, e) => { if (Kit.RelaunchElevated("")) { _exit = true; Application.Exit(); } };
                Full(c, L.Row(adm, L.Text("관리자로 실행된 창(작업 관리자 · 일부 게임 런처)도 조작하려면.", true)));
            }
            f.Controls.Add(c);

            var fr = new TCard("처음 설정", "처음 켰을 때 나온 설정 마법사(모양 · 시작 · 조작 · 연동 · 실험실)를 다시 엽니다. 키보드 · 컨트롤러로도 조작할 수 있습니다.");
            var again = new TButton("처음 설정 다시", BtnKind.Normal, "");
            again.Click += (s, e) => { if (!_demo) FirstRun.Run(this); };
            Full(fr, L.Row(again));
            f.Controls.Add(fr);

            var lc = new TCard("실험실", "실험 기능을 모두 끄고, 실험 기능이 바꾼 Windows 설정을 원래 값으로 되돌립니다. GripOn 을 지우기 전에 눌러 주세요.");
            Full(lc, RevertAllRow());
            f.Controls.Add(lc);
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static bool AutoRun
        {
            get { try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue("GripOn") != null || k?.GetValue("ControlNow") != null; } catch { return false; } }
            set { try { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (value) k.SetValue("GripOn", "\"" + Kit.ExePath + "\" --tray"); else k.DeleteValue("GripOn", false); k.DeleteValue("ControlNow", false);   /* 옛 이름 */ } } catch (Exception ex) { Kit.Log("자동 실행 설정 실패: " + ex.Message); } }
        }
    }
}
