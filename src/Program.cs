using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using NowKit;

namespace ControlNow
{
    static class Program
    {
        public static bool StartHidden;
        /// <summary>--setup [N] : 처음 설정 마법사를 N 단계(1부터)부터 연다 (-1 = 아님)</summary>
        public static int SetupStep = -1;

        [STAThread]
        static int Main(string[] args)
        {
            Kit.Meta = new AppMeta
            {
                Name = "GripOn", OldNames = new[] { "ControlNow" }, Repo = "kgy9948/GripOn", Brand = Color.FromArgb(0x51, 0x46, 0xC4), BrandDark = Color.FromArgb(0x92, 0x8C, 0xDA),
                DescKo = "게임 컨트롤러로 PC 를 조작 — 마우스 · 키 · 매크로 · 볼륨 · Rewynd · TapDeck", DescEn = "Control the PC with a game controller — mouse, keys, macros, volume, Rewynd, TapDeck",
                UpdateKo = "설치하는 몇 초 동안 컨트롤러로 PC 를 조작할 수 없습니다. 마우스나 키보드를 옆에 두세요. 버튼 설정은 그대로입니다.",
                UpdateEn = "You cannot control the PC with your controller for a few seconds, so keep a mouse or keyboard at hand. Your button mappings are kept.",
                NeedsAdmin = false, ExtraThemes = false, Cli = true, TrayArg = "--tray",
            };
            if (Updater.HandleApplyUpdate(args)) return 0;
            if (args.Length >= 2 && args[0] == "--shot") { DevShot.Run(args, () => { MainForm.Demo(); return new MainForm(); }); return 0; }
            if (args.Length >= 2 && args[0] == "--shot-wizard") return FirstRun.DevShots(args);
            if (args.Length >= 1 && args[0] == "--wizard-test") return FirstRun.DevTest();
            if (args.Length > 0 && !args[0].StartsWith("--") || args.Length > 0 && (args[0] == "--help" || args[0] == "-h")) return CliMain(args);
            if (!Kit.SingleInstance()) return 0;
            StartHidden = args.Contains("--tray");
            int si = Array.IndexOf(args, "--setup");
            if (si >= 0) { StartHidden = false; SetupStep = si + 1 < args.Length && int.TryParse(args[si + 1], out int n) ? Math.Max(0, n - 1) : 0; }
            try { SysLabs.Reconcile(); } catch (Exception ex) { Kit.Log("실험실 확인 실패: " + ex.Message); }
            Engine.Instance = new Engine(new SendInputSink());
            Engine.Instance.Start();
            NamuLabs.CmdPipe.Serve("GripOn", q => q.Length == 1 ? Live(q[0]) : null, Kit.Log);
            Kit.RunGui(() => new MainForm());
            NamuLabs.CmdPipe.Stop();
            Engine.Instance.Stop();
            return 0;
        }

