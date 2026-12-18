// 🧪 시스템 튜닝 실험: Windows 설정을 바꿔 컨트롤러 조작에 실제 이득을 주는 것들.
// 바꾸기 전 원래 값을 data\labs-system-backup.txt 에 적어 두고, 끄면(또는 '실험실 › 모두 되돌리기') 정확히 그 값으로 되돌린다.
// 백업은 설정 파일과 따로 두므로 설정을 지우거나 초기화해도 남고, 다음 실행 때 꺼진 실험의 백업은 자동으로 되돌린다.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using NowKit;

namespace ControlNow
{
    public abstract class SysTweak
    {
        public string Id, Name, Desc;      // Id = 실험실 키 (lab.<Id>), Name · Desc 는 한국어
        public string[] Changes, Risks;    // 경고 창: 무엇을 바꾸는지 (키 · 값), 생길 수 있는 문제
        public bool TypeConfirm;           // 위험이 더 큰 것: 문구를 입력해야 켜짐
        /// <summary>지금 값을 글로 (백업). 되돌릴 때 그대로 넘겨받는다</summary>
        public abstract string Capture();
        public abstract void Apply();
        public abstract void Restore(string backup);
        /// <summary>지금 이득 쪽 값인지 (표시 · 시험용)</summary>
        public abstract bool IsApplied();
    }

    /// <summary>레지스트리 값 몇 개를 정한 값으로. 원래 값이 없었으면 되돌릴 때 지우고, 키가 없었으면 (비어 있을 때) 키도 지운다</summary>
    public sealed class RegTweak : SysTweak
    {
        readonly RegistryKey _root; readonly string _path; readonly (string name, object value, RegistryValueKind kind)[] _set;
        public RegTweak(RegistryKey root, string path, params (string, object, RegistryValueKind)[] set) { _root = root; _path = path; _set = set; }

        public override string Capture()
        {
            var sb = new StringBuilder();
            using (var k = _root.OpenSubKey(_path))
            {
                sb.Append(k == null ? "key=absent" : "key=present");
                foreach (var (name, _, _) in _set)
                {
                    sb.Append('\n').Append(Esc(name)).Append('\t');
                    object v = k?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (v == null) { sb.Append("-"); continue; }
                    var kind = k.GetValueKind(name);
                    sb.Append(kind).Append('\t').Append(Esc(Encode(v, kind)));
                }
            }
            return sb.ToString();
        }

        public override void Apply()
        {
            using (var k = _root.CreateSubKey(_path)) foreach (var (name, value, kind) in _set) k.SetValue(name, value, kind);
        }

