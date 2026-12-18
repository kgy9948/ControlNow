// 실험실: 기본으로 꺼져 있는 실험 기능. 설정 키 lab.<이름> 이 켜져 있을 때만 돈다 — 꺼져 있으면 아무것도 하지 않는다.
using NowKit;

namespace ControlNow
{
    public static class Labs
    {
        public const string Smooth = "smooth", Gesture = "gesture", ClickRumble = "clickRumble", Wrap = "wrap";
        public const string Warning = "실험 기능은 불안정하거나 예고 없이 바뀌거나 빠질 수 있습니다. 문제가 생기면 끄세요.";
        public static bool On(string name) => Kit.GetBool("lab." + name, false);
        public static void Set(string name, bool on) => Kit.Set("lab." + name, on);

        // 🧪 스틱 튕기기: 방향마다 동작 (버튼과 같은 "종류:값")
        public static readonly string[] Dirs = { "up", "down", "left", "right" };
        public static string GestureDefault(string dir) => dir == "up" ? "system:taskview" : dir == "down" ? "system:desktop" : dir == "left" ? "key:alt+left" : "key:alt+right";
        public static string GestureAction(string dir) => Kit.Get("lab.gesture." + dir, GestureDefault(dir));
        public static void SetGestureAction(string dir, string a) => Kit.Set("lab.gesture." + dir, a);
    }
}