        /// <summary>켜져 있는 ControlNow 가 하는 대답 (뒤 스레드)</summary>
        static Dictionary<string, object> Live(string what)
        {
            var e = Engine.Instance;
            if (what == "pause" || what == "resume")
            {
                bool on = what == "resume"; if (e.Enabled != on) e.Toggle();
                return NamuLabs.CmdPipe.Ok("paused", !on, "message", I18n.T(on ? "컨트롤러로 다시 PC 를 조작합니다" : "컨트롤러로 PC 를 조작하지 않습니다"));
            }
            return what == "status" ? NamuLabs.CmdPipe.Ok("paused", !e.Enabled, "inGame", e.PausedBy.Length > 0, "profile", Engine.ActiveProfile) : null;
        }
        /// <summary>창(또는 알림 영역의 앱)이 켜져 있는지</summary>
        static bool IsOpen()
        {
            try { if (!System.Threading.Mutex.TryOpenExisting(@"Local\NAMU.LABS." + Kit.Meta.Name, System.Security.AccessControl.MutexRights.Synchronize, out var m)) return false; m.Dispose(); return true; }
            catch (UnauthorizedAccessException) { return true; }   // 관리자 권한으로 켜져 있음
        }
        /// <summary>안 됨: --json 이면 {"ok":false,…}, 아니면 글</summary>
        static int Fail(string code, string message, int exit = 1)
        {
            if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", false, "error", code, "message", I18n.T(message))); else Cli.Err(message);
            return exit;
        }
        static int CliMain(string[] argv)
        {
            Cli.Begin();
            var a = Cli.Parse(argv);
            string cmd = a.Count > 0 ? a[0].ToLowerInvariant() : "help"; if (a.Count > 0) a.RemoveAt(0);
            try
            {
                switch (cmd)
                {
                    case "status":
                        if (Cli.Json)
                        {
                            string line = NamuLabs.CmdPipe.Ask("GripOn", new[] { "status" }, 3000, out _, out _); var live = line == null ? null : MiniJson.Parse(line);
                            Cli.JsonOut(MiniJson.O("ok", true, "version", Kit.Version, "running", live != null || IsOpen(),
                                "controllers", Enumerable.Range(0, 4).Where(i => XInput.Read(i).Connected).Select(i => { int b = XInput.Battery(i); return (object)MiniJson.O("n", (double)(i + 1), "battery", b < 0 ? null : (object)(double)b); }).ToList(),
                                "profile", MiniJson.Str(live, "profile") ?? "", "paused", MiniJson.Bool(live, false, "paused"), "inGame", MiniJson.Bool(live, false, "inGame")));
                            return 0;
                        }
                        for (int i = 0; i < 4; i++)
                        {
                            var s = XInput.Read(i);
                            Cli.Out(I18n.F("컨트롤러 {0}: {1}", i + 1, s.Connected ? I18n.T("연결됨") + " · " + I18n.T("배터리 ") + BatteryText(XInput.Battery(i)) : I18n.T("없음")));
                        }
                        return 0;
                    case "pause": case "resume": return NamuLabs.CmdPipe.Run("GripOn", argv, Kit.Version, !I18n.En);
                    case "update": return Updater.Command(a);
                    case "bindings":
                        if (Cli.Json) { var bd = new Dictionary<string, object>(); foreach (var p in Engine.Buttons) bd[p.ToString()] = Engine.Binding(p); Cli.JsonOut(MiniJson.O("ok", true, "buttons", bd, "leftStick", Engine.LeftRole, "rightStick", Engine.RightRole)); return 0; }
                        foreach (var p in Engine.Buttons) Cli.Out($"{p,-6} {Engine.Binding(p),-28} {Actions.Describe(Engine.Binding(p))}");
                        Cli.Out($"{I18n.T("왼쪽 스틱")}: {Engine.LeftRole}   {I18n.T("오른쪽 스틱")}: {Engine.RightRole}");
                        return 0;
                    case "bind":
                        if (a.Count < 2 || !Enum.TryParse(a[0], true, out Pad pad) || !Engine.Buttons.Contains(pad)) { Cli.Err("gripon bind <A|B|X|Y|LB|RB|LT|RT|Up|Down|Left|Right|Back|Start|LS|RS|Guide> <" + I18n.T("동작") + ">   " + I18n.T("예: key:ctrl+c · mouse:left · macro:이름 · renow:save · deck:b1 · none")); return 2; }
                        Engine.SetBinding(pad, a[1]); Cli.Out($"{pad} → {Actions.Describe(a[1])}"); return 0;
                    case "run":
                        if (a.Count == 0) { Cli.Err("gripon run <" + I18n.T("동작") + ">"); return 2; }
                        System.Threading.Thread.Sleep(300);
                        Actions.Press(a[0], new SendInputSink(), null); Actions.Release(a[0], new SendInputSink());
                        System.Threading.Thread.Sleep(1500);   // 매크로 · 연동이 끝날 시간
                        return 0;
                    case "profiles":
                        if (Cli.Json) { Cli.JsonOut(MiniJson.O("ok", true, "count", (double)Engine.Profiles.Count, "names", Engine.Profiles.Select(n => (object)n).ToList())); return 0; }
                        if (Engine.Profiles.Count == 0) { Cli.Out(I18n.T("앱별 프로필이 없습니다 (버튼 탭에서 만듦)")); return 0; }
                        foreach (var n in Engine.Profiles)
                        {
                            Cli.Out("[" + n + "]  " + I18n.T("쓸 프로그램") + ": " + Engine.ProfileApps(n));
                            foreach (var p in Engine.Buttons) { var b = Engine.Binding(n, p); if (b != Engine.Binding("", p)) Cli.Out($"  {p,-6} {b}"); }
                        }
                        return 0;
                    case "macros":
                        foreach (var m in Macros.All) Cli.Out("[" + m.Key + "]\n  " + m.Value.Replace("\n", "\n  "));
                        return 0;
                    case "labs":
                        if (a.Count > 0 && a[0].ToLowerInvariant() == "restore")
                        {
                            var errs = SysLabs.RestoreAll();
                            foreach (var er in errs) Cli.Err(er);
                            Cli.Out(errs.Count == 0 ? I18n.T("실험 기능을 모두 껐고, 바꾼 Windows 설정을 원래 값으로 되돌렸습니다.") : I18n.T("일부를 되돌리지 못했습니다 (백업은 남아 있음):"));
                            return errs.Count == 0 ? 0 : 1;
                        }
                        foreach (var k in Labs.Plain) Cli.Out($"{"lab." + k,-22} {(Labs.On(k) ? "on" : "off")}");
                        foreach (var t in SysLabs.All) Cli.Out($"{"lab." + t.Id,-22} {(Labs.On(t.Id) ? "on" : "off")}  {(SysLabs.Changed(t) ? I18n.T("(Windows 설정 바뀜 · 원래 값 백업됨)") : "")}  {I18n.T(t.Name)}");
                        return 0;
                    case "selftest": return SelfTest();
                    case "version": if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", true, "version", Kit.Version)); else Cli.Out("GripOn " + Kit.Version); return 0;
                    case "help": case "-h": case "--help": case "/?": Help(); return 0;
                    default: if (Cli.Json) return Fail("unknown-command", I18n.F("알 수 없는 명령: {0}", cmd), 2); Cli.Err(I18n.F("알 수 없는 명령: {0}", cmd)); Help(); return 2;
                }
            }
            catch (Exception ex) { return Fail("failed", ex.GetBaseException().Message); }
        }

