// 엔진: 컨트롤러를 125번/초 읽어 버튼 → 동작, 스틱 → 마우스 · 스크롤 · 방향키로 바꾼다
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using NowKit;

namespace ControlNow
{
    public sealed class Engine
    {
        public static Engine Instance;

        // ── 설정 (settings.json) ──
        public static readonly Pad[] Buttons = { Pad.A, Pad.B, Pad.X, Pad.Y, Pad.LB, Pad.RB, Pad.LT, Pad.RT, Pad.Up, Pad.Down, Pad.Left, Pad.Right, Pad.Back, Pad.Start, Pad.LS, Pad.RS, Pad.Guide };
        public static readonly Dictionary<Pad, string> Defaults = new Dictionary<Pad, string>
        {
            [Pad.A] = "mouse:left", [Pad.B] = "mouse:right", [Pad.X] = "key:backspace", [Pad.Y] = "system:osk",
            [Pad.LB] = "mouse:back", [Pad.RB] = "mouse:forward", [Pad.LT] = "media:voldown", [Pad.RT] = "media:volup",
            [Pad.Up] = "key:up", [Pad.Down] = "key:down", [Pad.Left] = "key:left", [Pad.Right] = "key:right",
            [Pad.Back] = "system:taskview", [Pad.Start] = "key:win", [Pad.LS] = "mouse:middle", [Pad.RS] = "key:enter", [Pad.Guide] = "control:toggle",
        };
        public static string Binding(Pad p) => Binding(ActiveProfile, p);
        public static void SetBinding(Pad p, string a) => Kit.Set("bind." + p, a);
        static string GlobalBinding(Pad p) => Kit.Get("bind." + p, Defaults.TryGetValue(p, out var d) ? d : "none");
        /// <summary>프로필(""=기본 배치)의 버튼 동작. 프로필에 없는 버튼은 기본 배치를 따름</summary>
        public static string Binding(string profile, Pad p) => string.IsNullOrEmpty(profile) ? GlobalBinding(p) : Kit.Get("p." + profile + ".bind." + p, GlobalBinding(p));
        public static void SetBinding(string profile, Pad p, string a) => Kit.Set(string.IsNullOrEmpty(profile) ? "bind." + p : "p." + profile + ".bind." + p, a);
        /// <summary>꾹 누르기 동작 ("" · none = 없음). 걸려 있으면 원래 동작은 뗄 때 실행</summary>
        internal static Dictionary<Pad, string> TestLong;   // selftest 전용 (설정을 건드리지 않고 꾹 누르기 시험)
        public static string LongBinding(string profile, Pad p)
        {
            if (TestLong != null) return TestLong.TryGetValue(p, out var t) ? t : "";
            var g = Kit.Get("long." + p, "");
            return string.IsNullOrEmpty(profile) ? g : Kit.Get("p." + profile + ".long." + p, g);
        }
        public static void SetLongBinding(string profile, Pad p, string a) => Kit.Set(string.IsNullOrEmpty(profile) ? "long." + p : "p." + profile + ".long." + p, a == "none" || a == "" ? null : a);
        public static bool HasLong(string a) => !string.IsNullOrEmpty(a) && a != "none";
        public static double LongTime { get => Kit.GetNum("long.time", 0.5); set => Kit.Set("long.time", value); }
        public static double PrecisionFactor { get => Kit.GetNum("mouse.precision", 0.3); set => Kit.Set("mouse.precision", value); }
        public static bool BatteryAlert { get => Kit.GetBool("battery.alert", true); set => Kit.Set("battery.alert", value); }

