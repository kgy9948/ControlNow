// 실험실: 기본으로 꺼져 있는 실험 기능. 설정 키 lab.<이름> 이 켜져 있을 때만 돈다 — 꺼져 있으면 아무것도 하지 않는다.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using NowKit;

namespace ControlNow
{
    public static class Labs
    {
        public const string Smooth = "smooth", Gesture = "gesture", ClickRumble = "clickRumble", Wrap = "wrap", FastPoll = "fastPoll";
        /// <summary>시스템을 건드리지 않는 실험 (시스템 튜닝은 SysLabs.All)</summary>
        public static readonly string[] Plain = { Smooth, Gesture, ClickRumble, Wrap, FastPoll };
        public const string Warning = "실험 기능은 불안정하거나 예고 없이 바뀌거나 빠질 수 있습니다. 문제가 생기면 끄세요.";
        public static bool On(string name) => Kit.GetBool("lab." + name, false);
        public static void Set(string name, bool on) => Kit.Set("lab." + name, on);

        // 🧪 스틱 튕기기: 방향마다 동작 (버튼과 같은 "종류:값")
        public static readonly string[] Dirs = { "up", "down", "left", "right" };
        public static string GestureDefault(string dir) => dir == "up" ? "system:taskview" : dir == "down" ? "system:desktop" : dir == "left" ? "key:alt+left" : "key:alt+right";
        public static string GestureAction(string dir) => Kit.Get("lab.gesture." + dir, GestureDefault(dir));
        public static void SetGestureAction(string dir, string a) => Kit.Set("lab.gesture." + dir, a);
    }

    /// <summary>🧪 빠른 입력 읽기: 짧게 정확히 쉬기. 고해상도 대기 타이머(Windows 10 1803+)를 쓰므로 시스템 전체 타이머는 바꾸지 않는다.
    /// 없으면 이 프로세스가 켜 있는 동안만 timeBeginPeriod(1) (끄거나 끝나면 Windows 가 되돌림)</summary>
    public static class FastNap
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWaitableTimerExW(IntPtr attr, string name, uint flags, uint access);
        [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr h, ref long due, int period, IntPtr fn, IntPtr arg, bool resume);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        const uint HIGH_RESOLUTION = 0x2, TIMER_ALL_ACCESS = 0x1F0003;
        [ThreadStatic] static IntPtr _timer;
        [ThreadStatic] static bool _tried, _period;

        public static void Sleep(int ms)
        {
            if (!_tried) { _tried = true; _timer = CreateWaitableTimerExW(IntPtr.Zero, null, HIGH_RESOLUTION, TIMER_ALL_ACCESS); }
            if (_timer != IntPtr.Zero)
            {
                long due = -ms * 10000L;   // 100 ns 단위, 음수 = 지금부터
                if (SetWaitableTimer(_timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false)) { WaitForSingleObject(_timer, (uint)ms + 50); return; }
            }
            if (!_period) _period = timeBeginPeriod(1) == 0;
            Thread.Sleep(ms);
        }

        public static void Release()
        {
            if (_period) { timeEndPeriod(1); _period = false; }
            if (_timer != IntPtr.Zero) { CloseHandle(_timer); _timer = IntPtr.Zero; _tried = false; }
        }
    }
}