        public static string BatteryText(int b) => b < 0 ? I18n.T("유선 · 모름") : new[] { I18n.T("비었음"), I18n.T("낮음"), I18n.T("보통"), I18n.T("가득") }[Math.Max(0, Math.Min(3, b))];

        /// <summary>컨트롤러 없이 엔진 시험: 정해 둔 상태를 넣고 나온 입력(기록)을 확인. 실제로 누르지 않음 · 설정을 바꾸지 않음(기본 배치 기준)</summary>
        static int SelfTest()
        {
            bool ok = true;
            void Check(bool c, string what) { Cli.Out((c ? "PASS " : "FAIL ") + what); ok &= c; }
            var sink = new RecordSink();
            var e = new Engine(sink);
            PadState P(Pad b = Pad.None, float lx = 0, float ly = 0, float rx = 0, float ry = 0, float lt = 0, float rt = 0) => new PadState { Connected = true, Buttons = b, LX = lx, LY = ly, RX = rx, RY = ry, LT = lt, RT = rt };
            void Run(PadState s, double secs) { for (double t = 0; t < secs; t += 0.008) e.Process(s, 0.008); }
            bool Has(string x) => sink.Log.Contains(x);
            int Count(string x) => sink.Log.Count(y => y == x);

            if (Engine.Binding(Pad.A) != "mouse:left" || Engine.LeftRole != "mouse" || Engine.RightRole != "scroll") { Cli.Out("SKIP: 기본 배치가 아니라서 시험하지 않음"); return 0; }
            Run(P(), 0.1); Run(P(Pad.A), 0.1); Run(P(), 0.05);
            Check(Has("mouse left down") && Has("mouse left up") && sink.Log.IndexOf("mouse left down") < sink.Log.IndexOf("mouse left up"), "A = left click (down, then up)");
            sink.Log.Clear(); Run(P(lx: 1), 0.5);
            int mx = sink.Log.Where(x => x.StartsWith("move ")).Sum(x => int.Parse(x.Substring(5).Split(',')[0]));
            Check(mx > 500 && mx < 900, $"left stick full right 0.5 s moves ~{Engine.Speed * 0.5:0} px (got {mx})");
            sink.Log.Clear(); Run(P(lx: 0.1f), 0.5);
            Check(!sink.Log.Any(x => x.StartsWith("move ")), "inside deadzone: no movement");
            sink.Log.Clear(); Run(P(ry: 1), 0.5); Run(P(), 0.05);
            var wheels = sink.Log.Where(x => x.StartsWith("wheel ")).Select(x => int.Parse(x.Substring(6).Split(',')[0])).ToList();
            Check(wheels.Count > 0 && wheels.All(w => w > 0 && w % 120 == 0), $"right stick up scrolls up in whole notches ({wheels.Count} events)");
            sink.Log.Clear(); Run(P(Pad.Up), 0.7); Run(P(), 0.05);
            Check(Count("key 38 down") >= 4 && Count("key 38 up") == 1, $"D-pad up held 0.7 s repeats ({Count("key 38 down")} downs, 1 up)");
            sink.Log.Clear(); Run(P(rt: 0.9f), 0.05); Run(P(), 0.05);
            Check(Has("key 175 down"), "RT pressed past threshold = volume up");
            sink.Log.Clear(); Run(P(Pad.Back | Pad.Start), 1.2); Run(P(), 0.05);
            Check(!e.Enabled && !sink.Log.Any(x => x.Contains("key 91") || x.StartsWith("key 9 ")), "Back+Start 1 s turns off (no Win / task view sent)");
            sink.Log.Clear(); Run(P(Pad.A), 0.1); Run(P(lx: 1), 0.2); Run(P(), 0.05);
            Check(sink.Log.Count == 0, "while off: buttons and sticks do nothing");
            Run(P(Pad.Back | Pad.Start), 1.2); Run(P(), 0.05);
            Check(e.Enabled, "Back+Start again turns back on");
            sink.Log.Clear(); Run(P(Pad.A), 0.05); e.Toggle(); Run(P(), 0.05);
            Check(Has("mouse left down") && Has("mouse left up"), "turning off while a button is held releases it");
            e.Toggle();
            sink.Log.Clear(); Run(P(Pad.Back), 0.1); Run(P(Pad.Back | Pad.Start), 0.3); Run(P(), 0.1);
            Check(sink.Log.Count == 0 && e.Enabled, "Back pressed slightly before Start, released early: nothing happens");
            sink.Log.Clear(); Run(P(Pad.Back), 0.1); Run(P(), 0.05);
            Check(Has("key 91 down") && Has("key 9 down") && Has("key 91 up"), "Back tapped alone = task view (Win+Tab) on release");
            // 정밀 모드: 누르는 동안 커서가 느려짐
            sink.Log.Clear(); Actions.Press("control:precision", sink, e); Run(P(lx: 1), 0.5);
            int pmx = sink.Log.Where(x => x.StartsWith("move ")).Sum(x => int.Parse(x.Substring(5).Split(',')[0]));
            Actions.Release("control:precision", sink, e);
            Check(e.Precision == false && pmx > 0 && pmx < mx * (Engine.PrecisionFactor + 0.1), $"precision mode slows the cursor ({pmx} px vs {mx} px)");
            // 꾹 누르기: 짧게 = 원래 동작(뗄 때), 길게 = 꾹 누르기 동작 (원래 동작은 안 함)
            Engine.TestLong = new Dictionary<Pad, string> { [Pad.A] = "key:esc" };
            try
            {
                Run(P(), 0.05); sink.Log.Clear(); Run(P(Pad.A), 0.1);
                bool noneWhileHeld = sink.Log.Count == 0;
                Run(P(), 0.05);
                Check(noneWhileHeld && Has("mouse left down") && Has("mouse left up") && !Has("key 27 down"), "long-press set: short tap = normal action on release");
                sink.Log.Clear(); Run(P(Pad.A), Engine.LongTime + 0.1); Run(P(), 0.05);
                Check(Has("key 27 down") && Has("key 27 up") && !Has("mouse left down"), "long-press set: holding = long action only");
            }
            finally { Engine.TestLong = null; }
            Check(Engine.ProfileFor("") == "", "no foreground program = default layout");
            var bad = Macros.Check("key ctrl+c\nwait 100\ntext 안녕\nclick left\nmove 10 -5\nwheel -120\nfoo bar");
            Check(bad.Count == 1 && bad[0] == 7, "macro checker flags only the bad line");
            var ms = new RecordSink(); foreach (var line in "key ctrl+c\ntext 가\nclick right".Split('\n')) Macros.Step(line, ms);
            Check(string.Join("|", ms.Log) == "key 162 down|key 67 down|key 67 up|key 162 up|text 가|mouse right down|mouse right up", "macro steps produce the right input");
            Check(Keys.Combo("ctrl+shift+esc")?.Length == 3 && Keys.Combo("ctrl+nokey") == null && Keys.Vk("f12") == 0x7B, "key names");
            // 🧪 시스템 튜닝: 진짜 값은 읽기만, 바꾸고 되돌리는 것은 시험용 키(HKCU\Software\NowTest\ControlNow)로
            const string testPath = @"Software\NowTest\GripOn";
            try
            {
                Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(testPath, false);
                var rt = new RegTweak(Microsoft.Win32.Registry.CurrentUser, testPath, ("A", 0, Microsoft.Win32.RegistryValueKind.DWord), ("B", "x", Microsoft.Win32.RegistryValueKind.String));
                var b0 = rt.Capture(); rt.Apply(); bool on0 = rt.IsApplied(); rt.Restore(b0);
                bool gone;
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(testPath)) gone = k == null;
                Check(on0 && gone, "registry tweak: key that did not exist is removed again on restore");
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(testPath)) { k.SetValue("A", unchecked((int)0xFFFFFFFE), Microsoft.Win32.RegistryValueKind.DWord); k.SetValue("C", "keep"); }
                var b1 = rt.Capture(); rt.Apply(); bool on1 = rt.IsApplied(); rt.Restore(b1);
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(testPath))
                    Check(on1 && k != null && (int)k.GetValue("A") == unchecked((int)0xFFFFFFFE) && k.GetValueKind("A") == Microsoft.Win32.RegistryValueKind.DWord && k.GetValue("B") == null && (string)k.GetValue("C") == "keep",
                        "registry tweak: exact original values back (changed value restored, added value removed, others untouched)");
            }
            finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(testPath, false); using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\NowTest", true)) if (k != null && k.SubKeyCount == 0 && k.ValueCount == 0) { k.Close(); Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(@"Software\NowTest", false); } }
            var mouse = MouseAccelTweak.Read();
            Check(mouse.Length == 3 && SysLabs.MouseAccel.Capture() == string.Join(",", mouse), $"read pointer acceleration only ({string.Join(",", mouse)})");
            var usb = UsbSuspendTweak.Read(UsbSuspendTweak.Active());
            Check(usb.ac <= 1 && usb.dc <= 1, $"read USB selective suspend of the active power plan only (AC {usb.ac}, DC {usb.dc})");
            var gb = SysLabs.GameBar.Capture();
            Check(gb.StartsWith("key="), "read Game Bar guide-button setting only");
            var swn = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 50; i++) FastNap.Sleep(4); FastNap.Release();
            double nap = swn.Elapsed.TotalMilliseconds / 50;
            swn.Restart(); for (int i = 0; i < 20; i++) System.Threading.Thread.Sleep(8);
            double slow = swn.Elapsed.TotalMilliseconds / 20;
            Check(nap < 6.5, $"fast input poll waits {nap:0.0} ms per read (normal {slow:0.0} ms)");
            Cli.Out(ok ? "ALL PASS" : "SOME FAILED");
            return ok ? 0 : 1;
        }

        static void Help()
        {
            Cli.Out("GripOn " + Kit.Version + " — " + I18n.T("게임 컨트롤러로 PC 를 조작 — 마우스 · 키 · 매크로 · 볼륨 · Rewynd · TapDeck"));
            Cli.Out("");
            Cli.Out("  status                         " + I18n.T("연결된 컨트롤러 · 배터리"));
            Cli.Out("  pause / resume            " + I18n.T("컨트롤러로 PC 조작 멈추기 · 다시 하기"));
            Cli.Out("  update [--check]          " + I18n.T("새 버전 확인 · 설치"));
            Cli.Out("  bindings                       " + I18n.T("버튼 배치"));
            Cli.Out("  bind <" + I18n.T("버튼") + "> <" + I18n.T("동작") + ">          " + I18n.T("예: bind Y key:ctrl+z · bind X macro:인사 · bind RB renow:save"));
            Cli.Out("  run <" + I18n.T("동작") + ">                   " + I18n.T("동작을 지금 한 번 (예: run media:mute)"));
            Cli.Out("  macros                         " + I18n.T("매크로 목록"));
            Cli.Out("  profiles                       " + I18n.T("앱별 프로필 (기본 배치와 다른 버튼만)"));
            Cli.Out("  labs [restore]                 " + I18n.T("실험 기능 상태 · restore 는 모두 끄고 바꾼 Windows 설정을 원래대로"));
        }
    }
}
