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
            AddPage("home", "상태", "", BuildHome);
            AddPage("buttons", "버튼", "", BuildButtons);
            AddPage("sticks", "스틱 · 트리거", "", BuildSticks);
            AddPage("macros", "매크로", "", BuildMacros);
            AddPage("link", "연동", "", BuildLink);
            AddSettingsPage();
            ExtraSettings = BuildExtraSettings;
            EnsureTray();
            if (Engine.Instance != null) Engine.Instance.Notice += OnNotice;
            FormClosed += (s, e) => { _live.Dispose(); if (Engine.Instance != null) Engine.Instance.Notice -= OnNotice; if (Current == this) Current = null; };
        }

        void OnNotice(string msg) { try { if (!Visible && _tray != null) _tray.ShowBalloonTip(2500, "ControlNow", msg, ToolTipIcon.Info); } catch { } }

        public static void Demo() { _demo = true; }

        // ── 알림 영역 ──
        void EnsureTray()
        {
            if (_tray != null) return;
            _tray = new NotifyIcon { Icon = Icon, Text = "ControlNow", Visible = !_demo };
            var m = new ContextMenuStrip();
            m.Items.Add(I18n.T("열기"), null, (s, e) => ShowMain());
            m.Items.Add(I18n.T("켜기 · 끄기"), null, (s, e) => Engine.Instance?.Toggle());
            m.Items.Add(I18n.T("끝내기"), null, (s, e) => { _exit = true; _tray.Visible = false; foreach (Form f in Application.OpenForms.Cast<Form>().ToList()) f.Close(); });
            _tray.ContextMenuStrip = m;
            _tray.DoubleClick += (s, e) => ShowMain();
        }
        static void ShowMain() { var f = Current; if (f == null) return; f.Show(); f.WindowState = FormWindowState.Normal; f.Activate(); }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Program.StartHidden && !DevShot.On) { Program.StartHidden = false; BeginInvoke(new Action(Hide)); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exit && !Rebuilding && !DevShot.On && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; Hide();
                if (!Kit.GetBool("tray.told", false)) { Kit.Set("tray.told", true); _tray.ShowBalloonTip(4000, "ControlNow", I18n.T("알림 영역에서 계속 동작합니다. 끝내려면 아이콘을 오른쪽 클릭하세요."), ToolTipIcon.Info); }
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
            var on = new TCheck("ControlNow 켜기") { Checked = _demo || eng == null || eng.Enabled };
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
                    + (eng.PausedBy.Length > 0 ? "   ·   " + I18n.F("게임 중이라 멈춤 ({0})", eng.PausedBy) : !eng.Enabled ? "   ·   " + I18n.T("꺼짐") : "");
                var names = string.Join(" · ", Engine.Buttons.Where(b => (s.Buttons & b) != 0).Select(b => b.ToString()));
                live.Text = (names.Length > 0 ? names : "—") + $"   L({s.LX:0.00}, {s.LY:0.00})  R({s.RX:0.00}, {s.RY:0.00})  LT {s.LT:0.00}  RT {s.RT:0.00}";
                if (on.Checked != eng.Enabled) on.Checked = eng.Enabled;
            }
            _live.Tick -= LiveTick; _liveAction = Tick; _live.Tick += LiveTick; _live.Start(); Tick();

            var g = new TCard("게임 중 자동 멈춤", "게임에서는 컨트롤러가 게임에 그대로 가야 하므로, 맨 앞 창이 전체 화면 게임이면 ControlNow 가 잠시 멈춥니다.");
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
        void BuildButtons(FlowLayoutPanel f)
        {
            Header(f, "버튼 배치", "버튼마다 할 일을 고릅니다. 마우스 버튼 · 키는 누르는 동안 눌린 채로, 키 하나짜리는 꾹 누르면 반복합니다.");
            var types = Actions.Types;
            var deckCache = DeckCache();
            var macros = Macros.All.Keys.ToList();
            var c = new TCard(null);
            foreach (var p in Engine.Buttons)
            {
                var pad = p;
                Actions.Split(Engine.Binding(p), out var ty, out var val);
                var type = new TCombo(200, types.Select(x => (object)I18n.T(x.label)).ToArray());
                type.SelectedIndex = Math.Max(0, Array.FindIndex(types, x => x.type == ty));
                var holder = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
                void Save(string a) { if (!_demo) Engine.SetBinding(pad, a); }
                void BuildValue(string current)
                {
                    holder.Controls.Clear();
                    var tt = types[Math.Max(0, type.SelectedIndex)];
                    string[] opts = tt.values ?? (tt.type == "macro" ? macros.ToArray() : tt.type == "deck" && deckCache.Count > 0 ? deckCache.Select(d => d.id).ToArray() : null);
                    if (opts != null && opts.Length > 0)
                    {
                        var labels = opts.Select(o => (object)(tt.type == "deck" ? deckCache.First(d => d.id == o).label : tt.type == "macro" ? o : Actions.ValueLabel(tt.type, o))).ToArray();
                        var cb = new TCombo(280, labels) { SelectedIndex = Math.Max(0, Array.IndexOf(opts, current)) };
                        cb.SelectedIndexChanged += (s, e) => Save(tt.type + ":" + opts[Math.Max(0, cb.SelectedIndex)]);
                        holder.Controls.Add(cb);
                        if (current == null || Array.IndexOf(opts, current) < 0) Save(tt.type + ":" + opts[0]);
                    }
                    else if (tt.type != "none" && tt.type != "control")
                    {
                        var box = new TInput(280) { Text = current ?? "" };
                        box.Box.TextChanged += (s, e) => Save(tt.type + ":" + box.Text.Trim());
                        holder.Controls.Add(box);
                    }
                    else if (current == null) Save(tt.type == "control" ? "control:toggle" : "none");
                    if (!string.IsNullOrEmpty(tt.hint)) holder.Controls.Add(L.Text(tt.hint, true, 360));
                }
                type.SelectedIndexChanged += (s, e) => BuildValue(null);
                BuildValue(val);
                Row(c, PadName(p), L.Row(type, holder));
            }
            f.Controls.Add(c);
            var reset = new TButton("모두 기본값으로", BtnKind.Normal, "");
            reset.Click += (s, e) => { if (Dialogs.Confirm(this, "모든 버튼을 기본 배치로 되돌릴까요?", "되돌리기")) { if (!_demo) foreach (var p in Engine.Buttons) Kit.Set("bind." + p, null); RefreshPage(); } };
            var rc = new TCard(null); Full(rc, L.Row(reset)); f.Controls.Add(rc);
        }

        static List<(string id, string label)> DeckCache() =>
            Kit.Get("deck.cache", "").Split('\n').Where(x => x.Contains('\t')).Select(x => { var a = x.Split('\t'); return (a[0], a[1]); }).ToList();

        // ── 스틱 · 트리거 ──
        void BuildSticks(FlowLayoutPanel f)
        {
            Header(f, "스틱 · 트리거", "스틱마다 역할과 빠르기를 정합니다.");
            var roles = new[] { "mouse", "scroll", "arrows", "none" };
            object[] roleNames = { I18n.T("마우스"), I18n.T("스크롤"), I18n.T("방향키"), I18n.T("없음") };
            var c = new TCard("역할");
            var l = new TCombo(200, roleNames) { SelectedIndex = Math.Max(0, Array.IndexOf(roles, Engine.LeftRole)) };
            var r = new TCombo(200, roleNames) { SelectedIndex = Math.Max(0, Array.IndexOf(roles, Engine.RightRole)) };
            l.SelectedIndexChanged += (s, e) => { if (!_demo) Engine.LeftRole = roles[l.SelectedIndex]; };
            r.SelectedIndexChanged += (s, e) => { if (!_demo) Engine.RightRole = roles[r.SelectedIndex]; };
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
            var nc = new TCard(null); Full(nc, L.Row(add, L.Text("만든 매크로는 '버튼' 탭에서 '매크로'로 고르면 버튼에 걸립니다.", true))); f.Controls.Add(nc);
        }

        // ── 연동 ──
        void BuildLink(FlowLayoutPanel f)
        {
            Header(f, "연동", "ReNow 로 리플레이를 저장하고, DeckNow 의 덱 버튼을 컨트롤러로 누릅니다.");
            var rn = new TCard("ReNow", "리플레이 녹화기 — 버튼에 'ReNow › 리플레이 저장'을 걸면 게임 중에도 컨트롤러로 저장합니다");
            bool rnOk = _demo || Integrations.ReNowAvailable;
            Full(rn, L.Text(rnOk ? I18n.T("● ReNow 가 켜져 있어 바로 연동됩니다.") : I18n.T("○ ReNow 가 꺼져 있거나 로컬 API 가 꺼져 있습니다 (ReNow › 연동 · 공유)."), !rnOk));
            var site = new TButton("ReNow 받기", BtnKind.Normal, ""); site.Click += (s, e) => Kit.Open("https://kgy9948.github.io/ReNow/");
            Full(rn, L.Row(site));
            f.Controls.Add(rn);

            var dc = new TCard("DeckNow", "PC 컨트롤 덱 — 폰과 같은 방식으로 PIN 을 넣어 연결하면, 덱 버튼을 컨트롤러 버튼에 걸 수 있습니다");
            bool paired = _demo || Integrations.DeckToken.Length > 0;
            var pin = new TInput(140);
            var status = L.Text(paired ? I18n.T("● 연결됨") : I18n.T("○ 연결 안 됨 — DeckNow 창의 PIN 6자리를 넣으세요"), !paired);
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
            var open = new TButton("DeckNow 받기", BtnKind.Normal, ""); open.Click += (s, e) => Kit.Open("https://kgy9948.github.io/DeckNow/");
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
                status.Text = I18n.F("● 덱 버튼 {0}개를 불러왔습니다 — '버튼' 탭에서 'DeckNow 버튼'으로 고르세요", list.Count);
            }
            catch (Exception ex) { status.Text = ex.Message; }
        }

        // ── 설정 ──
        void BuildExtraSettings(FlowLayoutPanel f)
        {
            var c = new TCard("ControlNow");
            var auto = new TCheck("Windows 에 로그인하면 알림 영역에서 시작") { Checked = AutoRun };
            auto.CheckedChanged += (s, e) => { if (!_demo) AutoRun = auto.Checked; };
            Full(c, auto);
            var rum = new TCheck("켜고 끌 때 진동으로 알리기") { Checked = Engine.RumbleOn };
            rum.CheckedChanged += (s, e) => { if (!_demo) Engine.RumbleOn = rum.Checked; };
            Full(c, rum);
            if (!Kit.IsAdmin)
            {
                var adm = new TButton("관리자 권한으로 다시 시작", BtnKind.Normal, "");
                adm.Click += (s, e) => { if (Kit.RelaunchElevated("")) { _exit = true; Application.Exit(); } };
                Full(c, L.Row(adm, L.Text("관리자로 실행된 창(작업 관리자 · 일부 게임 런처)도 조작하려면.", true)));
            }
            f.Controls.Add(c);
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static bool AutoRun
        {
            get { try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue("ControlNow") != null; } catch { return false; } }
            set { try { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (value) k.SetValue("ControlNow", "\"" + Kit.ExePath + "\" --tray"); else k.DeleteValue("ControlNow", false); } } catch (Exception ex) { Kit.Log("자동 실행 설정 실패: " + ex.Message); } }
        }
    }
}