        // ── 앱별 프로필: 맨 앞 프로그램이 프로필의 앱 목록에 있으면 그 배치를 씀 ──
        public static List<string> Profiles
        {
            get => Kit.Get("profiles", "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();
            set => Kit.Set("profiles", string.Join("\n", value));
        }
        public static string ProfileApps(string name) => Kit.Get("p." + name + ".apps", "");
        public static void SetProfileApps(string name, string apps) => Kit.Set("p." + name + ".apps", apps);
        static List<string> SplitApps(string s) => s.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Select(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? x.Substring(0, x.Length - 4) : x).Where(x => x.Length > 0).ToList();
        /// <summary>프로세스 이름에 맞는 프로필 (없으면 "")</summary>
        public static string ProfileFor(string process)
        {
            if (string.IsNullOrEmpty(process)) return "";
            foreach (var n in Profiles)
                if (SplitApps(ProfileApps(n)).Any(x => string.Equals(x, process, StringComparison.OrdinalIgnoreCase))) return n;
            return "";
        }
        /// <summary>새 프로필: 지금 기본 배치를 그대로 복사해 시작</summary>
        public static void CreateProfile(string name, string apps)
        {
            var list = Profiles; if (list.Contains(name)) return;
            foreach (var p in Buttons) { Kit.Set("p." + name + ".bind." + p, GlobalBinding(p)); var l = Kit.Get("long." + p, ""); if (HasLong(l)) Kit.Set("p." + name + ".long." + p, l); }
            SetProfileApps(name, apps);
            list.Add(name); Profiles = list;
        }
        public static void DeleteProfile(string name)
        {
            foreach (var p in Buttons) { Kit.Set("p." + name + ".bind." + p, null); Kit.Set("p." + name + ".long." + p, null); }
            Kit.Set("p." + name + ".apps", null);
            var list = Profiles; list.Remove(name); Profiles = list;
            if (ActiveProfile == name) ActiveProfile = "";
        }
        public static volatile string ActiveProfile = "";
        public static string LeftRole { get => Kit.Get("stick.left", "mouse"); set => Kit.Set("stick.left", value); }
        public static string RightRole { get => Kit.Get("stick.right", "scroll"); set => Kit.Set("stick.right", value); }
        public static double Speed { get => Kit.GetNum("mouse.speed", 1400); set => Kit.Set("mouse.speed", value); }     // 끝까지 밀 때 초당 px
        public static double Curve { get => Kit.GetNum("mouse.curve", 2.0); set => Kit.Set("mouse.curve", value); }       // 1 = 그대로 · 클수록 살살 밀 때 정밀
        public static double Deadzone { get => Kit.GetNum("deadzone", 0.15); set => Kit.Set("deadzone", value); }
        public static double ScrollSpeed { get => Kit.GetNum("scroll.speed", 12); set => Kit.Set("scroll.speed", value); } // 끝까지 밀 때 초당 휠 칸
        public static bool ScrollInvert { get => Kit.GetBool("scroll.invert", false); set => Kit.Set("scroll.invert", value); }
        public static double TriggerAt { get => Kit.GetNum("trigger.at", 0.5); set => Kit.Set("trigger.at", value); }
        public static bool AutoPause { get => Kit.GetBool("autopause", true); set => Kit.Set("autopause", value); }
        public static string GameList { get => Kit.Get("games", ""); set => Kit.Set("games", value); }
        public static bool RumbleOn { get => Kit.GetBool("rumble", true); set => Kit.Set("rumble", value); }

        // ── 상태 (화면이 읽음) ──
        public volatile bool Enabled = true;
        public volatile string PausedBy = "";     // 게임 중이면 그 프로그램 이름
        public PadState Last;
        public volatile bool Precision;           // 정밀 모드 버튼을 누르고 있는 중
        /// <summary>처음 설정 마법사가 앞에 있어 컨트롤러를 마법사가 받는 중 — 마우스 · 키를 보내지 않음</summary>
        public volatile bool Captured;
        bool _captured;
        public int Connected;
        public event Action<string> Notice;       // 켜짐 · 꺼짐 · 연결 등 알림

        readonly ISink _sink;
        readonly Dictionary<Pad, string> _held = new Dictionary<Pad, string>();
        readonly Dictionary<Pad, double> _heldFor = new Dictionary<Pad, double>(), _nextRepeat = new Dictionary<Pad, double>();
        Pad _prev;
        readonly HashSet<Pad> _tapPending = new HashSet<Pad>();
        double _mx, _my, _sy, _sx, _comboFor, _pauseMouseUntil, _now;
        bool _comboFired;
        Thread _t;
        volatile bool _stop;

        public Engine(ISink sink) { _sink = sink; }

        public void Start()
        {
            _t = new Thread(Loop) { IsBackground = true, Name = "pad", Priority = ThreadPriority.AboveNormal };
            _t.Start();
        }
        public void Stop() { _stop = true; }

        void Loop()
        {
            var sw = Stopwatch.StartNew(); double last = 0; int checkFg = 0, checkBattery = 59, lastConnected = -1;
            bool fast = Labs.On(Labs.FastPoll);
            while (!_stop)
            {
                double now = sw.Elapsed.TotalSeconds, dt = Math.Min(0.05, now - last); last = now;
                var merged = new PadState { Connected = false };
                int n = 0;
                for (int i = 0; i < 4; i++)
                {
                    var s = XInput.Read(i);
                    if (!s.Connected) continue;
                    n++;
                    merged.Connected = true; merged.Buttons |= s.Buttons;
                    if (Math.Abs(s.LX) > Math.Abs(merged.LX)) merged.LX = s.LX; if (Math.Abs(s.LY) > Math.Abs(merged.LY)) merged.LY = s.LY;
                    if (Math.Abs(s.RX) > Math.Abs(merged.RX)) merged.RX = s.RX; if (Math.Abs(s.RY) > Math.Abs(merged.RY)) merged.RY = s.RY;
                    merged.LT = Math.Max(merged.LT, s.LT); merged.RT = Math.Max(merged.RT, s.RT);
                    if (merged.Battery < 0) merged.Battery = XInput.Battery(i);
                }
                if (n != lastConnected) { if (lastConnected >= 0) Notice?.Invoke(n > lastConnected ? I18n.T("컨트롤러 연결됨") : I18n.T("컨트롤러 연결 끊김")); lastConnected = n; }
                Connected = n;
                if (++checkFg >= (fast ? 60 : 30))
                {
                    checkFg = 0;
                    fast = Labs.On(Labs.FastPoll);
                    var fg = ForegroundProcess(out var full);
                    var prof = ProfileFor(fg);
                    if (prof != ActiveProfile) { ReleaseAll(); ActiveProfile = prof; Kit.Log("프로필: " + (prof.Length > 0 ? prof : "기본")); }
                    // 프로필이 있는 앱은 컨트롤러로 조작하려고 등록한 것이므로 멈추지 않음
                    PausedBy = AutoPause && prof.Length == 0 ? GameFor(fg, full) : "";
                    if (++checkBattery >= 60) { checkBattery = 0; CheckBattery(); }
                }
                Process(merged, dt);
                if (n == 0) Thread.Sleep(500);   // 컨트롤러가 없으면 거의 쉰다
                else if (fast) FastNap.Sleep(4);   // 🧪 빠른 입력 읽기: 약 250 Hz
                else { FastNap.Release(); Thread.Sleep(8); }   // 기본 타이머(15.6 ms)라 실제로는 약 64 Hz
            }
            ReleaseAll();
            FastNap.Release();
        }

        // ── 배터리 부족 알림: 무선 컨트롤러가 '낮음' 이하로 떨어지면 한 번 (다시 오르면 다시 알릴 수 있음) ──
        readonly int[] _battWarned = new int[4];
        void CheckBattery()
        {
            for (int i = 0; i < 4; i++)
            {
                if (!XInput.Read(i).Connected) { _battWarned[i] = 0; continue; }
                int b = XInput.Battery(i);
                if (b < 0) continue;
                if (b >= 2) { _battWarned[i] = 0; continue; }
                if (_battWarned[i] == 0 && BatteryAlert)
                {
                    _battWarned[i] = 1;
                    Kit.Log($"컨트롤러 {i + 1} 배터리 부족 ({b})");
                    Notice?.Invoke(I18n.F(b == 0 ? "컨트롤러 {0} 배터리가 거의 다 됐습니다 — 충전하세요" : "컨트롤러 {0} 배터리가 부족합니다", i + 1));
                }
            }
        }

        public bool Active => Enabled && PausedBy.Length == 0;

        /// <summary>한 번 처리 (시간 dt 초). 시험(selftest)도 이 함수를 직접 부른다</summary>
        public void Process(PadState s, double dt)
        {
            _now += dt;
            if (s.Connected)
            {
                if (s.LT >= TriggerAt) s.Buttons |= Pad.LT;
                if (s.RT >= TriggerAt) s.Buttons |= Pad.RT;
            }
            Last = s;
            var cur = s.Connected ? s.Buttons : Pad.None;
            if (Captured)
            {
                if (!_captured) { _captured = true; ReleaseAll(); }
                _comboFor = 0; _comboFired = false; _prev = cur; return;   // 뗄 때까지 아무것도 (마법사를 닫을 때 누르고 있던 버튼은 무시)
            }
            _captured = false;

            // Back + Start 1초 = 켜기 · 끄기 (가이드 버튼이 없는 컨트롤러용)
            if ((cur & (Pad.Back | Pad.Start)) == (Pad.Back | Pad.Start))
            {
                _tapPending.Remove(Pad.Back); _tapPending.Remove(Pad.Start);   // 둘을 같이 누르면 각자의 동작은 하지 않음
                _comboFor += dt;
                if (_comboFor >= 1.0 && !_comboFired) { _comboFired = true; ReleaseAll(); Toggle(); }
                _prev = cur; return;
            }
            if (_comboFired && (cur & (Pad.Back | Pad.Start)) != 0) { _prev = cur; return; }   // 손을 뗄 때까지 아무것도
            _comboFor = 0; _comboFired = false;

            bool active = Active;
            string prof = ActiveProfile;
            foreach (var p in Buttons)
            {
                bool now = (cur & p) != 0, was = (_prev & p) != 0;
                string act = Binding(prof, p), lng = LongBinding(prof, p);
                bool hasLong = HasLong(lng);
                bool alwaysWorks = act == "control:toggle";   // 꺼져 있어도 켜기는 돼야 함
                // Back · Start 는 뗄 때 동작 (둘을 같이 누르는 켜기 · 끄기와 헷갈리지 않게). 꾹 누르기 동작이 걸린 버튼도 뗄 때
                bool tapOnRelease = p == Pad.Back || p == Pad.Start || hasLong;
                if (tapOnRelease)
                {
                    if (now && !was) { _tapPending.Add(p); _heldFor[p] = 0; }
                    else if (now && was && hasLong && _tapPending.Contains(p))
                    {
                        _heldFor[p] = (_heldFor.TryGetValue(p, out var hf) ? hf : 0) + dt;
                        if (_heldFor[p] >= LongTime)
                        {
                            _tapPending.Remove(p);
                            if (active || lng == "control:toggle") { Feedback(); Actions.Press(lng, _sink, this); Actions.Release(lng, _sink, this); }
                        }
                    }
                    else if (!now && was)
                    {
                        _heldFor.Remove(p);
                        if (_tapPending.Remove(p) && (active || alwaysWorks)) { Feedback(); Actions.Press(act, _sink, this); Actions.Release(act, _sink, this); }
                    }
                    continue;
                }
                if (now && !was)
                {
                    if (!active && !alwaysWorks) continue;
                    Feedback();
                    Actions.Press(act, _sink, this);
                    if (Actions.IsHold(act)) _held[p] = act;
                    _heldFor[p] = 0; _nextRepeat[p] = 0.40;
                }
                else if (now && was && _heldFor.ContainsKey(p))
                {
                    _heldFor[p] += dt;
                    if (active && Actions.Repeats(act) && _heldFor[p] >= _nextRepeat[p])
                    {
                        _nextRepeat[p] += 0.06;
                        Actions.Split(act, out var t, out _);
                        if (t == "key") { var vks = Keys.Combo(act.Substring(4)); if (vks != null) _sink.Key(vks[0], true); }   // 키 반복 = 누른 채 down 을 더 보냄
                        else Actions.Press(act, _sink, this);
                    }
                }
                else if (!now && was)
                {
                    if (_held.TryGetValue(p, out var h)) { Actions.Release(h, _sink, this); _held.Remove(p); }
                    _heldFor.Remove(p);
                }
            }
            _prev = cur;
            if (!active || !s.Connected) return;

            // ── 스틱 ──
            Stick(LeftRole, s.LX, s.LY, dt, true);
            string rr = RightRole;
            if (rr == "gesture" && !Labs.On(Labs.Gesture)) rr = "scroll";   // 실험실을 끄면 기본(스크롤)으로
            Stick(rr, s.RX, s.RY, dt, false);
        }

        readonly double[] _smx = new double[2], _smy = new double[2];
        bool _gestureArmed = true;

        /// <summary>🧪 진동 피드백 (실험실이 켜져 있을 때만)</summary>
        void Feedback() { if (Labs.On(Labs.ClickRumble) && _sink is SendInputSink) XInput.Rumble(0, 25, 14000); }

        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        /// <summary>🧪 화면 끝 넘기기: 커서가 전체 화면의 끝에 붙은 채 더 밀면 반대쪽 끝으로. 넘겼으면 true</summary>
        static bool WrapCursor(int dx, int dy)
        {
            try
            {
                if (!GetCursorPos(out var c)) return false;
                var vs = System.Windows.Forms.SystemInformation.VirtualScreen;
                int x = c.X, y = c.Y; bool w = false;
                if (dx < 0 && c.X <= vs.Left) { x = vs.Right - 2; w = true; }
                else if (dx > 0 && c.X >= vs.Right - 1) { x = vs.Left + 1; w = true; }
                if (dy < 0 && c.Y <= vs.Top) { y = vs.Bottom - 2; w = true; }
                else if (dy > 0 && c.Y >= vs.Bottom - 1) { y = vs.Top + 1; w = true; }
                if (w) SetCursorPos(x, y);
                return w;
            }
            catch { return false; }
        }

        readonly Dictionary<string, ushort> _arrowHeld = new Dictionary<string, ushort>();
        void Stick(string role, float x, float y, double dt, bool left)
        {
            double dz = Deadzone;
            double mag = Math.Sqrt(x * x + y * y);
            double k = mag <= dz ? 0 : (mag - dz) / (1 - dz) / mag;   // 데드존 밖을 0..1 로 다시 맞춤
            double ax = x * k, ay = y * k;
            if (role == "mouse" && Labs.On(Labs.Smooth))
            {
                // 🧪 커서 부드럽게: 스틱 값을 짧게(약 70ms) 평균 내어 손떨림 · 급한 꺾임을 줄임
                double a = 1 - Math.Exp(-dt / 0.07);
                int i = left ? 0 : 1;
                _smx[i] += (ax - _smx[i]) * a; _smy[i] += (ay - _smy[i]) * a;
                if (Math.Abs(_smx[i]) < 0.002 && Math.Abs(_smy[i]) < 0.002 && ax == 0 && ay == 0) { _smx[i] = 0; _smy[i] = 0; }
                ax = _smx[i]; ay = _smy[i];
            }
            switch (role)
            {
                case "mouse":
                {
                    if (_now < _pauseMouseUntil) return;
                    double m = Math.Sqrt(ax * ax + ay * ay); if (m <= 0) return;
                    double sp = Math.Pow(Math.Min(1, m), Curve) * Speed * dt / m;
                    if (Precision) sp *= Math.Max(0.05, Math.Min(1, PrecisionFactor));
                    _mx += ax * sp; _my -= ay * sp;
                    int ix = (int)_mx, iy = (int)_my; _mx -= ix; _my -= iy;
                    if ((ix != 0 || iy != 0) && Labs.On(Labs.Wrap) && _sink is SendInputSink && WrapCursor(ix, iy)) break;
                    _sink.MouseMove(ix, iy);
                    break;
                }
                case "gesture":
                {
                    // 🧪 스틱 튕기기: 가운데에서 끝까지 튕기면 그 방향 동작 한 번, 가운데로 돌아오면 다시
                    double m = Math.Sqrt(x * x + y * y);
                    if (m < 0.3) { _gestureArmed = true; break; }
                    if (!_gestureArmed || m < 0.8) break;
                    _gestureArmed = false;
                    string dir = Math.Abs(x) > Math.Abs(y) ? (x > 0 ? "right" : "left") : (y > 0 ? "up" : "down");
                    var act = Labs.GestureAction(dir);
                    if (HasLong(act)) { Feedback(); Actions.Press(act, _sink, this); Actions.Release(act, _sink, this); }
                    break;
                }
                case "scroll":
                {
                    double inv = ScrollInvert ? -1 : 1;
                    _sy += Math.Sign(ay) * Math.Pow(Math.Abs(ay), 1.5) * ScrollSpeed * 120 * dt * inv;
                    _sx += Math.Sign(ax) * Math.Pow(Math.Abs(ax), 1.5) * ScrollSpeed * 120 * dt * inv;
                    // 휠 한 칸(120) 단위: 그보다 작은 값은 많은 앱이 무시한다
                    int ny = (int)(_sy / 120) * 120, nx = (int)(_sx / 120) * 120;
                    if (ny != 0 || nx != 0) { _sink.Wheel(ny, nx); _sy -= ny; _sx -= nx; }
                    break;
                }
                case "arrows":
                {
                    string side = left ? "L" : "R";
                    Arrow(side + "x", ax > 0.5 ? (ushort)0x27 : ax < -0.5 ? (ushort)0x25 : (ushort)0);
                    Arrow(side + "y", ay > 0.5 ? (ushort)0x26 : ay < -0.5 ? (ushort)0x28 : (ushort)0);
                    break;
                }
            }
        }
        readonly Dictionary<string, double> _arrowNext = new Dictionary<string, double>();
        /// <summary>스틱으로 방향키: 기울이면 누르고, 계속 기울이면 0.4초 뒤부터 반복 (보낸 키는 Windows 가 스스로 반복하지 않음)</summary>
        void Arrow(string slot, ushort vk)
        {
            _arrowHeld.TryGetValue(slot, out var cur);
            if (cur == vk)
            {
                if (vk != 0 && _now >= (_arrowNext.TryGetValue(slot, out var nx) ? nx : double.MaxValue)) { _sink.Key(vk, true); _arrowNext[slot] = _now + 0.06; }
                return;
            }
            if (cur != 0) _sink.Key(cur, false);
            if (vk != 0) { _sink.Key(vk, true); _arrowNext[slot] = _now + 0.40; }
            _arrowHeld[slot] = vk;
        }

        public void ReleaseAll()
        {
            foreach (var h in _held.Values.ToList()) Actions.Release(h, _sink, this);
            _held.Clear(); _heldFor.Clear(); _tapPending.Clear();
            Precision = false;
            foreach (var a in _arrowHeld.Values.Where(v => v != 0).ToList()) _sink.Key(a, false);
            _arrowHeld.Clear();
        }

        public void Toggle()
        {
            Enabled = !Enabled;
            if (!Enabled) ReleaseAll();
            if (RumbleOn) XInput.Rumble(0, Enabled ? 120 : 60, Enabled ? (ushort)30000 : (ushort)18000);
            Kit.Log("ControlNow " + (Enabled ? "켬" : "끔"));
            Notice?.Invoke(Enabled ? I18n.T("ControlNow 켜짐 — 컨트롤러로 PC 를 조작합니다") : I18n.T("ControlNow 꺼짐 — 컨트롤러가 게임 · 앱에 그대로 갑니다"));
        }

        public void PauseMouse() => _pauseMouseUntil = _now + 3;

        // ── 게임 중 자동 멈춤: 맨 앞 창이 전체 화면이거나 목록에 있는 프로그램이면 ──
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

        /// <summary>맨 앞 창의 프로그램 이름 ("" = 바탕 화면 · 작업 표시줄 · 자기 자신 · 모름). full = 그 창이 화면을 꽉 채움</summary>
        public static string ForegroundProcess(out bool full)
        {
            full = false;
            try
            {
                var h = GetForegroundWindow();
                if (h == IntPtr.Zero || h == GetShellWindow() || h == GetDesktopWindow()) return "";
                var cls = new StringBuilder(64); GetClassName(h, cls, 64);
                if (cls.ToString() == "WorkerW" || cls.ToString() == "Progman") return "";
                GetWindowThreadProcessId(h, out int pid);
                if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) return "";
                string name;
                try { using (var p = System.Diagnostics.Process.GetProcessById(pid)) name = p.ProcessName; } catch { return ""; }
                if (GetWindowRect(h, out var r))
                {
                    var scr = System.Windows.Forms.Screen.FromHandle(h).Bounds;
                    full = r.L <= scr.Left && r.T <= scr.Top && r.R >= scr.Right && r.B >= scr.Bottom;
                }
                return name;
            }
            catch { return ""; }
        }

        public static string FullscreenGame() { var n = ForegroundProcess(out var full); return GameFor(n, full); }

        /// <summary>게임 중 자동 멈춤: 목록에 있는 프로그램이거나, 브라우저 · 동영상이 아닌 전체 화면 창이면 그 이름</summary>
        static string GameFor(string name, bool full)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (SplitApps(GameList).Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase))) return name;
            // 전체 화면 브라우저 · 동영상은 게임이 아님 (조작이 필요)
            var notGames = new[] { "chrome", "msedge", "firefox", "whale", "vlc", "mpc-hc64", "PotPlayerMini64", "explorer", "ApplicationFrameHost" };
            if (full && !notGames.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase))) return name;
            return "";
        }
    }
}
