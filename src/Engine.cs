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
        public static string Binding(Pad p) => Kit.Get("bind." + p, Defaults.TryGetValue(p, out var d) ? d : "none");
        public static void SetBinding(Pad p, string a) => Kit.Set("bind." + p, a);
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
            var sw = Stopwatch.StartNew(); double last = 0; int checkFg = 0, lastConnected = -1;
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
                if (++checkFg >= 60) { checkFg = 0; PausedBy = AutoPause ? FullscreenGame() : ""; }
                Process(merged, dt);
                Thread.Sleep(n == 0 ? 500 : 8);   // 컨트롤러가 없으면 거의 쉰다
            }
            ReleaseAll();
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
            foreach (var p in Buttons)
            {
                bool now = (cur & p) != 0, was = (_prev & p) != 0;
                string act = Binding(p);
                bool alwaysWorks = act == "control:toggle";   // 꺼져 있어도 켜기는 돼야 함
                // Back · Start 는 뗄 때 동작 (둘을 같이 누르는 켜기 · 끄기와 헷갈리지 않게)
                bool tapOnRelease = p == Pad.Back || p == Pad.Start;
                if (tapOnRelease)
                {
                    if (now && !was) _tapPending.Add(p);
                    else if (!now && was && _tapPending.Remove(p) && (active || alwaysWorks)) { Actions.Press(act, _sink, this); Actions.Release(act, _sink); }
                    continue;
                }
                if (now && !was)
                {
                    if (!active && !alwaysWorks) continue;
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
                    if (_held.TryGetValue(p, out var h)) { Actions.Release(h, _sink); _held.Remove(p); }
                    _heldFor.Remove(p);
                }
            }
            _prev = cur;
            if (!active || !s.Connected) return;

            // ── 스틱 ──
            Stick(LeftRole, s.LX, s.LY, dt, true);
            Stick(RightRole, s.RX, s.RY, dt, false);
        }

        readonly Dictionary<string, ushort> _arrowHeld = new Dictionary<string, ushort>();
        void Stick(string role, float x, float y, double dt, bool left)
        {
            double dz = Deadzone;
            double mag = Math.Sqrt(x * x + y * y);
            double k = mag <= dz ? 0 : (mag - dz) / (1 - dz) / mag;   // 데드존 밖을 0..1 로 다시 맞춤
            double ax = x * k, ay = y * k;
            switch (role)
            {
                case "mouse":
                {
                    if (_now < _pauseMouseUntil) return;
                    double m = Math.Sqrt(ax * ax + ay * ay); if (m <= 0) return;
                    double sp = Math.Pow(Math.Min(1, m), Curve) * Speed * dt / m;
                    _mx += ax * sp; _my -= ay * sp;
                    int ix = (int)_mx, iy = (int)_my; _mx -= ix; _my -= iy;
                    _sink.MouseMove(ix, iy);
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
            foreach (var h in _held.Values.ToList()) Actions.Release(h, _sink);
            _held.Clear(); _heldFor.Clear();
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

        public static string FullscreenGame()
        {
            try
            {
                var h = GetForegroundWindow();
                if (h == IntPtr.Zero || h == GetShellWindow() || h == GetDesktopWindow()) return "";
                var cls = new StringBuilder(64); GetClassName(h, cls, 64);
                if (cls.ToString() == "WorkerW" || cls.ToString() == "Progman") return "";
                GetWindowThreadProcessId(h, out int pid);
                string name;
                try { using (var p = System.Diagnostics.Process.GetProcessById(pid)) name = p.ProcessName; } catch { return ""; }
                if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) return "";
                var list = GameList.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().Replace(".exe", "")).ToList();
                if (list.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase))) return name;
                if (!GetWindowRect(h, out var r)) return "";
                var scr = System.Windows.Forms.Screen.FromHandle(h).Bounds;
                bool full = r.L <= scr.Left && r.T <= scr.Top && r.R >= scr.Right && r.B >= scr.Bottom;
                // 전체 화면 브라우저 · 동영상은 게임이 아님 (조작이 필요)
                var notGames = new[] { "chrome", "msedge", "firefox", "whale", "vlc", "mpc-hc64", "PotPlayerMini64", "explorer", "ApplicationFrameHost" };
                if (full && !notGames.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase))) return name;
            }
            catch { }
            return "";
        }
    }
}