        public override void Restore(string backup)
        {
            var lines = backup.Split('\n');
            bool keyWasAbsent = lines[0] == "key=absent";
            using (var k = _root.OpenSubKey(_path, true))
            {
                if (k == null) return;   // 키가 통째로 사라짐 → 되돌릴 것이 없음
                foreach (var line in lines.Skip(1))
                {
                    var p = line.Split('\t');
                    string name = Unesc(p[0]);
                    if (p[1] == "-") { k.DeleteValue(name, false); continue; }
                    var kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), p[1]);
                    k.SetValue(name, Decode(Unesc(p[2]), kind), kind);
                }
                if (keyWasAbsent && k.ValueCount == 0 && k.SubKeyCount == 0) { k.Close(); _root.DeleteSubKey(_path, false); }
            }
        }

        public override bool IsApplied()
        {
            using (var k = _root.OpenSubKey(_path))
                return k != null && _set.All(s => Equals(Encode(k.GetValue(s.name), s.kind), Encode(s.value, s.kind)));
        }

        static string Encode(object v, RegistryValueKind kind)
        {
            if (v == null) return null;
            switch (kind)
            {
                case RegistryValueKind.DWord: return unchecked((uint)Convert.ToInt32(v)).ToString();
                case RegistryValueKind.QWord: return unchecked((ulong)Convert.ToInt64(v)).ToString();
                case RegistryValueKind.Binary: return Convert.ToBase64String((byte[])v);
                case RegistryValueKind.MultiString: return string.Join("\0", (string[])v);
                default: return Convert.ToString(v);
            }
        }
        static object Decode(string s, RegistryValueKind kind)
        {
            switch (kind)
            {
                case RegistryValueKind.DWord: return unchecked((int)uint.Parse(s));
                case RegistryValueKind.QWord: return unchecked((long)ulong.Parse(s));
                case RegistryValueKind.Binary: return Convert.FromBase64String(s);
                case RegistryValueKind.MultiString: return s.Length == 0 ? new string[0] : s.Split('\0');
                default: return s;
            }
        }
        static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n");
        static string Unesc(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
                char c = s[++i]; sb.Append(c == 't' ? '\t' : c == 'n' ? '\n' : c);
            }
            return sb.ToString();
        }
    }

    /// <summary>'포인터 정확도 높이기'(Windows 마우스 가속). SPI_SETMOUSE 로 바꿔 바로 적용되고 레지스트리(HKCU\Control Panel\Mouse)에도 저장된다</summary>
    public sealed class MouseAccelTweak : SysTweak
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint action, uint param, int[] v, uint winIni);
        const uint SPI_GETMOUSE = 0x0003, SPI_SETMOUSE = 0x0004, SPIF_UPDATEINIFILE = 0x1, SPIF_SENDCHANGE = 0x2;

        public static int[] Read()
        {
            var v = new int[3];
            if (!SystemParametersInfo(SPI_GETMOUSE, 0, v, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
            return v;   // { MouseThreshold1, MouseThreshold2, MouseSpeed }
        }
        static void Write(int[] v) { if (!SystemParametersInfo(SPI_SETMOUSE, 0, v, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE)) throw new Win32Exception(Marshal.GetLastWin32Error()); }

        public override string Capture() => string.Join(",", Read());
        public override void Apply() => Write(new[] { 0, 0, 0 });
        public override void Restore(string backup) => Write(backup.Split(',').Select(int.Parse).ToArray());
        public override bool IsApplied() => Read()[2] == 0;
    }

    /// <summary>전원 계획의 'USB 선택적 절전 모드'. 바꾼 전원 계획(GUID)을 백업에 적어 두고 그 계획에 되돌린다</summary>
    public sealed class UsbSuspendTweak : SysTweak
    {
        [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
        [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
        [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint v);
        [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint v);
        [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint v);
        [DllImport("powrprof.dll")] static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint v);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
        public static readonly Guid SubUsb = new Guid("2a737441-1930-4402-8d77-b2bebba308a3"), UsbSuspend = new Guid("48e6b7a6-50f5-4782-a5d4-53bb8f07e226");

        static void Ok(uint r) { if (r != 0) throw new Win32Exception((int)r); }
        public static Guid Active()
        {
            Ok(PowerGetActiveScheme(IntPtr.Zero, out var p));
            try { return (Guid)Marshal.PtrToStructure(p, typeof(Guid)); } finally { LocalFree(p); }
        }
        public static (uint ac, uint dc) Read(Guid scheme)
        {
            Guid sub = SubUsb, set = UsbSuspend;
            Ok(PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out var ac));
            Ok(PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out var dc));
            return (ac, dc);
        }
        static void Write(Guid scheme, uint ac, uint dc)
        {
            Guid sub = SubUsb, set = UsbSuspend;
            Ok(PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, ac));
            Ok(PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, dc));
            if (Active() == scheme) Ok(PowerSetActiveScheme(IntPtr.Zero, ref scheme));   // 지금 쓰는 계획이면 바로 적용
        }

        public override string Capture() { var g = Active(); var (ac, dc) = Read(g); return g.ToString("D") + "," + ac + "," + dc; }
        public override void Apply() => Write(Active(), 0, 0);
        public override void Restore(string backup)
        {
            var p = backup.Split(',');
            var g = new Guid(p[0]);
            try { Read(g); } catch (Win32Exception) { Kit.Log("USB 절전 되돌리기: 전원 계획 " + p[0] + " 이 없어져 건너뜀"); return; }
            Write(g, uint.Parse(p[1]), uint.Parse(p[2]));
        }
        public override bool IsApplied() { var (ac, dc) = Read(Active()); return ac == 0 && dc == 0; }
    }

    /// <summary>원래 값 백업 (data\labs-system-backup.txt: id \t base64)</summary>
    public static class SysBackup
    {
        static readonly object Lock = new object();
        static string FilePath => Path.Combine(Kit.DataDir, "labs-system-backup.txt");

        public static Dictionary<string, string> All()
        {
            var d = new Dictionary<string, string>();
            lock (Lock)
            {
                try
                {
                    if (!File.Exists(FilePath)) return d;
                    foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        if (line.StartsWith("#") || line.IndexOf('\t') < 0) continue;
                        var p = line.Split('\t');
                        try { d[p[0]] = Encoding.UTF8.GetString(Convert.FromBase64String(p[1])); } catch { }
                    }
                }
                catch (Exception ex) { Kit.Log("실험실 백업 읽기 실패: " + ex.Message); }
            }
            return d;
        }
        public static string Get(string id) => All().TryGetValue(id, out var v) ? v : null;
        public static void Put(string id, string data) { var d = All(); d[id] = data; Save(d); }
        public static void Remove(string id) { var d = All(); if (d.Remove(id)) Save(d); }

        static void Save(Dictionary<string, string> d)
        {
            lock (Lock)
            {
                if (d.Count == 0) { if (File.Exists(FilePath)) File.Delete(FilePath); return; }
                var sb = new StringBuilder("# ControlNow 실험실이 바꾼 Windows 설정의 원래 값. 지우지 마세요 — 'ControlNow › 설정 › 실험실 › 모두 되돌리기' 또는 'controlnow labs restore' 로 되돌립니다.\r\n");
                foreach (var kv in d) sb.Append(kv.Key).Append('\t').Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(kv.Value))).Append("\r\n");
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
            }
        }
    }

    public static class SysLabs
    {
        public static readonly SysTweak GameBar = new RegTweak(Registry.CurrentUser, @"Software\Microsoft\GameBar", ("UseNexusForGameBarEnabled", 0, RegistryValueKind.DWord))
        {
            Id = "sysGameBar", Name = "가이드 버튼이 Xbox Game Bar 를 열지 않게",
            Desc = "가이드(Xbox) 버튼을 ControlNow 켜기 · 끄기나 다른 동작에 쓸 때 Game Bar 가 같이 열리지 않게 Windows 설정을 바꿉니다.",
            Changes = new[] { @"HKCU\Software\Microsoft\GameBar › UseNexusForGameBarEnabled = 0 (DWORD)" },
            Risks = new[] { "컨트롤러 가이드 버튼으로 Xbox Game Bar 가 열리지 않습니다 (Win + G 는 그대로).", "Game Bar 가 이미 떠 있으면 다시 로그인한 뒤 적용될 수 있습니다." },
        };
        public static readonly SysTweak MouseAccel = new MouseAccelTweak
        {
            Id = "sysMouseAccel", Name = "Windows 포인터 가속 끄기",
            Desc = "Windows 의 '포인터 정확도 높이기'가 ControlNow 의 가속 곡선 위에 한 번 더 걸리지 않게 꺼서, 스틱을 기울인 만큼 커서가 일정하게 움직입니다.",
            Changes = new[] { @"HKCU\Control Panel\Mouse › MouseSpeed = 0, MouseThreshold1 = 0, MouseThreshold2 = 0", "SystemParametersInfo(SPI_SETMOUSE)" },
            Risks = new[] { "실제 마우스에도 적용되어, 마우스 커서 느낌이 달라집니다 (빠르게 움직여도 덜 멀리 감).", "마우스 설정 앱의 '포인터 정확도 높이기'가 꺼진 것으로 보입니다." },
        };
        public static readonly SysTweak UsbSuspend = new UsbSuspendTweak
        {
            Id = "sysUsbSuspend", Name = "USB 선택적 절전 끄기",
            Desc = "한동안 쓰지 않은 USB 컨트롤러 · 무선 수신기를 Windows 가 절전시켜 끊기거나 첫 입력이 늦는 것을 막습니다 (지금 쓰는 전원 계획).",
            Changes = new[] { "현재 전원 계획 › USB 설정 › USB 선택적 절전 모드 설정 = 사용 안 함 (전원 연결 · 배터리 모두)", "powercfg SUB 2a737441-1930-4402-8d77-b2bebba308a3 / 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 = 0" },
            Risks = new[] { "노트북은 배터리를 조금 더 씁니다 (USB 장치가 잠들지 않음).", "다른 전원 계획으로 바꾸면 그 계획에는 적용되지 않습니다.", "회사 · 학교 PC 는 전원 정책 때문에 막히거나 관리자 권한이 필요할 수 있습니다." },
            TypeConfirm = true,
        };
        public static readonly SysTweak[] All = { GameBar, MouseAccel, UsbSuspend };

        public static bool Changed(SysTweak t) => SysBackup.Get(t.Id) != null;

        /// <summary>원래 값을 먼저 백업하고 바꿈. 실패하면 바로 되돌리고 오류 글을 돌려줌</summary>
        public static string Enable(SysTweak t)
        {
            try
            {
                if (SysBackup.Get(t.Id) == null) SysBackup.Put(t.Id, t.Capture());   // 이미 백업이 있으면 그것이 진짜 원래 값
                t.Apply();
                Labs.Set(t.Id, true);
                Kit.Log("실험실: " + t.Id + " 켬 (원래 값 백업됨)");
                return null;
            }
            catch (Exception ex)
            {
                var b = SysBackup.Get(t.Id);
                try { if (b != null) t.Restore(b); SysBackup.Remove(t.Id); } catch (Exception ex2) { Kit.Log("실험실: " + t.Id + " 되돌리기 실패: " + ex2.Message); }
                Kit.Log("실험실: " + t.Id + " 켜기 실패: " + ex.Message);
                return ex.Message;
            }
        }

        /// <summary>백업한 값으로 정확히 되돌리고 백업을 지움. 실패하면 백업을 남겨 두고 오류 글을 돌려줌</summary>
        public static string Disable(SysTweak t)
        {
            var b = SysBackup.Get(t.Id);
            if (b != null)
            {
                try { t.Restore(b); }
                catch (Exception ex) { Kit.Log("실험실: " + t.Id + " 되돌리기 실패: " + ex.Message); return ex.Message; }
                SysBackup.Remove(t.Id);
                Kit.Log("실험실: " + t.Id + " 끔 (원래 값으로 되돌림)");
            }
            Labs.Set(t.Id, false);
            return null;
        }

        /// <summary>'모두 되돌리기': 시스템 값을 원래대로, 모든 실험 기능 끔. 실패한 것의 오류 목록</summary>
        public static List<string> RestoreAll()
        {
            var errs = new List<string>();
            foreach (var t in All) { var e = Disable(t); if (e != null) errs.Add(I18n.T(t.Name) + ": " + e); }
            foreach (var k in Labs.Plain) Labs.Set(k, false);
            return errs;
        }

        /// <summary>시작할 때: 꺼진 실험의 백업이 남아 있으면 (설정 초기화 · 중간에 꺼짐) 되돌리고, 켜져 있는데 백업이 없으면 끔</summary>
        public static void Reconcile()
        {
            foreach (var t in All)
            {
                bool on = Labs.On(t.Id), has = Changed(t);
                if (has && !on) Disable(t);
                else if (on && !has) Labs.Set(t.Id, false);
            }
        }
    }
}
