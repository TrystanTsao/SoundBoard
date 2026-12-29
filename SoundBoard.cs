using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using NAudio.Wave;

namespace SoundBoardApp
{
    // ==================== 语言 ====================
    internal static class Lang
    {
        public static bool En = false;

        public static string T(string cn, string en)
        {
            return En ? en : cn;
        }

        // 启动时先从配置文件读出语言，界面构建前就要确定
        public static bool ReadFrom(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (line != null && line.StartsWith("LG\t"))
                        return line.Substring(3).Trim() == "en";
                }
            }
            catch { }
            return false;
        }
    }

    // ==================== 配色 ====================
    internal static class Palette
    {
        public static readonly Color Window     = Color.FromArgb(23, 23, 27);
        public static readonly Color HeaderBg   = Color.FromArgb(34, 34, 40);
        public static readonly Color Sidebar    = Color.FromArgb(27, 27, 32);
        public static readonly Color SidebarSel = Color.FromArgb(41, 41, 50);
        public static readonly Color ListBg     = Color.FromArgb(20, 20, 24);
        public static readonly Color RowAlt     = Color.FromArgb(23, 23, 28);
        public static readonly Color RowHover   = Color.FromArgb(32, 32, 39);
        public static readonly Color Sel        = Color.FromArgb(33, 62, 94);
        public static readonly Color Playing    = Color.FromArgb(24, 68, 48);
        public static readonly Color Text       = Color.FromArgb(228, 228, 234);
        public static readonly Color Dim        = Color.FromArgb(138, 138, 150);
        public static readonly Color Faint      = Color.FromArgb(94, 94, 106);
        public static readonly Color Accent     = Color.FromArgb(78, 156, 255);
        public static readonly Color Border     = Color.FromArgb(45, 45, 54);
        public static readonly Color InputBg    = Color.FromArgb(30, 30, 36);
        public static readonly Color BadgeBg    = Color.FromArgb(42, 42, 50);
        public static readonly Color PlayText   = Color.FromArgb(110, 231, 168);
        public static readonly Color StatusBg   = Color.FromArgb(30, 30, 36);
        public static readonly Color BtnHover   = Color.FromArgb(52, 52, 62);
        public static readonly Color BtnDown    = Color.FromArgb(66, 66, 78);
        public static readonly Color AccentDim  = Color.FromArgb(38, 66, 102);
        // 音效条目统一的中性底色（热栏按钮与轮盘扇区共用）
        public static readonly Color Slot       = Color.FromArgb(48, 48, 58);

        public static readonly Color[] Tags = new Color[]
        {
            Color.FromArgb(46, 125, 91),
            Color.FromArgb(168, 60, 70),
            Color.FromArgb(47, 111, 168),
            Color.FromArgb(170, 120, 46),
            Color.FromArgb(106, 84, 156),
            Color.FromArgb(36, 134, 136),
            Color.FromArgb(146, 82, 58),
            Color.FromArgb(72, 108, 66)
        };
    }

    internal static class Gfx
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0)
            {
                p.AddRectangle(r);
                return p;
            }
            int d = radius * 2;
            if (r.Width < d) d = r.Width;
            if (r.Height < d) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPath(b, p);
            }
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color c, float w)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c, w))
            {
                g.DrawPath(pen, p);
            }
        }

        public static Color Lighten(Color c, int amount)
        {
            int r = c.R + amount;
            int gg = c.G + amount;
            int b = c.B + amount;
            if (r > 255) r = 255;
            if (gg > 255) gg = 255;
            if (b > 255) b = 255;
            return Color.FromArgb(c.A, r, gg, b);
        }
    }

    // ==================== 数据 ====================
    internal class SoundItem
    {
        public int Id;
        public string Name;
        public string FilePath;
        public string Group;
        public int Mods;
        public int Vk;
        public int Seconds = -1;
        public int LimitSeconds = 0;   // 0 = 完整播放
        public int WheelSlot = -1;     // 轮盘位置：-1 自动 / -2 不进轮盘 / >=0 指定格
    }

    internal static class DurationReader
    {
        public static int Read(string file)
        {
            try
            {
                using (AudioFileReader r = new AudioFileReader(file))
                {
                    return (int)Math.Round(r.TotalTime.TotalSeconds);
                }
            }
            catch { }
            try
            {
                using (Mp3FileReader r = new Mp3FileReader(file))
                {
                    return (int)Math.Round(r.TotalTime.TotalSeconds);
                }
            }
            catch { }
            return -1;
        }

        public static string Format(int seconds)
        {
            if (seconds < 0) return "--:--";
            return (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }
    }

    // ==================== 手柄（XInput） ====================
    // 直接用系统的 xinput1_4 / xinput1_3 / xinput9_1_0，动态加载，没手柄或没这个 DLL 也不影响启动
    internal static class XInput
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Gamepad
        {
            public ushort Buttons;
            public byte LeftTrigger;
            public byte RightTrigger;
            public short LX;
            public short LY;
            public short RX;
            public short RY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct State
        {
            public uint Packet;
            public Gamepad Pad;
        }

        private delegate int GetStateDelegate(int index, ref State state);
        private static GetStateDelegate getState;

        static XInput()
        {
            string[] names = new string[] { "xinput1_4.dll", "xinput1_3.dll", "xinput9_1_0.dll" };
            for (int i = 0; i < names.Length; i++)
            {
                IntPtr lib = LoadLibrary(names[i]);
                if (lib == IntPtr.Zero) continue;
                IntPtr fn = GetProcAddress(lib, "XInputGetState");
                if (fn == IntPtr.Zero) continue;
                try
                {
                    getState = (GetStateDelegate)Marshal.GetDelegateForFunctionPointer(fn, typeof(GetStateDelegate));
                    break;
                }
                catch { }
            }
        }

        // 返回 false 表示这个号位没有接手柄
        public static bool GetPad(int index, out Gamepad pad)
        {
            pad = new Gamepad();
            if (getState == null) return false;
            State s = new State();
            int r;
            try { r = getState(index, ref s); }
            catch { return false; }
            if (r != 0) return false;
            pad = s.Pad;
            return true;
        }

        public static bool AnyConnected()
        {
            Gamepad g;
            for (int i = 0; i < 4; i++)
                if (GetPad(i, out g)) return true;
            return false;
        }

        // ---- 手柄按键位（低 16 位是 XInput 的 wButtons，高位两个是扳机伪位）----
        public const int B_DPAD_UP = 0x0001;
        public const int B_DPAD_DOWN = 0x0002;
        public const int B_DPAD_LEFT = 0x0004;
        public const int B_DPAD_RIGHT = 0x0008;
        public const int B_START = 0x0010;
        public const int B_BACK = 0x0020;
        public const int B_LTHUMB = 0x0040;
        public const int B_RTHUMB = 0x0080;
        public const int B_LB = 0x0100;
        public const int B_RB = 0x0200;
        public const int B_A = 0x1000;
        public const int B_B = 0x2000;
        public const int B_X = 0x4000;
        public const int B_Y = 0x8000;
        public const int B_LT = 0x00010000;
        public const int B_RT = 0x00020000;

        private static readonly int[] CaptureOrderList = new int[]
        {
            B_A, B_B, B_X, B_Y, B_LB, B_RB, B_LT, B_RT,
            B_START, B_BACK, B_LTHUMB, B_RTHUMB,
            B_DPAD_UP, B_DPAD_DOWN, B_DPAD_LEFT, B_DPAD_RIGHT
        };

        public static bool IsDown(Gamepad p, int mask)
        {
            if (mask == 0) return false;
            int b = mask & 0xFFFF;
            if (b != 0 && (p.Buttons & b) != 0) return true;
            if ((mask & B_LT) != 0 && p.LeftTrigger > 60) return true;
            if ((mask & B_RT) != 0 && p.RightTrigger > 60) return true;
            return false;
        }

        // 当前按下的位（多个同时按取第一个），没按返回 0
        public static int FirstDown(Gamepad p)
        {
            for (int i = 0; i < CaptureOrderList.Length; i++)
                if (IsDown(p, CaptureOrderList[i])) return CaptureOrderList[i];
            return 0;
        }

        public static string ButtonName(int mask)
        {
            if (mask == 0) return Lang.T("未设置", "Not set");
            if (mask == B_A) return "A";
            if (mask == B_B) return "B";
            if (mask == B_X) return "X";
            if (mask == B_Y) return "Y";
            if (mask == B_LB) return "LB";
            if (mask == B_RB) return "RB";
            if (mask == B_LT) return "LT";
            if (mask == B_RT) return "RT";
            if (mask == B_START) return "Start";
            if (mask == B_BACK) return "Back";
            if (mask == B_LTHUMB) return "L3";
            if (mask == B_RTHUMB) return "R3";
            if (mask == B_DPAD_UP) return Lang.T("十字键 ↑", "D-pad Up");
            if (mask == B_DPAD_DOWN) return Lang.T("十字键 ↓", "D-pad Down");
            if (mask == B_DPAD_LEFT) return Lang.T("十字键 ←", "D-pad Left");
            if (mask == B_DPAD_RIGHT) return Lang.T("十字键 →", "D-pad Right");
            return Lang.T("未设置", "Not set");
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string name);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr lib, string name);
    }

    internal static class HotkeyUtil
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        // 中文输入法激活时，字母/数字键会先被输入法处理，
        // WinForms 只能拿到 VK_PROCESSKEY(229)，拿不到真实键码。
        // 遇到 229 就按「当前真正按住的物理键」反查回来，避免把 229 当成要用的键。
        public static int RealVk(int reported)
        {
            if (reported != 229) return reported;
            int i;
            for (i = 65; i <= 90; i++) if ((GetAsyncKeyState(i) & 0x8000) != 0) return i;      // A-Z
            for (i = 48; i <= 57; i++) if ((GetAsyncKeyState(i) & 0x8000) != 0) return i;      // 0-9
            for (i = 186; i <= 192; i++) if ((GetAsyncKeyState(i) & 0x8000) != 0) return i;    // ; = , - . /
            for (i = 219; i <= 222; i++) if ((GetAsyncKeyState(i) & 0x8000) != 0) return i;    // [ \ ] '
            for (i = 96; i <= 105; i++) if ((GetAsyncKeyState(i) & 0x8000) != 0) return i;     // 小键盘 0-9
            return 0;
        }

        // 左右修饰键统一成通用虚拟键码，方便比较与显示
        public static int NormVk(int vk)
        {
            if (vk == 164 || vk == 165) return 18;  // 左右 Alt → VK_MENU
            if (vk == 162 || vk == 163) return 17;  // 左右 Ctrl
            if (vk == 160 || vk == 161) return 16;  // 左右 Shift
            if (vk == 92) return 91;                // 右 Win → 左 Win
            return vk;
        }

        public static string Format(int mods, int vk)
        {
            if (vk == 0) return "";
            StringBuilder sb = new StringBuilder();
            if ((mods & 2) != 0) sb.Append("Ctrl+");
            if ((mods & 1) != 0) sb.Append("Alt+");
            if ((mods & 4) != 0) sb.Append("Shift+");
            if ((mods & 8) != 0) sb.Append("Win+");
            sb.Append(KeyName(vk));
            return sb.ToString();
        }

        public static string KeyName(int vk)
        {
            vk = NormVk(vk);
            if (vk >= 112 && vk <= 123) return "F" + (vk - 111);
            if (vk == 18) return "Alt";
            if (vk == 17) return "Ctrl";
            if (vk == 16) return "Shift";
            if (vk == 91) return "Win";
            if (vk == 20) return "CapsLock";
            if (vk >= 96 && vk <= 105) return "Num " + (vk - 96);
            if (vk >= 48 && vk <= 57) return ((char)vk).ToString();
            if (vk >= 65 && vk <= 90) return ((char)vk).ToString();
            Keys k = (Keys)vk;
            if (k == Keys.Space) return Lang.T("空格", "Space");
            if (k == Keys.Return) return "Enter";
            if (k == Keys.Back) return "Backspace";
            if (k == Keys.Escape) return "Esc";
            if (k == Keys.Oemtilde) return "`";
            if (k == Keys.OemMinus) return "-";
            if (k == Keys.Oemplus) return "=";
            if (k == Keys.OemOpenBrackets) return "[";
            if (k == Keys.OemCloseBrackets) return "]";
            if (k == Keys.OemPipe) return "\\";
            if (k == Keys.OemSemicolon) return ";";
            if (k == Keys.OemQuotes) return "'";
            if (k == Keys.Oemcomma) return ",";
            if (k == Keys.OemPeriod) return ".";
            if (k == Keys.OemQuestion) return "/";
            if (k == Keys.Up) return "↑";
            if (k == Keys.Down) return "↓";
            if (k == Keys.Left) return "←";
            if (k == Keys.Right) return "→";
            return k.ToString();
        }
    }

    // ==================== 音频引擎 ====================
    internal class Voice
    {
        public int Id;
        public string FilePath;
        public WaveStream Stream;
        public WaveOutEvent Out;
        public bool NativeVolume;
        public VolumeWaveProvider16 Wrapper;
        public int LimitSeconds = 0;
        public DateTime StartedAt = DateTime.Now;

        public void SetVolume(int percent)
        {
            float v = percent / 100f;
            if (NativeVolume && Stream != null)
            {
                AudioFileReader afr = Stream as AudioFileReader;
                if (afr != null) afr.Volume = v;
            }
            else if (Wrapper != null)
            {
                Wrapper.Volume = v;
            }
        }

        public void ResetPosition()
        {
            if (Stream == null) return;
            try { Stream.Position = 0; }
            catch { }
        }

        public void DisposeVoice()
        {
            try
            {
                if (Out != null)
                {
                    Out.Stop();
                    Out.Dispose();
                }
            }
            catch { }
            try { if (Stream != null) Stream.Dispose(); }
            catch { }
            Out = null;
            Stream = null;
            Wrapper = null;
        }
    }

    internal static class AudioEngine
    {
        private static Dictionary<int, Voice> voices = new Dictionary<int, Voice>();
        private static int volumePercent = 80;

        public static int Volume
        {
            get { return volumePercent; }
            set
            {
                if (value < 0) value = 0;
                if (value > 100) value = 100;
                volumePercent = value;
                foreach (Voice v in voices.Values) v.SetVolume(volumePercent);
            }
        }

        private static Voice CreateVoice(int id, string file)
        {
            WaveStream stream = null;
            bool native = false;
            try
            {
                stream = new AudioFileReader(file);
                native = true;
            }
            catch
            {
                try { stream = new MediaFoundationReader(file); }
                catch { return null; }
            }

            try
            {
                WaveOutEvent outDev = new WaveOutEvent();
                outDev.DesiredLatency = 90;
                outDev.NumberOfBuffers = 3;

                Voice v = new Voice();
                v.Id = id;
                v.FilePath = file;
                v.Stream = stream;
                v.Out = outDev;
                v.NativeVolume = native;

                if (native)
                {
                    outDev.Init(stream);
                }
                else
                {
                    VolumeWaveProvider16 wrap = new VolumeWaveProvider16(stream);
                    wrap.Volume = volumePercent / 100f;
                    v.Wrapper = wrap;
                    outDev.Init(wrap);
                }
                v.SetVolume(volumePercent);
                return v;
            }
            catch
            {
                try { stream.Dispose(); }
                catch { }
                return null;
            }
        }

        public static bool Play(int id, string file, int limitSeconds)
        {
            Voice v = null;
            voices.TryGetValue(id, out v);

            if (v == null || !string.Equals(v.FilePath, file, StringComparison.OrdinalIgnoreCase))
            {
                if (v != null)
                {
                    v.DisposeVoice();
                    voices.Remove(id);
                }
                v = CreateVoice(id, file);
                if (v == null) return false;
                voices[id] = v;
            }

            try
            {
                if (v.Out.PlaybackState != PlaybackState.Stopped) v.Out.Stop();
                v.LimitSeconds = limitSeconds;
                v.StartedAt = DateTime.Now;
                v.ResetPosition();
                v.Out.Play();
                return true;
            }
            catch
            {
                try { v.DisposeVoice(); }
                catch { }
                voices.Remove(id);
                v = CreateVoice(id, file);
                if (v == null) return false;
                voices[id] = v;
                try
                {
                    v.LimitSeconds = limitSeconds;
                    v.StartedAt = DateTime.Now;
                    v.ResetPosition();
                    v.Out.Play();
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        // 到达设定的播放时长就停掉这一段
        public static void CheckLimits()
        {
            DateTime now = DateTime.Now;
            foreach (Voice v in voices.Values)
            {
                if (v == null || v.Out == null) continue;
                if (v.LimitSeconds <= 0) continue;
                try
                {
                    if (v.Out.PlaybackState != PlaybackState.Playing) continue;
                    if ((now - v.StartedAt).TotalSeconds >= v.LimitSeconds)
                    {
                        v.Out.Stop();
                        v.ResetPosition();
                    }
                }
                catch { }
            }
        }

        public static bool IsPlaying(int id)
        {
            Voice v = null;
            if (!voices.TryGetValue(id, out v)) return false;
            if (v == null || v.Out == null) return false;
            try { return v.Out.PlaybackState == PlaybackState.Playing; }
            catch { return false; }
        }

        public static bool AnyPlaying()
        {
            foreach (Voice v in voices.Values)
            {
                try
                {
                    if (v.Out != null && v.Out.PlaybackState == PlaybackState.Playing) return true;
                }
                catch { }
            }
            return false;
        }

        // 只停掉某一个音效，其它正在播放的不受影响
        public static void Stop(int id)
        {
            Voice v = null;
            if (!voices.TryGetValue(id, out v)) return;
            if (v == null || v.Out == null) return;
            try
            {
                v.Out.Stop();
                v.ResetPosition();
            }
            catch { }
        }

        public static void StopAll()
        {
            foreach (Voice v in voices.Values)
            {
                try
                {
                    v.Out.Stop();
                    v.ResetPosition();
                }
                catch { }
            }
        }

        public static void Close(int id)
        {
            Voice v = null;
            if (voices.TryGetValue(id, out v))
            {
                v.DisposeVoice();
                voices.Remove(id);
            }
        }

        public static void CloseAll()
        {
            foreach (Voice v in voices.Values) v.DisposeVoice();
            voices.Clear();
        }
    }

    // ==================== 图标按钮 ====================
    internal enum IconKind { Play, Stop, Add, Keyboard, Remove, Pin, Power, Tray, Gear, Search, Wheel }

    internal class IconButton : Control
    {
        public IconKind Kind = IconKind.Play;
        public bool Toggled = false;
        public bool AlwaysShowBack = false;
        public string Caption = "";
        private bool hover = false;
        private bool down = false;

        public IconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.HeaderBg;
            Font = new Font("Microsoft YaHei UI", 9F);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Palette.HeaderBg);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg;
            if (Toggled) bg = Palette.AccentDim;
            else if (down) bg = Palette.BtnDown;
            else if (hover) bg = Palette.BtnHover;
            else if (AlwaysShowBack) bg = Color.FromArgb(43, 43, 52);
            else bg = Palette.HeaderBg;

            Gfx.FillRound(g, r, 6, bg);
            if (Toggled) Gfx.StrokeRound(g, r, 6, Palette.Accent, 1f);
            else if (hover || AlwaysShowBack) Gfx.StrokeRound(g, r, 6, Color.FromArgb(60, 60, 72), 1f);

            Color fg = Toggled ? Color.FromArgb(150, 200, 255) : Palette.Text;
            if (!Enabled) fg = Palette.Faint;

            int iconCx;
            if (Caption.Length > 0)
            {
                int textW = TextRenderer.MeasureText(g, Caption, Font).Width;
                int totalW = 16 + 6 + textW;
                iconCx = (Width - totalW) / 2 + 8;
            }
            else
            {
                iconCx = Width / 2;
            }
            int cy = Height / 2;
            DrawIcon(g, Kind, iconCx, cy, fg);

            if (Caption.Length > 0)
            {
                Rectangle tr = new Rectangle(iconCx + 14, 0, Width - iconCx - 14, Height);
                TextRenderer.DrawText(g, Caption, Font, tr, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
        }

        private void DrawIcon(Graphics g, IconKind kind, int cx, int cy, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(c, 1.6f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                switch (kind)
                {
                    case IconKind.Play:
                        {
                            Point[] pts = new Point[] {
                                new Point(cx - 4, cy - 6), new Point(cx + 6, cy), new Point(cx - 4, cy + 6) };
                            g.FillPolygon(b, pts);
                        }
                        break;
                    case IconKind.Stop:
                        g.FillRectangle(b, cx - 5, cy - 5, 10, 10);
                        break;
                    case IconKind.Add:
                        g.DrawLine(p, cx - 6, cy, cx + 6, cy);
                        g.DrawLine(p, cx, cy - 6, cx, cy + 6);
                        break;
                    case IconKind.Remove:
                        g.DrawLine(p, cx - 5, cy - 5, cx + 5, cy + 5);
                        g.DrawLine(p, cx + 5, cy - 5, cx - 5, cy + 5);
                        break;
                    case IconKind.Keyboard:
                        {
                            Rectangle kb = new Rectangle(cx - 8, cy - 5, 16, 10);
                            using (GraphicsPath path = Gfx.Round(kb, 2)) g.DrawPath(p, path);
                            g.FillRectangle(b, cx - 4, cy - 1, 8, 2);
                        }
                        break;
                    case IconKind.Pin:
                        g.DrawLine(p, cx - 5, cy + 7, cx + 5, cy + 7);
                        g.DrawLine(p, cx, cy + 6, cx, cy - 2);
                        g.FillPolygon(b, new Point[] {
                            new Point(cx - 4, cy - 2), new Point(cx + 4, cy - 2), new Point(cx, cy - 8) });
                        break;
                    case IconKind.Power:
                        {
                            Rectangle pr = new Rectangle(cx - 7, cy - 6, 14, 14);
                            g.DrawArc(p, pr, -55, 290);
                            g.DrawLine(p, cx, cy - 8, cx, cy - 1);
                        }
                        break;
                    case IconKind.Tray:
                        {
                            Rectangle tr = new Rectangle(cx - 7, cy - 8, 14, 10);
                            g.DrawRectangle(p, tr);
                            g.DrawLine(p, cx, cy + 4, cx, cy + 7);
                        }
                        break;
                    case IconKind.Gear:
                        {
                            Rectangle cr = new Rectangle(cx - 5, cy - 5, 10, 10);
                            using (GraphicsPath path = Gfx.Round(cr, 5)) g.DrawPath(p, path);
                            for (int i = 0; i < 4; i++)
                            {
                                double ang = i * Math.PI / 2;
                                int x1 = cx + (int)(Math.Cos(ang) * 7);
                                int y1 = cy + (int)(Math.Sin(ang) * 7);
                                int x2 = cx + (int)(Math.Cos(ang) * 9);
                                int y2 = cy + (int)(Math.Sin(ang) * 9);
                                g.DrawLine(p, x1, y1, x2, y2);
                            }
                        }
                        break;
                    case IconKind.Search:
                        {
                            Rectangle cr = new Rectangle(cx - 7, cy - 7, 10, 10);
                            using (GraphicsPath path = Gfx.Round(cr, 5)) g.DrawPath(p, path);
                            g.DrawLine(p, cx + 2, cy + 2, cx + 7, cy + 7);
                        }
                        break;
                    case IconKind.Wheel:
                        {
                            Rectangle wr = new Rectangle(cx - 8, cy - 8, 16, 16);
                            using (GraphicsPath path = Gfx.Round(wr, 8)) g.DrawPath(p, path);
                            g.FillEllipse(b, cx - 2, cy - 2, 4, 4);
                            g.DrawLine(p, cx, cy - 7, cx, cy - 3);
                        }
                        break;
                }
            }
        }
    }

    // ==================== 深色标题栏 ====================
    internal static class DarkTitle
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static void Apply(IntPtr handle)
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(handle, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(handle, 19, ref dark, 4);
            }
            catch { }
        }
    }

    // ==================== 深色右键菜单 ====================
    internal class DarkMenuTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(34, 34, 40); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(34, 34, 40); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(34, 34, 40); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(34, 34, 40); } }
        public override Color MenuBorder { get { return Color.FromArgb(62, 62, 74); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(54, 54, 64); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(54, 54, 64); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(54, 54, 64); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(54, 54, 64); } }
        public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(46, 46, 54); } }
        public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(46, 46, 54); } }
        public override Color SeparatorDark { get { return Color.FromArgb(58, 58, 68); } }
        public override Color SeparatorLight { get { return Color.FromArgb(58, 58, 68); } }
        public override Color CheckBackground { get { return Color.FromArgb(54, 54, 64); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(62, 62, 74); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(62, 62, 74); } }
    }

    internal static class DarkMenu
    {
        public static void Apply(ContextMenuStrip menu)
        {
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuTable());
            menu.BackColor = Color.FromArgb(34, 34, 40);
            menu.ForeColor = Palette.Text;
            menu.ShowImageMargin = false;
            menu.Font = new Font("Microsoft YaHei UI", 9F);
            ApplyItems(menu.Items);
        }

        private static void ApplyItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem i in items)
            {
                i.ForeColor = Palette.Text;
                ToolStripMenuItem mi = i as ToolStripMenuItem;
                if (mi != null && mi.DropDownItems.Count > 0)
                {
                    mi.DropDown.BackColor = Color.FromArgb(34, 34, 40);
                    ApplyItems(mi.DropDownItems);
                }
            }
        }
    }

    // ==================== 分组侧栏 ====================
    internal class GroupSidebar : Control
    {
        private List<string> groups = new List<string>();
        private Dictionary<string, int> counts = new Dictionary<string, int>();
        private string current = "";
        private int hover = -2;
        private const int TitleH = 32;
        private const int ItemH = 44;
        private const int NewH = 40;

        public event Action<string> GroupClicked;
        public event Action NewGroupClicked;
        public event Action<string> RenameRequested;
        public event Action<string> DeleteRequested;

        public GroupSidebar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Sidebar;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            Cursor = Cursors.Hand;
        }

        public void SetData(List<string> gs, string cur, Dictionary<string, int> cnt)
        {
            groups = new List<string>(gs);
            current = cur;
            counts = cnt;
            Invalidate();
        }

        private int ItemTop(int index) { return TitleH + index * ItemH; }

        private int NewTop { get { return Height - NewH; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Palette.Sidebar);

            using (Pen p = new Pen(Palette.Border))
                g.DrawLine(p, Width - 1, 0, Width - 1, Height);

            TextRenderer.DrawText(g, Lang.T("分组", "Groups"), new Font("Microsoft YaHei UI", 8F),
                new Rectangle(16, 0, Width - 24, TitleH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

            using (Pen p = new Pen(Palette.Border))
                g.DrawLine(p, 12, TitleH - 8, Width - 12, TitleH - 8);

            for (int i = 0; i < groups.Count; i++)
            {
                int top = ItemTop(i);
                if (top > Height - NewH) break;
                string name = groups[i];
                bool sel = string.Equals(name, current, StringComparison.OrdinalIgnoreCase);
                Rectangle row = new Rectangle(0, top, Width - 1, ItemH);

                if (sel)
                {
                    using (SolidBrush b = new SolidBrush(Palette.SidebarSel)) g.FillRectangle(b, row);
                    using (SolidBrush b = new SolidBrush(Palette.Accent)) g.FillRectangle(b, 0, top + 6, 3, ItemH - 12);
                }
                else if (hover == i)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(35, 35, 42))) g.FillRectangle(b, row);
                }

                Color tag = Palette.Tags[i % Palette.Tags.Length];
                Gfx.FillRound(g, new Rectangle(13, top + ItemH / 2 - 10, 5, 20), 2, sel ? Gfx.Lighten(tag, 18) : Gfx.Lighten(tag, -34));

                int cnt = 0;
                counts.TryGetValue(name, out cnt);
                Rectangle tr = new Rectangle(28, top, Width - 60, ItemH);
                TextRenderer.DrawText(g, name, Font, tr, sel ? Palette.Text : Color.FromArgb(196, 196, 206),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, cnt.ToString(), new Font("Consolas", 8.5F),
                    new Rectangle(Width - 34, top, 20, ItemH), sel ? Palette.Accent : Palette.Faint,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            }

            // 底部新建按钮
            Rectangle nb = new Rectangle(0, NewTop, Width - 1, NewH);
            if (hover == -1)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(35, 35, 42))) g.FillRectangle(b, nb);
            }
            using (Pen p = new Pen(Palette.Border))
                g.DrawLine(p, 12, NewTop, Width - 12, NewTop);

            using (SolidBrush b = new SolidBrush(Palette.Dim))
            using (Pen p = new Pen(Palette.Dim, 1.6f))
            {
                int cx = 38, cy = NewTop + NewH / 2;
                g.DrawLine(p, cx - 5, cy, cx + 5, cy);
                g.DrawLine(p, cx, cy - 5, cx, cy + 5);
            }
            TextRenderer.DrawText(g, Lang.T("新建分组", "New group"), Font, new Rectangle(52, NewTop, Width - 60, NewH),
                hover == -1 ? Palette.Text : Palette.Dim,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != hover)
            {
                hover = h;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -2;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int h = HitTest(e.Location);
            if (e.Button == MouseButtons.Right)
            {
                if (h >= 0 && h < groups.Count)
                {
                    ContextMenuStrip m = new ContextMenuStrip();
                    string gname = groups[h];
                    ToolStripMenuItem miRename = new ToolStripMenuItem(Lang.T("重命名这个分组", "Rename this group"));
                    miRename.Click += delegate { if (RenameRequested != null) RenameRequested(gname); };
                    m.Items.Add(miRename);
                    ToolStripMenuItem miDelete = new ToolStripMenuItem(Lang.T("删除这个分组", "Delete this group"));
                    miDelete.Click += delegate { if (DeleteRequested != null) DeleteRequested(gname); };
                    m.Items.Add(miDelete);
                    DarkMenu.Apply(m);
                    m.Show(this, e.Location);
                }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (h == -1)
            {
                if (NewGroupClicked != null) NewGroupClicked();
            }
            else if (h >= 0 && h < groups.Count)
            {
                if (GroupClicked != null) GroupClicked(groups[h]);
            }
        }

        private int HitTest(Point p)
        {
            if (p.Y >= NewTop) return -1;
            if (p.Y < TitleH) return -2;
            int idx = (p.Y - TitleH) / ItemH;
            if (idx >= 0 && idx < groups.Count) return idx;
            return -2;
        }
    }

    // ==================== 音效列表 ====================
    internal class SoundListBox : Control
    {
        private List<SoundItem> items = new List<SoundItem>();
        private List<SoundItem> selection = new List<SoundItem>();
        private int hoverIndex = -1;
        private int scroll = 0;
        private int anchorIndex = -1;

        public const int RowH = 36;
        public const int HeadH = 28;

        public event Action<SoundItem> PlayRequested;
        public event Action<SoundItem> StopRequested;
        public event Action SelectionChanged;
        public event Action DeleteRequested;
        public event Action HotkeyRequested;

        public int WheelSlots = 8;   // 轮盘一共几格，决定「轮盘位置」子菜单能选到第几格
        public bool WheelStop = true; // 轮盘最后一格是否放「全停」

        public SoundListBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.ListBg;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            TabStop = true;
        }

        public List<SoundItem> SelectedItems { get { return new List<SoundItem>(selection); } }
        public SoundItem SelectedItem { get { return selection.Count > 0 ? selection[0] : null; } }
        public int Count { get { return items.Count; } }

        public void SetItems(List<SoundItem> list)
        {
            List<int> keep = new List<int>();
            foreach (SoundItem s in selection) keep.Add(s.Id);
            items = list;
            selection.Clear();
            foreach (SoundItem s in items)
            {
                if (keep.Contains(s.Id)) selection.Add(s);
            }
            if (scroll > MaxScroll) scroll = MaxScroll;
            if (SelectionChanged != null) SelectionChanged();
            Invalidate();
        }

        public void SelectById(int id)
        {
            selection.Clear();
            foreach (SoundItem s in items)
            {
                if (s.Id == id)
                {
                    selection.Add(s);
                    int idx = items.IndexOf(s);
                    int top = HeadH + idx * RowH - scroll;
                    if (top < HeadH) scroll = Math.Max(0, idx * RowH - RowH);
                    else if (top + RowH > Height) scroll = Math.Min(MaxScroll, idx * RowH - Height + RowH + HeadH);
                    break;
                }
            }
            if (SelectionChanged != null) SelectionChanged();
            Invalidate();
        }

        public void ClearSelection()
        {
            selection.Clear();
            if (SelectionChanged != null) SelectionChanged();
            Invalidate();
        }

        private int MaxScroll
        {
            get { return Math.Max(0, items.Count * RowH + HeadH - Height); }
        }

        private void Columns(out Rectangle rIdx, out Rectangle rName, out Rectangle rDur, out Rectangle rHot)
        {
            int right = Width - 18;
            int hotW = 120;
            rHot = new Rectangle(right - hotW, 0, hotW, RowH);
            rDur = new Rectangle(rHot.Left - 92, 0, 82, RowH);
            rIdx = new Rectangle(12, 0, 24, RowH);
            rName = new Rectangle(84, 0, Math.Max(40, rDur.Left - 84 - 20), RowH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Palette.ListBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 表头
            using (SolidBrush b = new SolidBrush(Palette.HeaderBg))
                g.FillRectangle(b, 0, 0, Width, HeadH);
            using (Pen p = new Pen(Palette.Border))
                g.DrawLine(p, 0, HeadH - 1, Width, HeadH - 1);

            Rectangle rIdx, rName, rDur, rHot;
            Columns(out rIdx, out rName, out rDur, out rHot);

            Font small = new Font("Microsoft YaHei UI", 8.5F);
            TextRenderer.DrawText(g, "#", small, new Rectangle(rIdx.X, 0, rIdx.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            TextRenderer.DrawText(g, Lang.T("名称", "Name"), small, new Rectangle(rName.X, 0, rName.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(g, Lang.T("时长", "Length"), small, new Rectangle(rDur.X, 0, rDur.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            TextRenderer.DrawText(g, Lang.T("热键", "Hotkey"), small, new Rectangle(rHot.X, 0, rHot.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

            // 空列表提示
            if (items.Count == 0)
            {
                string tip = Lang.T("还没有音效。点「导入」或把音频文件拖进窗口。", "No sounds yet. Click “Import” or drag audio files into the window.");
                TextRenderer.DrawText(g, tip, Font, new Rectangle(0, HeadH, Width, Height - HeadH), Palette.Faint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            Rectangle clip = new Rectangle(0, HeadH, Width, Height - HeadH);
            g.SetClip(clip);

            Font fDur = new Font("Consolas", 9F);
            Font fBadge = new Font("Consolas", 8.5F);

            for (int i = 0; i < items.Count; i++)
            {
                int top = HeadH + i * RowH - scroll;
                if (top + RowH < HeadH || top > Height) continue;

                SoundItem it = items[i];
                bool sel = selection.Contains(it);
                bool playing = AudioEngine.IsPlaying(it.Id);
                Rectangle row = new Rectangle(0, top, Width, RowH);

                Color bg = (i % 2 == 0) ? Palette.ListBg : Palette.RowAlt;
                if (hoverIndex == i) bg = Palette.RowHover;
                if (sel) bg = Palette.Sel;
                if (playing) bg = Palette.Playing;

                using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, row);
                if (sel)
                {
                    using (SolidBrush b = new SolidBrush(Palette.Accent)) g.FillRectangle(b, 0, top, 3, RowH);
                }
                if (playing)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(110, 231, 168))) g.FillRectangle(b, 0, top, 3, RowH);
                }

                // 序号
                TextRenderer.DrawText(g, (i + 1).ToString(), fDur,
                    new Rectangle(rIdx.X, top, rIdx.Width, RowH),
                    playing ? Palette.PlayText : Palette.Faint,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right);

                // 行首图标：没在播是三角，正在播变成方块（点它就能单独停掉这一个）
                if (playing) DrawStopGlyph(g, 56, top + RowH / 2);
                else DrawPlayGlyph(g, 56, top + RowH / 2, hoverIndex == i ? Palette.Accent : Palette.Faint);

                // 名称
                TextRenderer.DrawText(g, it.Name, Font,
                    new Rectangle(rName.X, top, rName.Width, RowH),
                    playing ? Palette.PlayText : Palette.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                // 时长（若设了播放时长，显示 限制/总长）
                string durText;
                if (it.LimitSeconds > 0)
                    durText = it.LimitSeconds + "s/" + DurationReader.Format(it.Seconds);
                else
                    durText = DurationReader.Format(it.Seconds);
                TextRenderer.DrawText(g, durText, fDur,
                    new Rectangle(rDur.X, top, rDur.Width, RowH),
                    it.LimitSeconds > 0 ? Color.FromArgb(255, 196, 120) : Palette.Dim,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right);

                // 热键徽章
                string hk = HotkeyUtil.Format(it.Mods, it.Vk);
                if (hk.Length > 0)
                {
                    Size hsz = TextRenderer.MeasureText(g, hk, fBadge);
                    int bw = Math.Min(rHot.Width, hsz.Width + 16);
                    Rectangle br = new Rectangle(rHot.X, top + (RowH - 20) / 2, bw, 20);
                    Gfx.FillRound(g, br, 4, Palette.BadgeBg);
                    TextRenderer.DrawText(g, hk, fBadge, br, Color.FromArgb(200, 208, 224),
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    TextRenderer.DrawText(g, Lang.T("未设置", "Not set"), new Font("Microsoft YaHei UI", 8F),
                        new Rectangle(rHot.X + 8, top, rHot.Width, RowH), Palette.Faint,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                }
            }

            g.ResetClip();

            // 滚动条
            if (MaxScroll > 0)
            {
                int trackH = Height - HeadH;
                int thumbH = Math.Max(30, (int)((double)trackH * trackH / (items.Count * RowH)));
                int thumbY = HeadH + (int)((double)scroll / MaxScroll * (trackH - thumbH));
                Gfx.FillRound(g, new Rectangle(Width - 6, thumbY, 4, thumbH), 2, Color.FromArgb(64, 64, 76));
            }
        }

        private void DrawPlayGlyph(Graphics g, int cx, int cy, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                Point[] pts = new Point[] {
                    new Point(cx - 3, cy - 5), new Point(cx + 5, cy), new Point(cx - 3, cy + 5) };
                g.FillPolygon(b, pts);
            }
        }

        private void DrawStopGlyph(Graphics g, int cx, int cy)
        {
            using (SolidBrush b = new SolidBrush(Palette.PlayText))
                g.FillRectangle(b, cx - 4, cy - 4, 9, 9);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = IndexAt(e.Location);
            if (h != hoverIndex)
            {
                hoverIndex = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        private int IndexAt(Point p)
        {
            if (p.Y < HeadH) return -1;
            int idx = (p.Y - HeadH + scroll) / RowH;
            if (idx >= 0 && idx < items.Count) return idx;
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int idx = IndexAt(e.Location);
            // 点行首的小图标 = 只播放 / 只停止这一条，不影响其它正在响的音效
            if (e.Button == MouseButtons.Left && idx >= 0 && e.X >= 40 && e.X <= 74)
            {
                SoundItem hit = items[idx];
                if (AudioEngine.IsPlaying(hit.Id))
                {
                    if (StopRequested != null) StopRequested(hit);
                }
                else
                {
                    if (PlayRequested != null) PlayRequested(hit);
                }
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                if (idx >= 0)
                {
                    SoundItem it = items[idx];
                    if ((ModifierKeys & Keys.Control) != 0)
                    {
                        if (selection.Contains(it)) selection.Remove(it);
                        else selection.Add(it);
                        anchorIndex = idx;
                    }
                    else if ((ModifierKeys & Keys.Shift) != 0 && anchorIndex >= 0)
                    {
                        selection.Clear();
                        int a = Math.Min(anchorIndex, idx);
                        int b = Math.Max(anchorIndex, idx);
                        for (int i = a; i <= b && i < items.Count; i++) selection.Add(items[i]);
                    }
                    else
                    {
                        selection.Clear();
                        selection.Add(it);
                        anchorIndex = idx;
                    }
                    if (SelectionChanged != null) SelectionChanged();
                    Invalidate();
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                int idx = IndexAt(e.Location);
                if (idx >= 0)
                {
                    SoundItem it = items[idx];
                    if (!selection.Contains(it))
                    {
                        selection.Clear();
                        selection.Add(it);
                        if (SelectionChanged != null) SelectionChanged();
                        Invalidate();
                    }
                    ContextMenuStrip m = new ContextMenuStrip();
                    bool nowOn = AudioEngine.IsPlaying(it.Id);
                    ToolStripMenuItem miPlay = new ToolStripMenuItem(nowOn ? Lang.T("■ 停止这条", "■ Stop") : Lang.T("▶ 播放", "▶ Play"));
                    miPlay.Click += delegate
                    {
                        if (AudioEngine.IsPlaying(it.Id))
                        {
                            if (StopRequested != null) StopRequested(it);
                        }
                        else if (PlayRequested != null) PlayRequested(it);
                    };
                    m.Items.Add(miPlay);

                    string curHk = HotkeyUtil.Format(it.Mods, it.Vk);
                    ToolStripMenuItem miHotkey = new ToolStripMenuItem(
                        curHk.Length > 0 ? Lang.T("设置热键…（当前 ", "Set hotkey… (current ") + curHk + Lang.T("）", ")") : Lang.T("设置热键…", "Set hotkey…"));
                    miHotkey.Font = new Font(m.Font, FontStyle.Bold);
                    miHotkey.Click += delegate { if (HotkeyRequested != null) HotkeyRequested(); };
                    m.Items.Add(miHotkey);

                    ToolStripMenuItem miDur = new ToolStripMenuItem(
                        it.LimitSeconds > 0 ? Lang.T("播放时长（当前 ", "Play length (current ") + it.LimitSeconds + Lang.T(" 秒）", " s)") : Lang.T("播放时长（当前 完整）", "Play length (current: full)"));
                    int[] presets = new int[] { 0, 1, 2, 3, 5, 10 };
                    foreach (int sec in presets)
                    {
                        int cap = sec;
                        ToolStripMenuItem one = new ToolStripMenuItem(sec == 0 ? Lang.T("完整播放", "Play in full") : Lang.T("只播前 ", "First ") + sec + Lang.T(" 秒", " s"));
                        one.Checked = (it.LimitSeconds == sec);
                        one.Click += delegate { SetLimit(it, cap); };
                        miDur.DropDownItems.Add(one);
                    }
                    miDur.DropDownItems.Add(new ToolStripSeparator());
                    ToolStripMenuItem miCustom = new ToolStripMenuItem(Lang.T("自定义秒数…", "Custom seconds…"));
                    miCustom.Click += delegate
                    {
                        string cur = it.LimitSeconds.ToString();
                        string input = TextInputDialog.AskText(this, Lang.T("设置播放时长", "Set play length"),
                            Lang.T("只播放前几秒？（0 = 完整播放，可填小数如 1.5；当前文件长度 ", "Play only the first few seconds? (0 = play in full; decimals such as 1.5 are allowed. Current file length: ")
                            + DurationReader.Format(it.Seconds) + Lang.T("）", ")"), cur);
                        if (input == null) return;
                        input = input.Trim();
                        double dv;
                        if (!double.TryParse(input, out dv) || dv < 0 || dv > 3600)
                        {
                            MessageBox.Show(Lang.T("请输入 0 到 3600 之间的秒数。", "Enter a number of seconds between 0 and 3600."), Lang.T("播放时长", "Play length"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        SetLimit(it, (int)Math.Round(dv));
                    };
                    miDur.DropDownItems.Add(miCustom);
                    m.Items.Add(miDur);

                    ToolStripMenuItem miSlot = new ToolStripMenuItem(
                        it.WheelSlot == -2 ? Lang.T("轮盘位置（不进轮盘）", "Wheel slot (not in wheel)")
                        : (it.WheelSlot >= 0 ? Lang.T("轮盘位置（第 ", "Wheel slot (") + (it.WheelSlot + 1) + Lang.T(" 格）", ")") : Lang.T("轮盘位置（自动）", "Wheel slot (auto)")));
                    int usable = Math.Min(WheelSlots, 8) - (WheelStop ? 1 : 0);
                    if (usable < 1) usable = 1;
                    ToolStripMenuItem miAuto = new ToolStripMenuItem(Lang.T("自动（按列表顺序填）", "Auto (fill in list order)"));
                    miAuto.Checked = (it.WheelSlot == -1);
                    miAuto.Click += delegate { SetSlot(it, -1); };
                    miSlot.DropDownItems.Add(miAuto);
                    for (int k = 0; k < usable; k++)
                    {
                        int slot = k;
                        ToolStripMenuItem one = new ToolStripMenuItem(Lang.T("第 ", "Slot ") + (k + 1) + Lang.T(" 格", ""));
                        one.Checked = (it.WheelSlot == k);
                        one.Click += delegate { SetSlot(it, slot); };
                        miSlot.DropDownItems.Add(one);
                    }
                    miSlot.DropDownItems.Add(new ToolStripSeparator());
                    ToolStripMenuItem miNoWheel = new ToolStripMenuItem(Lang.T("不放进轮盘", "Not in wheel"));
                    miNoWheel.Checked = (it.WheelSlot == -2);
                    miNoWheel.Click += delegate { SetSlot(it, -2); };
                    miSlot.DropDownItems.Add(miNoWheel);
                    m.Items.Add(miSlot);

                    ToolStripMenuItem miRename = new ToolStripMenuItem(Lang.T("重命名", "Rename"));
                    miRename.Click += delegate { RenameItem(it); };
                    m.Items.Add(miRename);
                    m.Items.Add(new ToolStripSeparator());
                    ToolStripMenuItem miDel = new ToolStripMenuItem(Lang.T("移除", "Remove"));
                    miDel.Click += delegate { if (DeleteRequested != null) DeleteRequested(); };
                    m.Items.Add(miDel);
                    DarkMenu.Apply(m);
                    m.Show(this, e.Location);
                }
            }
            base.OnMouseUp(e);
        }

        private void RenameItem(SoundItem it)
        {
            string name = TextInputDialog.AskText(this, Lang.T("重命名音效", "Rename sound"), Lang.T("新的名称：", "New name:"), it.Name);
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            it.Name = name;
            Invalidate();
            ChangeNotifier.NotifyRename();
        }

        private void SetSlot(SoundItem it, int slot)
        {
            it.WheelSlot = slot;
            Invalidate();
            ChangeNotifier.NotifyChange();
        }

        private void SetLimit(SoundItem it, int sec)
        {
            if (sec < 0) sec = 0;
            it.LimitSeconds = sec;
            Invalidate();
            ChangeNotifier.NotifyChange();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            // 行首图标区由单击逻辑处理，双击不再重复触发
            if (e.X >= 40 && e.X <= 74)
            {
                base.OnMouseDoubleClick(e);
                return;
            }
            int idx = IndexAt(e.Location);
            if (idx >= 0 && PlayRequested != null) PlayRequested(items[idx]);
            base.OnMouseDoubleClick(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int delta = e.Delta / 120 * RowH;
            int next = scroll - delta;
            if (next < 0) next = 0;
            if (next > MaxScroll) next = MaxScroll;
            if (next != scroll)
            {
                scroll = next;
                Invalidate();
            }
            base.OnMouseWheel(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Delete)
            {
                if (DeleteRequested != null) DeleteRequested();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                int idx = -1;
                if (selection.Count > 0) idx = items.IndexOf(selection[selection.Count - 1]);
                idx = e.KeyCode == Keys.Down ? idx + 1 : idx - 1;
                if (idx < 0) idx = 0;
                if (idx >= items.Count) idx = items.Count - 1;
                if (idx >= 0 && idx < items.Count)
                {
                    selection.Clear();
                    selection.Add(items[idx]);
                    int top = HeadH + idx * RowH - scroll;
                    if (top < HeadH) scroll = Math.Max(0, idx * RowH);
                    else if (top + RowH > Height) scroll = Math.Min(MaxScroll, (idx + 1) * RowH + HeadH - Height);
                    if (SelectionChanged != null) SelectionChanged();
                    Invalidate();
                }
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Enter)
            {
                SoundItem it = SelectedItem;
                if (it != null && PlayRequested != null) PlayRequested(it);
                e.Handled = true;
            }
        }
    }

    // 让列表内部的重命名也能触发保存
    internal static class ChangeNotifier
    {
        public static Action OnRename;
        public static Action OnChange;

        public static void NotifyRename()
        {
            if (OnRename != null) OnRename();
        }

        public static void NotifyChange()
        {
            if (OnChange != null) OnChange();
        }
    }

    // ==================== 底部彩色热栏 ====================
    internal class HotbarPanel : Control
    {
        private List<SoundItem> items = new List<SoundItem>();
        private int hover = -1;
        private int pressed = -1;
        private const int PadX = 12;
        private const int PadY = 8;
        private const int Gap = 8;
        private const int MaxButtons = 8;

        public event Action<SoundItem> PlayRequested;
        public event Action<SoundItem> StopRequested;

        public HotbarPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Window;
            Cursor = Cursors.Hand;
        }

        public void SetItems(List<SoundItem> list)
        {
            items = new List<SoundItem>();
            for (int i = 0; i < list.Count && i < MaxButtons; i++) items.Add(list[i]);
            Invalidate();
        }

        private Rectangle ButtonRect(int i)
        {
            int n = Math.Max(1, items.Count);
            int avail = Width - PadX * 2 - Gap * (n - 1);
            int w = avail / n;
            if (w > 196) w = 196;
            return new Rectangle(PadX + i * (w + Gap), PadY, w, Height - PadY * 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Palette.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen p = new Pen(Palette.Border))
                g.DrawLine(p, 0, 0, Width, 0);

            if (items.Count == 0)
            {
                TextRenderer.DrawText(g, Lang.T("当前分组还没有音效", "This group has no sounds yet"), new Font("Microsoft YaHei UI", 9F),
                    new Rectangle(0, 0, Width, Height), Palette.Faint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            Font fName = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            Font fHk = new Font("Consolas", 8.5F);

            for (int i = 0; i < items.Count; i++)
            {
                SoundItem it = items[i];
                Rectangle r = ButtonRect(i);
                if (r.Width < 40) continue;

                Color baseColor = Palette.Slot;
                bool playing = AudioEngine.IsPlaying(it.Id);
                Color fill = playing ? Gfx.Lighten(baseColor, 22) : baseColor;
                if (hover == i) fill = Gfx.Lighten(fill, 16);
                if (pressed == i) fill = Gfx.Lighten(fill, -14);

                Gfx.FillRound(g, r, 6, fill);

                if (playing)
                {
                    Gfx.StrokeRound(g, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), 6,
                        Color.FromArgb(150, 255, 200), 1.6f);
                }

                string hk = HotkeyUtil.Format(it.Mods, it.Vk);
                int nameH = r.Height - 20;

                Rectangle nr = new Rectangle(r.X + 10, r.Y + 6, r.Width - 20, nameH - 8);
                TextRenderer.DrawText(g, it.Name, fName, nr,
                    Color.FromArgb(255, 255, 255),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);

                Rectangle hr = new Rectangle(r.X + 8, r.Bottom - 16, r.Width - 16, 12);
                TextRenderer.DrawText(g, hk.Length > 0 ? hk : "—", fHk, hr,
                    Color.FromArgb(210, 255, 255, 255),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            if (CountInAll() > items.Count)
            {
                TextRenderer.DrawText(g, "+" + (CountInAll() - items.Count),
                    new Font("Consolas", 8F),
                    new Rectangle(Width - 40, 2, 32, 14), Palette.Faint,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        private int CountInAll()
        {
            return items.Count;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != hover)
            {
                hover = h;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            pressed = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            pressed = HitTest(e.Location);
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int idx = HitTest(e.Location);
            // 右键点热栏按钮：正在响的直接停掉这一条
            if (e.Button == MouseButtons.Right)
            {
                if (idx >= 0 && idx < items.Count && AudioEngine.IsPlaying(items[idx].Id)
                    && StopRequested != null)
                {
                    StopRequested(items[idx]);
                }
                pressed = -1;
                Invalidate();
                base.OnMouseUp(e);
                return;
            }
            if (idx >= 0 && idx == pressed && idx < items.Count)
            {
                if (PlayRequested != null) PlayRequested(items[idx]);
            }
            pressed = -1;
            Invalidate();
            base.OnMouseUp(e);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (ButtonRect(i).Contains(p)) return i;
            }
            return -1;
        }
    }

    // ==================== 音量滑块 ====================
    internal class VolumeSlider : Control
    {
        private int value = 80;
        private bool dragging = false;
        private const int PadL = 6;
        private const int PadR = 6;

        public event Action ValueChanged;

        public VolumeSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.HeaderBg;
            Cursor = Cursors.Hand;
        }

        public int Value
        {
            get { return value; }
            set { SetVal(value, true); }
        }

        private void SetVal(int v, bool raise)
        {
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            if (v == value) return;
            value = v;
            Invalidate();
            if (raise && ValueChanged != null) ValueChanged();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int cy = Height / 2;
            int left = PadL;
            int right = Width - PadR;
            int span = right - left;

            Gfx.FillRound(g, new Rectangle(left, cy - 2, span, 4), 2, Color.FromArgb(58, 58, 70));
            int fillW = (int)(span * value / 100.0);
            if (fillW > 0) Gfx.FillRound(g, new Rectangle(left, cy - 2, fillW, 4), 2, Palette.Accent);

            int thumbX = left + fillW;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(230, 236, 246)))
                g.FillEllipse(b, thumbX - 5, cy - 5, 10, 10);
            using (SolidBrush b = new SolidBrush(Palette.Accent))
                g.FillEllipse(b, thumbX - 3, cy - 3, 6, 6);
        }

        private void ApplyFromX(int x)
        {
            int span = Width - PadL - PadR;
            if (span <= 0) return;
            int v = (int)Math.Round((x - PadL) * 100.0 / span);
            SetVal(v, true);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            dragging = true;
            ApplyFromX(e.X);
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) ApplyFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            SetVal(value + (e.Delta > 0 ? 5 : -5), true);
            base.OnMouseWheel(e);
        }
    }

    // ==================== 对话框 ====================
    internal class HotkeyDialog : Form
    {
        public int ResultMods;
        public int ResultVk;
        public bool Cleared;

        private int curMods;
        private int curVk;
        private Label big;
        private Label hint;

        public HotkeyDialog(int mods, int vk)
        {
            curMods = mods;
            curVk = vk;

            Text = Lang.T("设置热键", "Set hotkey");
            ClientSize = new Size(420, 232);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(28, 28, 33);
            ForeColor = Palette.Text;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            KeyPreview = true;

            big = new Label();
            big.SetBounds(20, 18, 380, 58);
            big.TextAlign = ContentAlignment.MiddleCenter;
            big.Font = new Font("Consolas", 15F, FontStyle.Bold);
            big.BackColor = Color.FromArgb(18, 18, 22);
            big.ForeColor = Color.FromArgb(120, 214, 255);
            big.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(big);

            hint = new Label();
            hint.SetBounds(20, 84, 380, 58);
            hint.ForeColor = Palette.Dim;
            Controls.Add(hint);

            Button cancel = MakeDlgButton(Lang.T("取消", "Cancel"), 80, 72);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel);

            Button clear = MakeDlgButton(Lang.T("清除热键", "Clear hotkey"), 160, 100);
            clear.Click += delegate
            {
                Cleared = true;
                ResultVk = 0;
                ResultMods = 0;
                DialogResult = DialogResult.OK;
            };
            Controls.Add(clear);

            Button ok = MakeDlgButton(Lang.T("确定", "OK"), 268, 72);
            ok.Click += delegate
            {
                Cleared = false;
                ResultMods = curMods;
                ResultVk = curVk;
                DialogResult = DialogResult.OK;
            };
            Controls.Add(ok);

            UpdateDisplay();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitle.Apply(Handle);
        }

        private Button MakeDlgButton(string text, int x, int w)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, 158, w, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(72, 72, 82);
            b.BackColor = Color.FromArgb(44, 44, 52);
            b.ForeColor = Palette.Text;
            b.UseVisualStyleBackColor = false;
            b.TabStop = false;
            return b;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Keys k = e.KeyCode;
            if (k == Keys.Escape && e.Modifiers == Keys.None)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                DialogResult = DialogResult.Cancel;
                return;
            }
            k = (Keys)HotkeyUtil.RealVk((int)e.KeyCode);
            if ((int)k <= 0) return;
            if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin) return;
            if (k == Keys.Tab) return;

            e.Handled = true;
            e.SuppressKeyPress = true;

            int mods = 0;
            if ((e.Modifiers & Keys.Control) != 0) mods |= 2;
            if ((e.Modifiers & Keys.Alt) != 0) mods |= 1;
            if ((e.Modifiers & Keys.Shift) != 0) mods |= 4;
            curMods = mods;
            curVk = (int)k;
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (curVk == 0) big.Text = Lang.T("（未设置）", "(none)");
            else big.Text = HotkeyUtil.Format(curMods, curVk);

            bool plain = curMods == 0 && !(curVk >= 112 && curVk <= 123);
            if (plain && curVk != 0)
            {
                hint.ForeColor = Color.FromArgb(255, 160, 120);
                hint.Text = Lang.T("注意：单键会成为全局热键，会占用该键在其它软件中的正常输入。\r\n建议改用 F1–F12，或加上 Ctrl / Alt 组合键。", "Note: a single key becomes a global hotkey and will swallow that key in other apps.\r\nPrefer F1–F12 or a Ctrl / Alt combo.");
            }
            else
            {
                hint.ForeColor = Palette.Dim;
                hint.Text = Lang.T("直接在键盘上按下想用的组合键，然后点「确定」。\r\nEsc 取消；「清除热键」可移除已设置的键。", "Press the combo you want on the keyboard, then click OK.\r\nEsc cancels; “Clear hotkey” removes the current key.");
            }
        }
    }

    internal class TextInputDialog : Form
    {
        private TextBox box;

        public string Value
        {
            get { return box.Text; }
        }

        private TextInputDialog(string title, string prompt, string initial)
        {
            Text = title;
            ClientSize = new Size(400, 176);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(28, 28, 33);
            ForeColor = Palette.Text;
            Font = new Font("Microsoft YaHei UI", 9.5F);

            Label lbl = new Label();
            lbl.Text = prompt;
            lbl.SetBounds(18, 16, 364, 38);
            lbl.ForeColor = Palette.Dim;
            Controls.Add(lbl);

            box = new TextBox();
            box.SetBounds(18, 58, 364, 26);
            box.BackColor = Color.FromArgb(44, 44, 52);
            box.ForeColor = Palette.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Text = initial;
            Controls.Add(box);

            Button ok = new Button();
            ok.Text = Lang.T("确定", "OK");
            ok.SetBounds(212, 108, 76, 32);
            ok.FlatStyle = FlatStyle.Flat;
            ok.FlatAppearance.BorderColor = Color.FromArgb(72, 72, 82);
            ok.BackColor = Color.FromArgb(44, 44, 52);
            ok.ForeColor = Palette.Text;
            ok.UseVisualStyleBackColor = false;
            ok.Click += delegate { DialogResult = DialogResult.OK; };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = Lang.T("取消", "Cancel");
            cancel.SetBounds(296, 108, 76, 32);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.FlatAppearance.BorderColor = Color.FromArgb(72, 72, 82);
            cancel.BackColor = Color.FromArgb(44, 44, 52);
            cancel.ForeColor = Palette.Text;
            cancel.UseVisualStyleBackColor = false;
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitle.Apply(Handle);
        }

        public static string AskText(IWin32Window owner, string title, string prompt, string initial)
        {
            TextInputDialog d = new TextInputDialog(title, prompt, initial);
            DialogResult r = d.ShowDialog(owner);
            string v = d.Value;
            d.Dispose();
            if (r != DialogResult.OK) return null;
            return v;
        }
    }

    // ==================== 全局键盘钩子（只观察，不拦截） ====================
    internal class KeyboardHook
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public int vkCode;
            public int scanCode;
            public int flags;
            public int time;
            public IntPtr dwExtraInfo;
        }

        public event Action<int, bool> KeyEvent;

        private LowLevelProc proc;
        private IntPtr hook = IntPtr.Zero;

        public bool Installed { get { return hook != IntPtr.Zero; } }

        public bool Install()
        {
            if (hook != IntPtr.Zero) return true;
            proc = HookProc;
            try
            {
                hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            }
            catch { hook = IntPtr.Zero; }
            return hook != IntPtr.Zero;
        }

        public void Uninstall()
        {
            if (hook == IntPtr.Zero) return;
            try { UnhookWindowsHookEx(hook); }
            catch { }
            hook = IntPtr.Zero;
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN || msg == WM_KEYUP || msg == WM_SYSKEYUP)
                {
                    KBDLLHOOKSTRUCT d = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    bool isUp = (d.flags & 0x80) != 0;
                    if (KeyEvent != null)
                    {
                        try { KeyEvent(d.vkCode, !isUp); }
                        catch { }
                    }
                }
            }
            return CallNextHookEx(hook, nCode, wParam, lParam);
        }
    }

    // ==================== 音效轮盘 ====================
    internal class WheelForm : Form
    {
        private List<SoundItem> items = new List<SoundItem>();   // 槽位表，null＝这一格空着
        private int stopIndex = -1;                             // 哪一格是「全停」
        private int current = -1;
        private System.Windows.Forms.Timer poll;
        private string keyName = "";

        public WheelForm(string keyName)
        {
            this.keyName = keyName;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(26, 26, 31);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE，不抢焦点
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        public int CurrentIndex { get { return current; } }

        // 手柄模式：由外部（摇杆方向）指定当前扇区，鼠标不参与
        public bool PadMode = false;
        public int PadIndex = -1;

        public void Prepare(List<SoundItem> slots, int stopIdx, int size, int opacityPercent, Point? center)
        {
            items = new List<SoundItem>(slots);
            stopIndex = stopIdx;
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int d = size;
            int maxD = Math.Min(wa.Width, wa.Height) - 40;
            if (d > maxD) d = maxD;
            if (d < 240) d = 240;
            Size = new Size(d, d);

            float op = opacityPercent / 100f;
            if (op < 0.3f) op = 0.3f;
            if (op > 1f) op = 1f;
            Opacity = op;

            Point m = center.HasValue ? center.Value : Cursor.Position;
            int lx = m.X - d / 2;
            int ly = m.Y - d / 2;
            if (lx < wa.Left) lx = wa.Left;
            if (ly < wa.Top) ly = wa.Top;
            if (lx + d > wa.Right) lx = wa.Right - d;
            if (ly + d > wa.Bottom) ly = wa.Bottom - d;
            Location = new Point(lx, ly);
            UpdateRegion();

            poll = new System.Windows.Forms.Timer();
            poll.Interval = 35;
            poll.Tick += delegate { RefreshHover(); };
            poll.Start();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(0, 0, Width - 1, Height - 1);
                Region = new Region(p);
            }
        }

        private void RefreshHover()
        {
            int idx = PadMode ? PadIndex : IndexAtCursor();
            if (idx != current)
            {
                current = idx;
                Invalidate();
            }
        }

        private int IndexAtCursor()
        {
            if (items.Count == 0) return -1;
            Point c = new Point(Left + Width / 2, Top + Height / 2);
            Point m = Cursor.Position;
            double dx = m.X - c.X;
            double dy = m.Y - c.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double R = Width / 2.0 - 4;
            if (dist < R * 0.32) return -1;   // 圆心＝取消
            if (dist > R * 1.05) return -1;   // 挪出圆盘外算取消
            double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            double step = 360.0 / items.Count;
            double start = -90 - step / 2.0;
            double rel = ang - start;
            while (rel < 0) rel += 360;
            while (rel >= 360) rel -= 360;
            int idx = (int)(rel / step);
            if (idx < 0) idx = 0;
            if (idx >= items.Count) idx = items.Count - 1;
            return idx;
        }

        private static GraphicsPath Sector(float cx, float cy, float rOut, float rIn, float startDeg, float sweepDeg)
        {
            GraphicsPath p = new GraphicsPath();
            RectangleF outer = new RectangleF(cx - rOut, cy - rOut, rOut * 2f, rOut * 2f);
            RectangleF inner = new RectangleF(cx - rIn, cy - rIn, rIn * 2f, rIn * 2f);
            p.AddArc(outer, startDeg, sweepDeg);
            p.AddArc(inner, startDeg + sweepDeg, -sweepDeg);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(26, 26, 31));

            float cx = Width / 2f;
            float cy = Height / 2f;
            float R = Math.Min(Width, Height) / 2f - 6f;
            float Rin = R * 0.32f;

            using (SolidBrush b = new SolidBrush(Color.FromArgb(32, 32, 39)))
                g.FillEllipse(b, cx - R, cy - R, R * 2f, R * 2f);
            using (Pen p = new Pen(Color.FromArgb(74, 74, 90), 2f))
                g.DrawEllipse(p, cx - R, cy - R, R * 2f, R * 2f);

            if (items.Count > 0)
            {
                float step = 360f / items.Count;
                float start = -90f - step / 2f;
                Font fName = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
                Font fNameHot = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
                Font fHk = new Font("Consolas", 8.5F);

                for (int i = 0; i < items.Count; i++)
                {
                    float a0 = start + i * step;
                    SoundItem it = items[i];
                    bool isStop = (i == stopIndex);
                    bool hot = (i == current);
                    Color baseColor;
                    if (isStop) baseColor = Color.FromArgb(74, 31, 36);
                    else if (it == null) baseColor = Color.FromArgb(36, 36, 43);
                    else baseColor = Palette.Slot;
                    Color fill = hot ? Gfx.Lighten(baseColor, isStop ? 26 : 34) : baseColor;
                    Color edge = hot ? Color.FromArgb(255, 255, 255)
                        : (isStop ? Color.FromArgb(150, 214, 120, 128) : Color.FromArgb(110, 196, 200, 214));

                    using (GraphicsPath gp = Sector(cx, cy, R - 2f, Rin, a0, step))
                    {
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(hot ? 255 : 214, fill)))
                            g.FillPath(b, gp);
                        using (Pen p = new Pen(edge, hot ? 2.6f : 1.3f))
                            g.DrawPath(p, gp);
                    }

                    double midAng = (a0 + step / 2f) * Math.PI / 180.0;
                    float tr = (R + Rin) / 2f;
                    float tx = cx + (float)(Math.Cos(midAng) * tr);
                    float ty = cy + (float)(Math.Sin(midAng) * tr);
                    float boxW = R * 0.56f;
                    Rectangle nameRect = Rectangle.Round(new RectangleF(tx - boxW / 2f, ty - 15f, boxW, 26f));
                    Rectangle hkRect = Rectangle.Round(new RectangleF(tx - boxW / 2f, ty + 11f, boxW, 16f));

                    string title;
                    string subtitle;
                    Color titleColor;
                    Color subColor;
                    if (isStop)
                    {
                        title = Lang.T("■ 全停", "■ Stop all");
                        subtitle = Lang.T("全部停止", "Stop all");
                        titleColor = Color.FromArgb(255, 186, 190);
                        subColor = Color.FromArgb(228, 214, 180, 186);
                    }
                    else if (it == null)
                    {
                        title = Lang.T("（空）", "(empty)");
                        subtitle = "—";
                        titleColor = Color.FromArgb(120, 124, 138);
                        subColor = Color.FromArgb(96, 100, 114);
                    }
                    else
                    {
                        title = it.Name;
                        string hk = HotkeyUtil.Format(it.Mods, it.Vk);
                        subtitle = hk.Length > 0 ? hk : "—";
                        titleColor = Color.White;
                        subColor = Color.FromArgb(205, 255, 255, 255);
                    }

                    TextRenderer.DrawText(g, title, hot ? fNameHot : fName, nameRect, titleColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, subtitle, fHk, hkRect, subColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                fName.Dispose();
                fNameHot.Dispose();
                fHk.Dispose();
            }

            // 圆心：只做提示，光标停在这里松手＝取消
            using (SolidBrush b = new SolidBrush(Color.FromArgb(19, 19, 24)))
                g.FillEllipse(b, cx - Rin, cy - Rin, Rin * 2f, Rin * 2f);
            using (Pen p = new Pen(Color.FromArgb(92, 92, 108), 1.6f))
                g.DrawEllipse(p, cx - Rin, cy - Rin, Rin * 2f, Rin * 2f);

            bool onStop = (stopIndex >= 0 && current == stopIndex);
            bool onEmpty = (current >= 0 && current < items.Count && current != stopIndex && items[current] == null);
            using (Font f1 = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold))
            using (Font f2 = new Font("Microsoft YaHei UI", 8F))
            {
                string head = onStop ? Lang.T("松开 ", "Release ") + keyName + Lang.T(" 全部停止", " to stop all") : Lang.T("松开 ", "Release ") + keyName + Lang.T(" 播放", " to play");
                TextRenderer.DrawText(g, head, f1,
                    Rectangle.Round(new RectangleF(cx - Rin, cy - 22f, Rin * 2f, 20f)),
                    onStop ? Color.FromArgb(255, 190, 195) : Palette.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                string sub;
                if (onStop) sub = Lang.T("把正在响的音效全掐掉", "Cut every playing sound");
                else if (onEmpty) sub = Lang.T("这一格还没安排音效", "No sound in this slot");
                else if (current >= 0 && current < items.Count) sub = items[current].Name;
                else sub = Lang.T("移到扇区后松手", "Move onto a sector, then release");
                TextRenderer.DrawText(g, sub, f2,
                    Rectangle.Round(new RectangleF(cx - Rin, cy + 2f, Rin * 2f, 18f)),
                    onStop ? Color.FromArgb(235, 150, 156) : Palette.Dim,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (poll != null) { poll.Stop(); poll.Dispose(); poll = null; }
            base.OnFormClosed(e);
        }
    }

    // ==================== 设置窗口用的小控件 ====================

    internal class KeyCaptureBox : Control
    {
        public int Value = 0;          // 0 = 关闭 / 未设置
        public bool Capturing = false;
        public event Action Changed;

        public KeyCaptureBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.Window;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, r, 6, Palette.InputBg);
            Gfx.StrokeRound(g, r, 6, Capturing ? Palette.Accent : Palette.Border, Capturing ? 1.8f : 1f);
            string t = Capturing ? Lang.T("请按下一个键…", "Press a key…") : (Value == 0 ? Lang.T("未设置", "Not set") : HotkeyUtil.KeyName(Value));
            using (Font fnt = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, t, fnt, r, Capturing ? Color.FromArgb(150, 200, 255) : Palette.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            Capturing = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Capturing) return;
            if (e.KeyCode == Keys.Escape)
            {
                Capturing = false;
                Invalidate();
                e.Handled = true;
                return;
            }
            int code = HotkeyUtil.RealVk((int)e.KeyCode);
            if (code <= 0) return;              // 输入法吞了键、又没查出来，等下一次
            Value = HotkeyUtil.NormVk(code);
            Capturing = false;
            Invalidate();
            if (Changed != null) Changed();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Capturing = false;
            Invalidate();
            base.OnLostFocus(e);
        }
    }

    // ==================== 手柄按键捕获框 ====================
    internal class PadButtonBox : Control
    {
        public int Value = XInput.B_LB;
        public bool Capturing = false;
        public string Notice = "";
        public event Action Changed;

        private System.Windows.Forms.Timer watch;
        private int prevDown = 0;
        private int waited = 0;

        public PadButtonBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.Window;
            Cursor = Cursors.Hand;
            TabStop = false;
            watch = new System.Windows.Forms.Timer();
            watch.Interval = 30;
            watch.Tick += delegate { WatchTick(); };
        }

        public void CancelCapture()
        {
            Capturing = false;
            Notice = "";
            if (watch != null) watch.Stop();
            Invalidate();
        }

        private void WatchTick()
        {
            if (!Capturing)
            {
                watch.Stop();
                return;
            }
            waited++;
            int now = 0;
            bool any = false;
            for (int i = 0; i < 4; i++)
            {
                XInput.Gamepad g;
                if (XInput.GetPad(i, out g))
                {
                    any = true;
                    now = XInput.FirstDown(g);
                    break;
                }
            }
            if (now != 0 && prevDown == 0)
            {
                Value = now;
                Capturing = false;
                Notice = "";
                watch.Stop();
                Invalidate();
                if (Changed != null) Changed();
                return;
            }
            prevDown = now;
            if (!any && waited > 110)
            {
                Capturing = false;
                Notice = Lang.T("没检测到手柄", "No gamepad detected");
                watch.Stop();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, r, 6, Palette.InputBg);
            Gfx.StrokeRound(g, r, 6, Capturing ? Palette.Accent : Palette.Border, Capturing ? 1.8f : 1f);
            string t = Capturing ? Lang.T("请按手柄上的键…", "Press a button on the gamepad…") : (Notice != "" ? Notice : XInput.ButtonName(Value));
            using (Font fnt = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, t, fnt, r, Capturing ? Color.FromArgb(150, 200, 255) : Palette.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            Capturing = true;
            Notice = "";
            prevDown = 0;
            waited = 0;
            watch.Start();
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Capturing) return;
            if (e.KeyCode == Keys.Escape)
            {
                Capturing = false;
                watch.Stop();
                Notice = "";
                Invalidate();
                e.Handled = true;
            }
        }

        protected override void OnLostFocus(EventArgs e)
        {
            if (Capturing)
            {
                Capturing = false;
                watch.Stop();
                Notice = "";
                Invalidate();
            }
            base.OnLostFocus(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && watch != null) { watch.Stop(); watch.Dispose(); watch = null; }
            base.Dispose(disposing);
        }
    }

    // ==================== 深色复选框 ====================
    internal class DarkCheckBox : Control
    {
        private bool isChecked = false;
        public event Action Changed;

        public DarkCheckBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Window;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            Height = 26;
            TabStop = false;
        }

        public bool Checked
        {
            get { return isChecked; }
            set { if (isChecked != value) { isChecked = value; Invalidate(); } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            int box = 18;
            Rectangle r = new Rectangle(2, (Height - box) / 2, box, box);
            Gfx.FillRound(g, r, 4, isChecked ? Palette.Accent : Palette.InputBg);
            Gfx.StrokeRound(g, r, 4, isChecked ? Palette.Accent : Color.FromArgb(76, 76, 88), 1f);
            if (isChecked)
            {
                using (Pen p = new Pen(Color.White, 2f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, r.X + 4, r.Y + 9, r.X + 8, r.Y + 13);
                    g.DrawLine(p, r.X + 8, r.Y + 13, r.X + 14, r.Y + 5);
                }
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(r.Right + 9, 0, Width - r.Right - 11, Height),
                Palette.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            isChecked = !isChecked;
            Invalidate();
            if (Changed != null) Changed();
            base.OnMouseDown(e);
        }
    }

    // ==================== 应用设置 ====================
    internal class SettingsForm : Form
    {
        public int WheelVk;
        public int WheelSize;
        public int WheelOpacity;
        public int WheelSlots;
        public bool WheelStop;
        public bool AutoStart;
        public bool CloseToTray;
        public bool TopMostWindow;
        public int PadButton;
        public bool PadStickRight;

        private KeyCaptureBox keyBox;
        private PadButtonBox padBox;
        private Button btnStick;
        private Button btnPadOff;
        private VolumeSlider slotSlider;
        private VolumeSlider sizeSlider;
        private VolumeSlider opSlider;
        private Label slotVal;
        private Label sizeVal;
        private Label opVal;
        private DarkCheckBox chkAuto;
        private DarkCheckBox chkTray;
        private DarkCheckBox chkTop;
        private DarkCheckBox chkWheelStop;
        private Button btnLang;
        private bool enChoice;

        public SettingsForm(int wheelVk, int size, int opacity, int slots, bool wheelStop, bool autoStart, bool closeToTray, bool topMost, int padButton, bool padStickRight)
        {
            WheelVk = wheelVk;
            WheelSize = size;
            WheelOpacity = opacity;
            WheelSlots = SlotsClamp(slots);
            WheelStop = wheelStop;
            AutoStart = autoStart;
            CloseToTray = closeToTray;
            TopMostWindow = topMost;
            PadButton = padButton;
            PadStickRight = padStickRight;
            enChoice = Lang.En;

            Text = Lang.T("设置", "Settings");
            ClientSize = new Size(540, 540);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = new Font("Microsoft YaHei UI", 9.5F);

            Label l1 = MakeLabel(Lang.T("轮盘键", "Wheel key"), 24, 28, 100, 24, Palette.Dim, 9.5F, false);
            keyBox = new KeyCaptureBox();
            keyBox.SetBounds(132, 22, 152, 34);
            keyBox.Value = WheelVk;
            keyBox.Changed += delegate
            {
                WheelVk = keyBox.Value;
                SetStatusLine();
            };

            Button btnOff = MakeBtn(Lang.T("关闭轮盘", "Off"), 292, 22, 96, 34);
            btnOff.Click += delegate
            {
                keyBox.Value = 0;
                WheelVk = 0;
                keyBox.Capturing = false;
                keyBox.Invalidate();
                SetStatusLine();
            };

            Label lPad = MakeLabel(Lang.T("手柄键", "Gamepad button"), 24, 70, 100, 24, Palette.Dim, 9.5F, false);
            padBox = new PadButtonBox();
            padBox.SetBounds(132, 64, 152, 34);
            padBox.Value = PadButton;
            padBox.Changed += delegate
            {
                PadButton = padBox.Value;
                SetStatusLine();
            };
            btnPadOff = MakeBtn(Lang.T("关闭手柄", "Off"), 292, 64, 96, 34);
            btnPadOff.Click += delegate
            {
                padBox.CancelCapture();
                padBox.Value = 0;
                padBox.Invalidate();
                PadButton = 0;
                SetStatusLine();
            };
            Label padHint = MakeLabel(Lang.T("Esc 取消", "Esc to cancel"), 392, 70, 130, 24, Palette.Faint, 8.5F, false);

            Label lStick = MakeLabel(Lang.T("选格摇杆", "Select stick"), 24, 112, 100, 24, Palette.Dim, 9.5F, false);
            btnStick = MakeBtn(PadStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick"), 132, 106, 152, 34);
            btnStick.Click += delegate
            {
                PadStickRight = !PadStickRight;
                btnStick.Text = PadStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick");
                SetStatusLine();
            };
            Label stickHint = MakeLabel(Lang.T("摇杆推到哪格就选哪格", "Push the stick toward a slot to select it"), 292, 112, 230, 24, Palette.Faint, 8.5F, false);

            Label l0 = MakeLabel(Lang.T("轮盘格数", "Wheel slots"), 24, 154, 100, 24, Palette.Dim, 9.5F, false);
            slotSlider = new VolumeSlider();
            slotSlider.BackColor = Palette.Window;
            slotSlider.SetBounds(132, 148, 250, 26);
            slotSlider.Value = SliderFromSlots(WheelSlots);
            slotVal = MakeLabel(SlotsText(WheelSlots), 396, 148, 120, 26, Palette.Accent, 9.5F, true);
            slotSlider.ValueChanged += delegate
            {
                WheelSlots = SlotsFromSlider(slotSlider.Value);
                slotVal.Text = SlotsText(WheelSlots);
                SetStatusLine();
            };

            Label l2 = MakeLabel(Lang.T("轮盘直径", "Wheel size"), 24, 196, 100, 24, Palette.Dim, 9.5F, false);
            sizeSlider = new VolumeSlider();
            sizeSlider.BackColor = Palette.Window;
            sizeSlider.SetBounds(132, 190, 250, 26);
            sizeSlider.Value = SliderFromSize(WheelSize);
            sizeVal = MakeLabel(WheelSize + " px", 396, 190, 120, 26, Palette.Accent, 9.5F, true);
            sizeSlider.ValueChanged += delegate
            {
                WheelSize = SizeFromSlider(sizeSlider.Value);
                sizeVal.Text = WheelSize + " px";
                SetStatusLine();
            };

            Label l3 = MakeLabel(Lang.T("不透明度", "Opacity"), 24, 238, 100, 24, Palette.Dim, 9.5F, false);
            opSlider = new VolumeSlider();
            opSlider.BackColor = Palette.Window;
            opSlider.SetBounds(132, 232, 250, 26);
            opSlider.Value = SliderFromOpacity(WheelOpacity);
            opVal = MakeLabel(WheelOpacity + "%", 396, 232, 120, 26, Palette.Accent, 9.5F, true);
            opSlider.ValueChanged += delegate
            {
                WheelOpacity = OpacityFromSlider(opSlider.Value);
                opVal.Text = WheelOpacity + "%";
                SetStatusLine();
            };

            chkWheelStop = new DarkCheckBox();
            chkWheelStop.Text = Lang.T("把「全停」放进轮盘最后一格（关掉就全部格子都给音效）", "Put “Stop all” in the last slot (turn off to give every slot to a sound)");
            chkWheelStop.SetBounds(24, 266, 480, 26);
            chkWheelStop.Checked = WheelStop;
            chkWheelStop.Changed += delegate
            {
                WheelStop = chkWheelStop.Checked;
                SetStatusLine();
            };

            tipLine = MakeLabel("", 24, 302, 492, 44, Palette.Faint, 8.5F, false);

            Label divider1 = MakeLabel("", 24, 356, 492, 1, Palette.Border, 8F, false);
            divider1.BackColor = Palette.Border;

            Label secGen = MakeLabel(Lang.T("常规", "General"), 24, 368, 200, 22, Palette.Text, 11F, true);

            chkAuto = new DarkCheckBox();
            chkAuto.Text = Lang.T("开机自启（登录 Windows 后自动启动音效板）", "Run at startup (launch SoundBoard when you sign in to Windows)");
            chkAuto.SetBounds(24, 396, 460, 26);
            chkAuto.Checked = AutoStart;

            chkTray = new DarkCheckBox();
            chkTray.Text = Lang.T("点右上角关闭按钮时收起到托盘，不退出程序", "Minimize to tray when the close button is clicked instead of exiting");
            chkTray.SetBounds(24, 426, 460, 26);
            chkTray.Checked = CloseToTray;

            chkTop = new DarkCheckBox();
            chkTop.Text = Lang.T("窗口置顶，一直浮在其它窗口上面", "Keep the window always on top");
            chkTop.SetBounds(24, 456, 460, 26);
            chkTop.Checked = TopMostWindow;

            Label lblLang = MakeLabel(Lang.T("语言", "Language"), 300, 370, 84, 20, Palette.Dim, 9F, false);
            btnLang = MakeBtn(enChoice ? "English" : "中文", 388, 364, 118, 28);
            btnLang.Click += delegate
            {
                enChoice = !enChoice;
                btnLang.Text = enChoice ? "English" : "中文";
            };

            Label divider2 = MakeLabel("", 24, 494, 492, 1, Palette.Border, 8F, false);
            divider2.BackColor = Palette.Border;

            Button btnReset = MakeBtn(Lang.T("恢复默认", "Defaults"), 24, 500, 96, 34);
            btnReset.Click += delegate
            {
                WheelVk = 18;
                WheelSize = 640;
                WheelOpacity = 96;
                WheelSlots = 8;
                keyBox.Value = 18;
                keyBox.Invalidate();
                slotSlider.Value = SliderFromSlots(8);
                sizeSlider.Value = SliderFromSize(640);
                opSlider.Value = SliderFromOpacity(96);
                slotVal.Text = SlotsText(8);
                sizeVal.Text = "640 px";
                opVal.Text = "96%";
                PadButton = XInput.B_LB;
                PadStickRight = false;
                padBox.Value = PadButton;
                padBox.Invalidate();
                btnStick.Text = Lang.T("左摇杆", "Left stick");
                chkAuto.Checked = false;
                chkTray.Checked = true;
                chkTop.Checked = false;
                chkWheelStop.Checked = true;
                enChoice = false;
                btnLang.Text = "中文";
                SetStatusLine();
            };

            Button btnOk = MakeBtn(Lang.T("确定", "OK"), 348, 500, 80, 34);
            btnOk.Click += delegate { ApplyAndClose(); };
            Button btnCancel = MakeBtn(Lang.T("取消", "Cancel"), 436, 500, 80, 34);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; };

            Controls.Add(l1);
            Controls.Add(keyBox);
            Controls.Add(btnOff);
            Controls.Add(lPad);
            Controls.Add(padBox);
            Controls.Add(btnPadOff);
            Controls.Add(padHint);
            Controls.Add(lStick);
            Controls.Add(btnStick);
            Controls.Add(stickHint);
            Controls.Add(l0);
            Controls.Add(slotSlider);
            Controls.Add(slotVal);
            Controls.Add(l2);
            Controls.Add(sizeSlider);
            Controls.Add(sizeVal);
            Controls.Add(l3);
            Controls.Add(opSlider);
            Controls.Add(opVal);
            Controls.Add(chkWheelStop);
            Controls.Add(tipLine);
            Controls.Add(divider1);
            Controls.Add(secGen);
            Controls.Add(chkAuto);
            Controls.Add(chkTray);
            Controls.Add(chkTop);
            Controls.Add(lblLang);
            Controls.Add(btnLang);
            Controls.Add(divider2);
            Controls.Add(btnReset);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            SetStatusLine();
        }

        private Label tipLine;

        private void SetStatusLine()
        {
            if (tipLine == null) return;
            string slotsDesc = WheelStop
                ? ((WheelSlots - 1) + Lang.T(" 个音效格 + 末格「全停」", " sounds + “Stop all”"))
                : (WheelSlots + Lang.T(" 个音效格，不放全停", " sound slots, no “Stop all”"));
            if (WheelVk == 0)
                tipLine.Text = Lang.T("轮盘已关闭。想用时把它设成 Alt 或 CapsLock 等不常用的键。", "Wheel is off. Set it to a rarely used key such as Alt or CapsLock to use it.");
            else if (PadButton == 0)
                tipLine.Text = Lang.T("轮盘：长按 ", "Wheel: hold ") + HotkeyUtil.KeyName(WheelVk) + Lang.T(" 弹出，", " to open, ") + WheelSlots + Lang.T(" 格 —— ", " slots — ")
                    + slotsDesc + Lang.T("。手柄已关闭，想用就点「手柄键」按一个键。", ". Gamepad off; click “Gamepad button”. ")
                    + Lang.T("哪条音效放第几格，右键「轮盘位置」指定，没指定的按列表顺序填空格。", "Set slots via right-click “Wheel slot”.");
            else
                tipLine.Text = Lang.T("轮盘：长按 ", "Wheel: hold ") + HotkeyUtil.KeyName(WheelVk) + Lang.T(" 弹出，", " to open, ") + WheelSlots + Lang.T(" 格 —— ", " slots — ")
                    + slotsDesc + Lang.T("；手柄按住 ", "; hold ")
                    + XInput.ButtonName(PadButton) + Lang.T("、用", " + ") + (PadStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick")) + Lang.T("选格。", " to select. ")
                    + Lang.T("哪条音效放第几格，右键「轮盘位置」指定，没指定的按列表顺序填空格。", "Set slots via right-click “Wheel slot”.");
        }

        private static int SlotsClamp(int s)
        {
            if (s < 2) s = 2;
            if (s > 8) s = 8;
            return s;
        }

        private static string SlotsText(int s)
        {
            return s + Lang.T(" 格", "");
        }

        private static int SlotsFromSlider(int v)
        {
            int s = 2 + (int)Math.Round(v * 6 / 100.0);
            return SlotsClamp(s);
        }

        private static int SliderFromSlots(int s)
        {
            int v = (int)Math.Round((SlotsClamp(s) - 2) * 100 / 6.0);
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            return v;
        }

        private void ApplyAndClose()
        {
            AutoStart = chkAuto.Checked;
            CloseToTray = chkTray.Checked;
            TopMostWindow = chkTop.Checked;
            PadButton = padBox.Value;
            if (enChoice != Lang.En)
            {
                MessageBox.Show(this,
                    Lang.T("语言已切换，重启程序后生效。", "Language changed. Restart the app to apply it."),
                    Lang.T("设置", "Settings"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                Lang.En = enChoice;
            }
            DialogResult = DialogResult.OK;
        }

        private static int SizeFromSlider(int v)
        {
            int d = 240 + v * 10;
            if (d > 1240) d = 1240;
            return d;
        }

        private static int SliderFromSize(int d)
        {
            int v = (int)Math.Round((d - 240) / 10.0);
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            return v;
        }

        private static int OpacityFromSlider(int v)
        {
            int o = 40 + (int)Math.Round(v * 0.6);
            if (o > 100) o = 100;
            return o;
        }

        private static int SliderFromOpacity(int o)
        {
            int v = (int)Math.Round((o - 40) / 0.6);
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            return v;
        }

        private static Label MakeLabel(string text, int x, int y, int w, int h, Color c, float fontSize, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.SetBounds(x, y, w, h);
            l.ForeColor = c;
            l.BackColor = Palette.Window;
            l.AutoSize = false;
            l.Font = new Font("Microsoft YaHei UI", fontSize, bold ? FontStyle.Bold : FontStyle.Regular);
            if (fontSize <= 8.5F && h <= 4) l.Text = "";
            return l;
        }

        private static Button MakeBtn(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Color.FromArgb(44, 44, 52);
            b.ForeColor = Palette.Text;
            b.UseVisualStyleBackColor = false;
            b.TabStop = false;
            bool hover = false;
            b.MouseEnter += delegate { hover = true; b.Invalidate(); };
            b.MouseLeave += delegate { hover = false; b.Invalidate(); };
            b.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rr = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
                Gfx.FillRound(g, rr, 6, hover ? Color.FromArgb(58, 58, 68) : Color.FromArgb(44, 44, 52));
                Gfx.StrokeRound(g, rr, 6, Color.FromArgb(78, 78, 90), 1f);
                using (Font fnt = new Font("Microsoft YaHei UI", 9.5F))
                {
                    TextRenderer.DrawText(g, b.Text, fnt, rr, Palette.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            };
            return b;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitle.Apply(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ActiveControl = null;
        }
    }
    // ==================== 主窗体 ====================
    public class MainForm : Form
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;
        private const int MOD_NOREPEAT = 0x4000;
        private static string DEFAULT_GROUP { get { return Lang.T("默认", "Default"); } }
        private const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RUN_NAME = "SoundBoard";

        private List<SoundItem> items = new List<SoundItem>();
        private List<string> groupList = new List<string>();
        private string currentGroup = DEFAULT_GROUP;
        private int nextId = 1;
        private string configPath;
        private string filterText = "";

        private Panel header;
        private Panel searchWrap;
        private TextBox searchBox;
        private Label searchHint;
        private Label lblVolume;
        private VolumeSlider trackVolume;

        private IconButton btnPlay;
        private IconButton btnStop;
        private IconButton btnImport;
        private IconButton btnRemove;
        private IconButton btnSettings;

        private GroupSidebar sidebar;
        private SoundListBox soundList;
        private HotbarPanel hotbar;
        private Panel statusBar;
        private Label statusLeft;
        private Label statusRight;

        private NotifyIcon tray;
        private ContextMenuStrip trayMenu;
        private ToolTip tips;
        private System.Windows.Forms.Timer uiTimer;

        private bool trayTipShown = false;
        private bool reallyClosing = false;
        private bool closeToTray = true;
        private Dictionary<int, bool> playState = new Dictionary<int, bool>();

        // 轮盘
        private int wheelVk = 0xA4;          // 0xA4 = Alt；0 表示关闭
        private int wheelSize = 640;         // 轮盘直径（像素）
        private int wheelOpacity = 96;       // 轮盘不透明度（%）
        private int wheelSlots = 8;          // 轮盘一共几格（含最后一格的「全停」）
        private bool wheelStop = true;       // 最后一格放不放「全停」；关掉就全部格给音效
        private int wheelStopIndex = -1;     // 当前这一盘里「全停」是第几格
        private KeyboardHook keyHook;
        private WheelForm wheel;
        private System.Windows.Forms.Timer wheelDelay;
        private int wheelState = 0;          // 0 空闲 1 按住计时 2 已弹出 3 已取消
        private bool wheelFromPad = false;   // 这一盘是手柄唤出来的（盘居中在屏幕中央）
        private bool wheelKeyHeld = false;   // 轮盘键正按着（用来忽略长按产生的自动重复）
        private int wheelLastDown = 0;       // 上一次收到「轮盘键按下」的时刻（TickCount）
        private List<SoundItem> wheelItems;

        // 手柄（XInput）
        private bool padHeld = false;
        private int padButton = XInput.B_LB;             // 弹出轮盘的手柄键，0 = 关闭手柄
        private bool padStickRight = false;              // false = 左摇杆，true = 右摇杆
        private System.Windows.Forms.Timer padTimer;
        private const int PAD_STICK_DEAD = 11000;        // 摇杆死区（约 1/3 行程）

        public MainForm()
        {
            configPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "soundboard.cfg");
            Lang.En = Lang.ReadFrom(configPath);
            Text = Lang.T("音效板 · SoundBoard", "SoundBoard");
            ClientSize = new Size(1060, 680);
            MinimumSize = new Size(940, 560);
            StartPosition = FormStartPosition.CenterScreen;
            SizeGripStyle = SizeGripStyle.Hide;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            KeyPreview = true;

            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            BuildUi();
            BuildTray();

            // 轮盘：低级键盘钩子只观察按键，不拦截，所以不影响正常打字和组合键
            wheelDelay = new System.Windows.Forms.Timer();
            wheelDelay.Interval = 200;
            wheelDelay.Tick += delegate
            {
                wheelDelay.Stop();
                if (wheelState == 1) ShowWheel();
            };
            keyHook = new KeyboardHook();
            keyHook.KeyEvent += OnGlobalKey;
            keyHook.Install();

            StartPadTimer();

            ChangeNotifier.OnRename = delegate { SaveConfig(); RefreshGroupsOnly(); };
            ChangeNotifier.OnChange = delegate
            {
                SaveConfig();
                RefreshAll();
                SetStatus(Lang.T("已更新（播放时长 / 轮盘位置），设置已保存", "Updated (play length / wheel slot), settings saved"));
            };

            Load += delegate
            {
                LoadConfig();
                if (groupList.Count == 0) groupList.Add(DEFAULT_GROUP);
                if (IndexOfGroup(currentGroup) < 0) currentGroup = groupList[0];
                soundList.WheelSlots = wheelSlots;
                soundList.WheelStop = wheelStop;
                RefreshAll();
                string fail = RegisterAll();
                UpdateSettingsTip();
                if (fail != null) SetStatus(Lang.T("有热键未能注册（已被其它程序占用）：", "Some hotkeys could not be registered (already used by other apps): ") + fail);
                else if (items.Count == 0) SetStatus(Lang.T("点「导入」或把音频文件拖进窗口，选中条目后设置热键。", "Click “Import” or drag audio files into the window, then select an entry and set its hotkey."));
                else SetStatus(Lang.T("当前分组「", "Group “") + currentGroup + Lang.T("」有 ", "” has ") + CountInGroup(currentGroup) + Lang.T(" 个音效，热键在任何软件中都有效。", " sounds; hotkeys work in any app."));
            };

            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (closeToTray && !reallyClosing
                    && e.CloseReason != CloseReason.ApplicationExitCall
                    && e.CloseReason != CloseReason.WindowsShutDown
                    && e.CloseReason != CloseReason.TaskManagerClosing)
                {
                    e.Cancel = true;
                    HideToTray();
                    return;
                }
                reallyClosing = true;
                if (uiTimer != null) uiTimer.Stop();
                if (padTimer != null) { padTimer.Stop(); padTimer.Dispose(); padTimer = null; }
                if (wheelDelay != null) wheelDelay.Stop();
                if (keyHook != null) keyHook.Uninstall();
                CloseWheel();
                UnregisterAll();
                AudioEngine.CloseAll();
                SaveConfig();
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                    tray = null;
                }
            };

            AllowDrop = true;
            DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) ImportFiles(files);
            };
        }

        // ---------------- 构建界面 ----------------

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref dark, 4);
            }
            catch { }
        }

        private void BuildUi()
        {
            tips = new ToolTip();

            Panel main = new Panel();
            main.Dock = DockStyle.Fill;
            main.BackColor = Palette.Window;

            sidebar = new GroupSidebar();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 178;
            sidebar.GroupClicked += delegate(string g) { SwitchGroup(g); };
            sidebar.NewGroupClicked += delegate { NewGroup(); };
            sidebar.RenameRequested += delegate(string g) { RenameGroup(g); };
            sidebar.DeleteRequested += delegate(string g) { DeleteGroup(g); };

            hotbar = new HotbarPanel();
            hotbar.Dock = DockStyle.Bottom;
            hotbar.Height = 96;
            hotbar.PlayRequested += delegate(SoundItem it) { PlayItem(it); };
            hotbar.StopRequested += delegate(SoundItem it) { StopItem(it); };

            soundList = new SoundListBox();
            soundList.Dock = DockStyle.Fill;
            soundList.PlayRequested += delegate(SoundItem it) { PlayItem(it); };
            soundList.StopRequested += delegate(SoundItem it) { StopItem(it); };
            soundList.SelectionChanged += delegate { UpdateStatusBar(); };
            soundList.DeleteRequested += delegate { RemoveSelected(); };
            soundList.HotkeyRequested += delegate { SetHotkeyForSelected(); };

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Palette.Window;
            right.Controls.Add(soundList);
            right.Controls.Add(hotbar);

            main.Controls.Add(right);
            main.Controls.Add(sidebar);

            statusBar = new Panel();
            statusBar.Dock = DockStyle.Bottom;
            statusBar.Height = 26;
            statusBar.BackColor = Palette.StatusBg;
            statusBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Palette.Border))
                    e.Graphics.DrawLine(p, 0, 0, statusBar.Width, 0);
            };

            statusLeft = new Label();
            statusLeft.AutoSize = false;
            statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            statusLeft.ForeColor = Palette.Dim;
            statusLeft.Font = new Font("Microsoft YaHei UI", 8.5F);
            statusLeft.BackColor = Palette.StatusBg;
            statusLeft.SetBounds(12, 0, 700, 26);

            statusRight = new Label();
            statusRight.AutoSize = false;
            statusRight.TextAlign = ContentAlignment.MiddleRight;
            statusRight.ForeColor = Palette.Faint;
            statusRight.Font = new Font("Microsoft YaHei UI", 8.5F);
            statusRight.BackColor = Palette.StatusBg;
            statusRight.Text = Lang.T("Ctrl+Tab 切换分组 · 双击播放 · Del 移除", "Ctrl+Tab group · dbl-click play · Del remove");
            statusRight.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            statusRight.SetBounds(760, 0, 288, 26);

            statusBar.Controls.Add(statusLeft);
            statusBar.Controls.Add(statusRight);
            statusBar.Resize += delegate
            {
                statusLeft.Width = Math.Max(120, statusBar.Width - 340);
                statusRight.SetBounds(statusBar.Width - 300, 0, 288, 26);
            };

            header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 48;
            header.BackColor = Palette.HeaderBg;
            header.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Palette.Border))
                    e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            btnPlay = MakeHeaderButton(IconKind.Play, Lang.T("试听", "Preview"), 84);
            btnPlay.Click += delegate
            {
                SoundItem it = soundList.SelectedItem;
                if (it == null) SetStatus(Lang.T("请先在列表里选中一个音效", "Select a sound in the list first"));
                else PlayItem(it);
            };
            header.Controls.Add(btnPlay);

            btnStop = MakeHeaderButton(IconKind.Stop, Lang.T("全停", "Stop all"), 78);
            btnStop.Click += delegate
            {
                AudioEngine.StopAll();
                soundList.Invalidate();
                hotbar.Invalidate();
                SetStatus(Lang.T("已停止全部正在播放的音效", "Stopped all playing sounds"));
            };
            header.Controls.Add(btnStop);

            btnImport = MakeHeaderButton(IconKind.Add, Lang.T("导入", "Import"), 78);
            btnImport.Click += delegate { DoImport(); };
            header.Controls.Add(btnImport);

            btnRemove = MakeHeaderButton(IconKind.Remove, Lang.T("移除", "Remove"), 78);
            btnRemove.Click += delegate { RemoveSelected(); };
            header.Controls.Add(btnRemove);

            btnSettings = MakeHeaderButton(IconKind.Gear, Lang.T("设置", "Settings"), 82);
            btnSettings.Click += delegate { ShowSettings(); };
            header.Controls.Add(btnSettings);

            // 搜索框
            searchWrap = new Panel();
            searchWrap.BackColor = Palette.HeaderBg;
            searchWrap.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, searchWrap.Width - 1, searchWrap.Height - 1);
                Gfx.FillRound(g, r, 6, Palette.InputBg);
                Gfx.StrokeRound(g, r, 6, Palette.Border, 1f);
                using (SolidBrush b = new SolidBrush(Palette.Faint))
                using (Pen p = new Pen(Palette.Faint, 1.4f))
                {
                    Rectangle cr = new Rectangle(9, searchWrap.Height / 2 - 5, 8, 8);
                    using (GraphicsPath path = Gfx.Round(cr, 4)) g.DrawPath(p, path);
                    g.DrawLine(p, 17, searchWrap.Height / 2 + 1, 21, searchWrap.Height / 2 + 5);
                }
            };
            header.Controls.Add(searchWrap);

            searchBox = new TextBox();
            searchBox.BorderStyle = BorderStyle.None;
            searchBox.BackColor = Palette.InputBg;
            searchBox.ForeColor = Palette.Text;
            searchBox.Font = new Font("Microsoft YaHei UI", 9.5F);
            searchBox.TextChanged += delegate
            {
                filterText = searchBox.Text.Trim();
                searchHint.Visible = filterText.Length == 0;
                RefreshAll();
            };
            searchWrap.Controls.Add(searchBox);

            searchHint = new Label();
            searchHint.Text = Lang.T("搜索音效", "Search sounds");
            searchHint.ForeColor = Palette.Faint;
            searchHint.BackColor = Palette.InputBg;
            searchHint.Font = new Font("Microsoft YaHei UI", 9F);
            searchHint.AutoSize = true;
            searchHint.Click += delegate { searchBox.Focus(); };
            searchWrap.Controls.Add(searchHint);
            searchHint.BringToFront();

            // 音量
            lblVolume = new Label();
            lblVolume.Text = Lang.T("音量 80", "Volume 80");
            lblVolume.AutoSize = false;
            lblVolume.TextAlign = ContentAlignment.MiddleRight;
            lblVolume.ForeColor = Palette.Dim;
            lblVolume.Font = new Font("Microsoft YaHei UI", 8.5F);
            lblVolume.BackColor = Palette.HeaderBg;
            header.Controls.Add(lblVolume);

            trackVolume = new VolumeSlider();
            trackVolume.Value = 80;
            trackVolume.ValueChanged += delegate
            {
                AudioEngine.Volume = trackVolume.Value;
                lblVolume.Text = Lang.T("音量 ", "Volume ") + trackVolume.Value;
            };
            header.Controls.Add(trackVolume);

            header.Resize += delegate { LayoutHeader(); };

            Controls.Add(main);
            Controls.Add(statusBar);
            Controls.Add(header);

            LayoutHeader();

            uiTimer = new System.Windows.Forms.Timer();
            uiTimer.Interval = 150;
            uiTimer.Tick += delegate { TickUpdate(); };
            uiTimer.Start();
        }

        private IconButton MakeHeaderButton(IconKind kind, string caption, int width)
        {
            IconButton b = new IconButton();
            b.Kind = kind;
            b.Caption = caption;
            b.Size = new Size(width, 32);
            b.Location = new Point(0, 8);
            return b;
        }

        private void LayoutHeader()
        {
            if (header == null) return;
            int x = 10;
            int y = (header.Height - 32) / 2;
            IconButton[] lefts = new IconButton[] { btnPlay, btnStop, btnImport, btnRemove };
            foreach (IconButton b in lefts)
            {
                if (b == null) continue;
                b.Location = new Point(x, y);
                x += b.Width + 6;
            }
            x += 8;

            int right = header.ClientSize.Width - 12;

            // 设置放在右上角，音量条排在它左边
            if (btnSettings != null)
            {
                btnSettings.Location = new Point(right - btnSettings.Width, y);
                right -= btnSettings.Width + 12;
            }

            if (trackVolume != null)
            {
                trackVolume.SetBounds(right - 108, y + 5, 108, 22);
                right -= 108 + 4;
            }
            if (lblVolume != null)
            {
                lblVolume.SetBounds(right - 64, y, 64, 32);
                right -= 64 + 10;
            }

            if (searchWrap != null)
            {
                int sw = Math.Max(140, Math.Min(240, right - x - 10));
                searchWrap.SetBounds(x, y + 1, sw, 30);
                searchBox.SetBounds(28, 6, sw - 40, 20);
                searchHint.Location = new Point(30, 7);
            }
        }

        private void TickUpdate()
        {
            // 先处理播放时长限制（窗口藏在托盘里也要生效）
            AudioEngine.CheckLimits();
            if (!Visible) return;

            // 播放状态变化时才重绘（也顺带把到点停下的绿条刷掉）
            bool changed = false;
            foreach (SoundItem it in items)
            {
                bool now = AudioEngine.IsPlaying(it.Id);
                bool before;
                if (!playState.TryGetValue(it.Id, out before) || before != now)
                {
                    playState[it.Id] = now;
                    changed = true;
                }
            }
            if (changed)
            {
                soundList.Invalidate();
                hotbar.Invalidate();
            }

            // 后台补时长（每次一个，避免卡顿）
            foreach (SoundItem it in items)
            {
                if (it.Seconds >= 0) continue;
                if (AudioEngine.IsPlaying(it.Id)) continue;
                if (!File.Exists(it.FilePath))
                {
                    it.Seconds = 0;
                    continue;
                }
                it.Seconds = DurationReader.Read(it.FilePath);
                if (it.Seconds < 0) it.Seconds = 0;
                soundList.Invalidate();
                break;
            }
        }

        // ---------------- 刷新 ----------------

        private void RefreshAll()
        {
            List<SoundItem> shown = new List<SoundItem>();
            foreach (SoundItem it in items)
            {
                if (!string.Equals(it.Group, currentGroup, StringComparison.OrdinalIgnoreCase)) continue;
                if (filterText.Length > 0 && it.Name.IndexOf(filterText, StringComparison.OrdinalIgnoreCase) < 0) continue;
                shown.Add(it);
            }
            soundList.SetItems(shown);
            hotbar.SetItems(shown);
            RefreshGroupsOnly();
        }

        private void RefreshGroupsOnly()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (string g in groupList) counts[g] = CountInGroup(g);
            sidebar.SetData(groupList, currentGroup, counts);
            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            int total = CountInGroup(currentGroup);
            int selCount = soundList.SelectedItems.Count;
            string s = currentGroup + "   ·   " + total + Lang.T(" 个音效", " sounds");
            if (filterText.Length > 0) s += Lang.T("（筛选后 ", " (filtered: ") + soundList.Count + Lang.T(" 个）", ")");
            if (selCount > 0) s += Lang.T("   ·   已选 ", "   ·   selected ") + selCount;
            statusLeft.Text = "  " + s;
        }

        private void SetStatus(string text)
        {
            statusLeft.Text = "  " + text;
        }

        // ---------------- 托盘 ----------------

        private void BuildTray()
        {
            trayMenu = new ContextMenuStrip();
            tray = new NotifyIcon();
            tray.Text = Lang.T("音效板 SoundBoard", "SoundBoard");
            tray.Icon = this.Icon != null ? this.Icon : SystemIcons.Application;
            tray.ContextMenuStrip = trayMenu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowFromTray(); };
            tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowFromTray();
            };
            RebuildTrayMenu();
        }

        private void RebuildTrayMenu()
        {
            if (trayMenu == null) return;
            trayMenu.Items.Clear();

            ToolStripMenuItem miOpen = new ToolStripMenuItem(Lang.T("打开音效板", "Open SoundBoard"));
            miOpen.Font = new Font(trayMenu.Font, FontStyle.Bold);
            miOpen.Click += delegate { ShowFromTray(); };
            trayMenu.Items.Add(miOpen);

            ToolStripMenuItem miStop = new ToolStripMenuItem(Lang.T("全部停止", "Stop all"));
            miStop.Click += delegate { AudioEngine.StopAll(); };
            trayMenu.Items.Add(miStop);

            ToolStripMenuItem miGroups = new ToolStripMenuItem(Lang.T("切换分组", "Next group"));
            foreach (string g in groupList)
            {
                string captured = g;
                int count = CountInGroup(g);
                ToolStripMenuItem one = new ToolStripMenuItem(g + Lang.T("（", "(") + count + Lang.T("）", ")"));
                one.Checked = (g == currentGroup);
                one.Click += delegate { ShowFromTray(); SwitchGroup(captured); };
                miGroups.DropDownItems.Add(one);
            }
            trayMenu.Items.Add(miGroups);
            trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miWheel = new ToolStripMenuItem(Lang.T("设置…", "Settings…"));
            miWheel.Click += delegate { ShowFromTray(); ShowSettings(); };
            trayMenu.Items.Add(miWheel);

            trayMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem miExit = new ToolStripMenuItem(Lang.T("退出", "Exit"));
            miExit.Click += delegate { ExitApp(); };
            trayMenu.Items.Add(miExit);
        }

        private void HideToTray()
        {
            Hide();
            if (tray != null && !trayTipShown)
            {
                trayTipShown = true;
                tray.ShowBalloonTip(1200, Lang.T("音效板仍在运行", "SoundBoard is still running"), Lang.T("已收起到托盘，热键照常有效。双击图标可重新打开。", "Minimized to the tray; hotkeys still work. Double-click the icon to reopen."), ToolTipIcon.Info);
            }
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void ExitApp()
        {
            reallyClosing = true;
            Close();
            Application.Exit();
        }

        // ---------------- 开机自启 ----------------

        private bool IsAutoStart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RUN_KEY, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(RUN_NAME);
                    if (v == null) return false;
                    string s = v.ToString().Trim();
                    return string.Equals(s, "\"" + Application.ExecutablePath + "\"", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        private void SetAutoStart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RUN_KEY, true))
                {
                    if (k == null)
                    {
                        MessageBox.Show(Lang.T("无法访问开机启动项（当前用户权限不足）。", "Cannot access the startup entry (insufficient permissions)."), Lang.T("音效板", "SoundBoard"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (on) k.SetValue(RUN_NAME, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(RUN_NAME, false);
                }
                SetStatus(on ? Lang.T("已开启开机自启（下次登录 Windows 会自动启动音效板）", "Run at startup enabled (SoundBoard will start on your next Windows sign-in)") : Lang.T("已关闭开机自启", "Run at startup disabled"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("设置开机自启失败：", "Failed to change the startup entry: ") + ex.Message, Lang.T("音效板", "SoundBoard"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------------- 分组 ----------------

        private int CountInGroup(string g)
        {
            int n = 0;
            foreach (SoundItem it in items)
            {
                if (string.Equals(it.Group, g, StringComparison.OrdinalIgnoreCase)) n++;
            }
            return n;
        }

        private int IndexOfGroup(string g)
        {
            for (int i = 0; i < groupList.Count; i++)
            {
                if (string.Equals(groupList[i], g, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private void SwitchGroup(string g)
        {
            if (g == null) return;
            if (string.Equals(g, currentGroup, StringComparison.OrdinalIgnoreCase))
            {
                RefreshGroupsOnly();
                return;
            }
            UnregisterAll();
            currentGroup = g;
            if (IndexOfGroup(g) < 0) groupList.Add(g);
            RefreshAll();
            SaveConfig();
            string fail = RegisterAll();
            int total = CountInGroup(g);
            if (fail != null) SetStatus(Lang.T("已切换到「", "Switched to “") + g + "」（" + total + Lang.T(" 个音效），但有热键未能注册：", " sounds), but some hotkeys could not be registered: ") + fail);
            else SetStatus(Lang.T("已切换到「", "Switched to “") + g + "」（" + total + Lang.T(" 个音效），当前只响应这一组的热键", " sounds); only this group's hotkeys are active"));
            RebuildTrayMenu();
        }

        private void NewGroup()
        {
            string name = TextInputDialog.AskText(this, Lang.T("新建分组", "New group"), Lang.T("给新分组起个名字（比如：游戏、直播、日常）：", "Name the new group (e.g. Games, Streaming, Daily):"), "");
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            if (name.IndexOf('\t') >= 0) name = name.Replace("\t", " ");
            if (IndexOfGroup(name) >= 0)
            {
                SwitchGroup(name);
                return;
            }
            groupList.Add(name);
            SwitchGroup(name);
            SetStatus(Lang.T("已新建并切换到「", "Created and switched to “") + name + Lang.T("」分组，之后导入的音效会放进这个组", "”; imported sounds will go into it"));
        }

        private void RenameGroup(string target)
        {
            string name = TextInputDialog.AskText(this, Lang.T("重命名分组", "Rename group"), Lang.T("新的分组名称：", "New group name:"), target);
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0 || string.Equals(name, target, StringComparison.OrdinalIgnoreCase)) return;
            if (name.IndexOf('\t') >= 0) name = name.Replace("\t", " ");
            if (IndexOfGroup(name) >= 0)
            {
                SetStatus(Lang.T("已存在同名分组：", "A group with that name already exists: ") + name);
                return;
            }
            int idx = IndexOfGroup(target);
            if (idx >= 0) groupList[idx] = name;
            foreach (SoundItem it in items)
            {
                if (string.Equals(it.Group, target, StringComparison.OrdinalIgnoreCase)) it.Group = name;
            }
            if (string.Equals(currentGroup, target, StringComparison.OrdinalIgnoreCase)) currentGroup = name;
            RefreshAll();
            SaveConfig();
            RebuildTrayMenu();
            SetStatus(Lang.T("分组「", "Group “") + target + Lang.T("」已改名为「", "” renamed to “") + name + Lang.T("」", "”"));
        }

        private void DeleteGroup(string target)
        {
            if (groupList.Count <= 1)
            {
                SetStatus(Lang.T("至少要保留一个分组", "Keep at least one group"));
                return;
            }
            int count = CountInGroup(target);
            string msg = Lang.T("确定删除分组「", "Delete group “") + target + Lang.T("」吗？", "”?");
            if (count > 0) msg += Lang.T("\r\n该组内的 ", "\r\nIts ") + count + Lang.T(" 个音效条目也会一并删除（不会删除磁盘上的音频文件）。", " sounds will be removed too (audio files on disk are kept).");
            DialogResult r = MessageBox.Show(msg, Lang.T("删除分组", "Delete group"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (r != DialogResult.OK) return;

            List<SoundItem> toRemove = new List<SoundItem>();
            foreach (SoundItem it in items)
            {
                if (string.Equals(it.Group, target, StringComparison.OrdinalIgnoreCase)) toRemove.Add(it);
            }
            foreach (SoundItem it in toRemove)
            {
                if (it.Vk != 0) UnregisterHotKey(Handle, it.Id);
                AudioEngine.Close(it.Id);
                items.Remove(it);
            }
            int idx = IndexOfGroup(target);
            if (idx >= 0) groupList.RemoveAt(idx);
            if (idx < 0) idx = 0;
            if (idx >= groupList.Count) idx = groupList.Count - 1;
            currentGroup = groupList[idx];
            RefreshAll();
            SaveConfig();
            RegisterAll();
            RebuildTrayMenu();
            SetStatus(Lang.T("已删除分组「", "Deleted group “") + target + Lang.T("」，当前分组：「", "”; current group: “") + currentGroup + Lang.T("」", "”"));
        }

        // ---------------- 导入/移除/播放 ----------------

        private static bool IsSupported(string file)
        {
            string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
            return ext == ".wav" || ext == ".mp3" || ext == ".aiff" || ext == ".aif"
                || ext == ".wma" || ext == ".m4a" || ext == ".flac" || ext == ".aac";
        }

        private void DoImport()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = Lang.T("选择要导入的音效文件（放入当前分组：", "Choose audio files to import (into group: ") + currentGroup + Lang.T("）", ")");
            dlg.Multiselect = true;
            dlg.Filter = Lang.T("音频文件 (*.wav;*.mp3;*.m4a;*.wma;*.flac;*.aiff;*.aac)|*.wav;*.mp3;*.m4a;*.wma;*.flac;*.aiff;*.aac|所有文件 (*.*)|*.*", "Audio files (*.wav;*.mp3;*.m4a;*.wma;*.flac;*.aiff;*.aac)|*.wav;*.mp3;*.m4a;*.wma;*.flac;*.aiff;*.aac|All files (*.*)|*.*");
            DialogResult r = dlg.ShowDialog(this);
            string[] files = dlg.FileNames;
            dlg.Dispose();
            if (r == DialogResult.OK && files.Length > 0) ImportFiles(files);
        }

        private void ImportFiles(string[] files)
        {
            int added = 0;
            List<string> bad = new List<string>();
            foreach (string f in files)
            {
                if (!IsSupported(f))
                {
                    bad.Add(System.IO.Path.GetFileName(f));
                    continue;
                }
                SoundItem it = new SoundItem();
                it.Id = nextId++;
                it.Name = UniqueName(System.IO.Path.GetFileNameWithoutExtension(f));
                it.FilePath = f;
                it.Group = currentGroup;
                it.Mods = 0;
                it.Vk = 0;
                items.Add(it);
                added++;
            }
            RefreshAll();
            SaveConfig();
            RebuildTrayMenu();

            string msg = Lang.T("已导入 ", "Imported ") + added + Lang.T(" 个音频到「", " audio file(s) into “") + currentGroup + Lang.T("」，选中条目后右键选「设置热键」", "”; select an entry and right-click “Set hotkey”");
            if (bad.Count > 0) msg += Lang.T("；已跳过不支持的文件：", "; skipped unsupported files: ") + string.Join(Lang.T("、", ", "), bad.ToArray());
            SetStatus(msg);
        }

        private string UniqueName(string baseName)
        {
            string name = baseName;
            int n = 2;
            while (NameExists(name))
            {
                name = baseName + " (" + n + ")";
                n++;
            }
            return name;
        }

        private bool NameExists(string name)
        {
            foreach (SoundItem it in items)
            {
                if (string.Equals(it.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private void RemoveSelected()
        {
            List<SoundItem> sel = soundList.SelectedItems;
            if (sel.Count == 0)
            {
                SetStatus(Lang.T("请先在列表里选中要移除的音效", "Select the sounds to remove first"));
                return;
            }
            foreach (SoundItem it in sel)
            {
                if (it.Vk != 0) UnregisterHotKey(Handle, it.Id);
                AudioEngine.Close(it.Id);
                items.Remove(it);
            }
            RefreshAll();
            SaveConfig();
            RegisterAll();
            RebuildTrayMenu();
            SetStatus(Lang.T("已移除 ", "Removed ") + sel.Count + Lang.T(" 个音效", " sounds"));
        }

        private void PlayItem(SoundItem it)
        {
            if (it == null) return;
            if (!File.Exists(it.FilePath))
            {
                SetStatus(Lang.T("文件不存在（可能被移动或删除）：", "File not found (it may have been moved or deleted): ") + it.FilePath);
                return;
            }
            if (AudioEngine.Play(it.Id, it.FilePath, it.LimitSeconds))
            {
                string extra = it.LimitSeconds > 0 ? Lang.T("（只播前 ", " (first ") + it.LimitSeconds + Lang.T(" 秒）", " s)") : "";
                SetStatus(Lang.T("▶ 正在播放：", "▶ Playing: ") + it.Name + extra);
                soundList.Invalidate();
                hotbar.Invalidate();
            }
            else SetStatus(Lang.T("播放失败：", "Playback failed: ") + it.Name + Lang.T("（格式不被系统支持，建议先转成 mp3）", " (format not supported by the system; convert it to mp3 first)"));
        }

        private void StopItem(SoundItem it)
        {
            if (it == null) return;
            if (!AudioEngine.IsPlaying(it.Id))
            {
                SetStatus(Lang.T("「", "“") + it.Name + Lang.T("」当前没有在播放", "” is not playing"));
                return;
            }
            AudioEngine.Stop(it.Id);
            playState[it.Id] = false;
            SetStatus(Lang.T("■ 已停止：", "■ Stopped: ") + it.Name + Lang.T("（其它正在响的音效不受影响）", " (other playing sounds are unaffected)"));
            soundList.Invalidate();
            hotbar.Invalidate();
        }

        // ---------------- 轮盘 ----------------

        private void OnGlobalKey(int vk, bool down)
        {
            if (wheelVk == 0) return;
            int key = HotkeyUtil.NormVk(vk);
            int target = HotkeyUtil.NormVk(wheelVk);

            if (down)
            {
                if (key == target)
                {
                    // 字母/数字这类键按住会不停发「重复按下」，重复事件不能再重启计时，
                    // 否则轮盘永远等不到 0.2 秒。（用时间差判断，间隔极短才算重复）
                    int nowTick = Environment.TickCount;
                    if (wheelKeyHeld && unchecked(nowTick - wheelLastDown) < 60)
                    {
                        // 自动重复：只刷新时刻，绝不重启计时
                        wheelLastDown = nowTick;
                        return;
                    }
                    wheelLastDown = nowTick;
                    wheelKeyHeld = true;
                    if (wheelState == 2) return;
                    wheelFromPad = false;
                    wheelState = 1;
                    wheelDelay.Stop();
                    wheelDelay.Start();
                }
                else if (wheelState == 1 || wheelState == 2)
                {
                    // 按住轮盘键期间又按了别的键 —— 当成组合键操作，取消轮盘
                    wheelDelay.Stop();
                    CloseWheel();
                    wheelState = 3;
                }
                return;
            }

            if (key != target) return;
            wheelKeyHeld = false;
            if (wheelState == 2) FinishWheel();
            else if (wheelState == 1 || wheelState == 3)
            {
                wheelDelay.Stop();
                wheelState = 0;
            }
        }

        private int SlotCount()
        {
            int n = wheelSlots;
            if (n < 2) n = 2;
            if (n > 8) n = 8;
            return n;
        }

        // 按「用户指定的格位优先、其余自动顺序填充」排出一盘
        private List<SoundItem> BuildWheelSlots()
        {
            int n = SlotCount();
            int soundSlots = wheelStop ? n - 1 : n;   // 关掉「全停」时，整盘格子都给音效
            List<SoundItem> slots = new List<SoundItem>(n);
            for (int i = 0; i < n; i++) slots.Add(null);

            List<SoundItem> pool = new List<SoundItem>();
            foreach (SoundItem it in items)
                if (string.Equals(it.Group, currentGroup, StringComparison.OrdinalIgnoreCase)) pool.Add(it);

            // 1) 先让指定了格位的音效就位
            foreach (SoundItem it in pool)
            {
                if (it.WheelSlot < 0 || it.WheelSlot >= soundSlots) continue;
                if (slots[it.WheelSlot] != null) continue;
                slots[it.WheelSlot] = it;
            }
            // 2) 剩下的按列表顺序填进空着的音效格
            int cursor = 0;
            foreach (SoundItem it in pool)
            {
                if (slots.Contains(it)) continue;
                if (it.WheelSlot == -2) continue;
                while (cursor < soundSlots && slots[cursor] != null) cursor++;
                if (cursor >= soundSlots) break;
                slots[cursor] = it;
                cursor++;
            }
            return slots;
        }

        private void ShowWheel()
        {
            int n = SlotCount();
            List<SoundItem> slots = BuildWheelSlots();
            bool any = false;
            foreach (SoundItem s in slots) if (s != null) { any = true; break; }
            if (!any)
            {
                wheelState = 3;
                SetStatus(Lang.T("轮盘：当前分组「", "Wheel: group “") + currentGroup + Lang.T("」还没有音效", "” has no sounds yet"));
                return;
            }

            CloseWheel();
            wheelItems = slots;
            wheelStopIndex = wheelStop ? n - 1 : -1;
            Point? at = null;
            if (wheelFromPad)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                at = new Point(wa.Left + wa.Width / 2, wa.Top + wa.Height / 2);
            }
            wheel = new WheelForm(HotkeyUtil.KeyName(wheelVk));
            wheel.Prepare(slots, wheelStopIndex, wheelSize, wheelOpacity, at);
            wheel.Show();
            wheelState = 2;
        }

        private void FinishWheel()
        {
            int idx = (wheel != null) ? wheel.CurrentIndex : -1;
            SoundItem picked = null;
            bool stopAll = false;
            bool emptySlot = false;
            if (idx >= 0 && wheelItems != null && idx < wheelItems.Count)
            {
                if (idx == wheelStopIndex) stopAll = true;
                else if (wheelItems[idx] == null) emptySlot = true;
                else picked = wheelItems[idx];
            }
            CloseWheel();
            wheelState = 0;
            if (picked != null) PlayItem(picked);
            else if (stopAll)
            {
                AudioEngine.StopAll();
                soundList.Invalidate();
                hotbar.Invalidate();
                SetStatus(Lang.T("轮盘：已停止全部正在播放的音效", "Wheel: stopped all playing sounds"));
            }
            else if (emptySlot) SetStatus(Lang.T("轮盘：这一格还没有安排音效（右键音效 →「轮盘位置」可指定）", "Wheel: this slot has no sound (right-click a sound → “Wheel slot”)"));
            else SetStatus(Lang.T("轮盘：没有选中（光标在圆心或圆外，未播放）", "Wheel: nothing selected (cursor is at the centre or outside; nothing played)"));
        }

        private void CloseWheel()
        {
            if (wheel == null) return;
            try { wheel.Hide(); wheel.Close(); wheel.Dispose(); }
            catch { }
            wheel = null;
            wheelItems = null;
        }

        // ---------------- 手柄（XInput） ----------------

        private void StartPadTimer()
        {
            padTimer = new System.Windows.Forms.Timer();
            padTimer.Interval = 20;
            padTimer.Tick += delegate { PollPad(); };
            padTimer.Start();
        }

        private void EndPadHold()
        {
            padHeld = false;
            wheelDelay.Stop();
            if (wheelState == 2) FinishWheel();
            else
            {
                CloseWheel();
                if (wheelState == 1 || wheelState == 3) wheelState = 0;
            }
        }

        private void PollPad()
        {
            if (wheelVk == 0 || padButton == 0)
            {
                if (padHeld) EndPadHold();
                return;
            }

            XInput.Gamepad pad = new XInput.Gamepad();
            bool ok = false;
            for (int i = 0; i < 4; i++)
            {
                XInput.Gamepad g;
                if (XInput.GetPad(i, out g))
                {
                    pad = g;
                    ok = true;
                    break;
                }
            }
            if (!ok)
            {
                if (padHeld) EndPadHold();   // 手柄被拔了，当成松手
                return;
            }

            bool down = XInput.IsDown(pad, padButton);

            if (down && !padHeld)
            {
                padHeld = true;
                if (wheelState == 0 || wheelState == 3)
                {
                    wheelFromPad = true;
                    wheelState = 1;
                    wheelDelay.Stop();
                    wheelDelay.Start();
                }
            }
            else if (!down && padHeld)
            {
                EndPadHold();
                return;
            }

            if (wheelState == 2 && wheel != null)
            {
                // 只有手柄唤出的那一盘才由摇杆决定选中格；
                // 键盘唤出的轮盘要留给鼠标，否则插着手柄时鼠标永远选不中
                wheel.PadMode = wheelFromPad;
                if (wheelFromPad) wheel.PadIndex = PadIndexFromStick(pad);
            }
        }

        // 摇杆方向 → 第几格；幅度太小算"没选"
        private int PadIndexFromStick(XInput.Gamepad pad)
        {
            short ax = padStickRight ? pad.RX : pad.LX;
            short ay = padStickRight ? pad.RY : pad.LY;
            double len = Math.Sqrt((double)ax * ax + (double)ay * ay);
            if (len < PAD_STICK_DEAD) return -1;

            int n = (wheelItems != null && wheelItems.Count > 0) ? wheelItems.Count : SlotCount();
            double step = 360.0 / n;
            double ang = Math.Atan2(-(double)ay, (double)ax) * 180.0 / Math.PI;
            double start = -90.0 - step / 2.0;
            double rel = ang - start;
            while (rel < 0) rel += 360;
            while (rel >= 360) rel -= 360;
            int idx = (int)(rel / step);
            if (idx < 0) idx = 0;
            if (idx >= n) idx = n - 1;
            return idx;
        }

        private void UpdateSettingsTip()
        {
            if (btnSettings == null) return;
            string s = (wheelVk == 0)
                ? Lang.T("设置：轮盘已关闭", "Settings: wheel off")
                : Lang.T("设置：轮盘长按 ", "Settings: wheel hold ") + HotkeyUtil.KeyName(wheelVk) + Lang.T("，直径 ", ", size ") + wheelSize + Lang.T(" px，不透明度 ", " px, opacity ") + wheelOpacity + "%";
            tips.SetToolTip(btnSettings, s);
        }

        private void ShowSettings()
        {
            bool autoNow = IsAutoStart();
            SettingsForm dlg = new SettingsForm(wheelVk, wheelSize, wheelOpacity, wheelSlots, wheelStop, autoNow, closeToTray, TopMost, padButton, padStickRight);
            DialogResult r = dlg.ShowDialog(this);
            if (r == DialogResult.OK)
            {
                wheelVk = dlg.WheelVk;
                wheelKeyHeld = false;
                wheelSize = dlg.WheelSize;
                wheelOpacity = dlg.WheelOpacity;
                wheelSlots = dlg.WheelSlots;
                wheelStop = dlg.WheelStop;
                padButton = dlg.PadButton;
                padStickRight = dlg.PadStickRight;
                soundList.WheelSlots = wheelSlots;
                soundList.WheelStop = wheelStop;

                if (dlg.AutoStart != autoNow) SetAutoStart(dlg.AutoStart);
                closeToTray = dlg.CloseToTray;
                TopMost = dlg.TopMostWindow;

                SaveConfig();
                UpdateSettingsTip();
                string padMsg = (padButton == 0)
                    ? Lang.T("手柄已关闭", "Gamepad off")
                    : Lang.T("手柄 ", "Gamepad ") + XInput.ButtonName(padButton) + " + " + (padStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick"));
                string msg = (wheelVk == 0)
                    ? Lang.T("设置已保存（轮盘已关闭）", "Settings saved (wheel off)")
                    : Lang.T("设置已保存：轮盘长按 ", "Settings saved: wheel hold ") + HotkeyUtil.KeyName(wheelVk) + Lang.T("，", ", ") + wheelSlots + Lang.T(" 格", "")
                        + (wheelStop ? "" : Lang.T("（不放全停）", " (no stop-all slot)")) + Lang.T("，直径 ", ", size ")
                        + wheelSize + Lang.T(" px，不透明度 ", " px, opacity ") + wheelOpacity + "%；" + padMsg;
                SetStatus(msg + (closeToTray ? Lang.T("；点关闭收起到托盘", "; close button minimizes to tray") : Lang.T("；点关闭直接退出", "; close button exits")));
            }
            dlg.Dispose();
        }

        private void SetHotkeyForSelected()
        {
            SoundItem it = soundList.SelectedItem;
            if (it == null)
            {
                SetStatus(Lang.T("请先在列表里选中一个音效，再设置热键", "Select a sound in the list first, then set its hotkey"));
                return;
            }
            UnregisterAll();
            HotkeyDialog dlg = new HotkeyDialog(it.Mods, it.Vk);
            DialogResult r = dlg.ShowDialog(this);
            if (r == DialogResult.OK)
            {
                if (dlg.Cleared)
                {
                    it.Mods = 0;
                    it.Vk = 0;
                }
                else
                {
                    it.Mods = dlg.ResultMods;
                    it.Vk = dlg.ResultVk;
                }
            }
            dlg.Dispose();

            RefreshAll();
            SaveConfig();
            string fail = RegisterAll();
            if (fail != null) SetStatus(Lang.T("热键注册失败，已被其它程序占用：", "Hotkey registration failed — already used by another app: ") + fail);
            else if (it.Vk == 0) SetStatus(Lang.T("已清除「", "Cleared the hotkey for “") + it.Name + Lang.T("」的热键", "”"));
            else SetStatus(Lang.T("「", "“") + it.Name + Lang.T("」的热键已设为 ", "” hotkey set to ") + HotkeyUtil.Format(it.Mods, it.Vk) + Lang.T("，在任何软件中都能用", ", works in any app"));
        }

        // ---------------- 热键 ----------------

        private string RegisterAll()
        {
            UnregisterAll();
            List<string> failed = new List<string>();
            foreach (SoundItem it in items)
            {
                if (it.Vk == 0) continue;
                if (!string.Equals(it.Group, currentGroup, StringComparison.OrdinalIgnoreCase)) continue;
                if (!RegisterHotKey(Handle, it.Id, it.Mods | MOD_NOREPEAT, it.Vk))
                    failed.Add(it.Name + Lang.T("（", "(") + HotkeyUtil.Format(it.Mods, it.Vk) + Lang.T("）", ")"));
            }
            if (failed.Count == 0) return null;
            return string.Join(Lang.T("，", ", "), failed.ToArray());
        }

        private void UnregisterAll()
        {
            foreach (SoundItem it in items)
            {
                if (it.Vk != 0) UnregisterHotKey(Handle, it.Id);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Tab))
            {
                CycleGroup(1);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                CycleGroup(-1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void CycleGroup(int dir)
        {
            if (groupList.Count < 2)
            {
                SetStatus(Lang.T("现在只有一个分组，点左下角「新建分组」可以再建一组", "Only one group exists; click “New group” at the bottom-left to add another"));
                return;
            }
            int idx = IndexOfGroup(currentGroup);
            if (idx < 0) idx = 0;
            idx = (idx + dir + groupList.Count) % groupList.Count;
            SwitchGroup(groupList[idx]);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                SoundItem it = FindById(id);
                if (it != null)
                {
                    PlayItem(it);
                    if (Visible && WindowState != FormWindowState.Minimized)
                        soundList.SelectById(it.Id);
                }
                return;
            }
            base.WndProc(ref m);
        }

        private SoundItem FindById(int id)
        {
            foreach (SoundItem it in items)
            {
                if (it.Id == id) return it;
            }
            return null;
        }

        // ---------------- 配置 ----------------

        private static string B64(string s)
        {
            if (s == null) s = "";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        }

        private static string UnB64(string s)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }
            catch { return ""; }
        }

        private void SaveConfig()
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("V2\t" + B64(currentGroup));
                lines.Add("S\t" + (closeToTray ? "1" : "0"));
                lines.Add("W\t" + wheelVk);
                lines.Add("WS\t" + wheelSize);
                lines.Add("WA\t" + wheelOpacity);
                lines.Add("WL\t" + wheelSlots);
                lines.Add("PB\t" + padButton);
                lines.Add("PS\t" + (padStickRight ? "1" : "0"));
                lines.Add("WT\t" + (wheelStop ? "1" : "0"));
                lines.Add("LG\t" + (Lang.En ? "en" : "cn"));
                StringBuilder gline = new StringBuilder("G");
                foreach (string g in groupList) gline.Append("\t" + B64(g));
                lines.Add(gline.ToString());
                foreach (SoundItem it in items)
                {
                    lines.Add(it.Id + "\t" + B64(it.Name) + "\t" + B64(it.FilePath) + "\t" + it.Mods + "\t" + it.Vk
                        + "\t" + B64(it.Group) + "\t" + it.LimitSeconds + "\t" + it.WheelSlot);
                }
                File.WriteAllLines(configPath, lines.ToArray(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                SetStatus(Lang.T("保存配置失败：", "Failed to save settings: ") + ex.Message);
            }
        }

        private void LoadConfig()
        {
            if (!File.Exists(configPath)) return;
            try
            {
                string[] lines = File.ReadAllLines(configPath, Encoding.UTF8);
                foreach (string line in lines)
                {
                    if (line == null || line.Trim().Length == 0) continue;
                    string[] p = line.Split('\t');

                    if (p[0] == "V2")
                    {
                        if (p.Length >= 2) currentGroup = UnB64(p[1]);
                        continue;
                    }
                    if (p[0] == "S")
                    {
                        if (p.Length >= 2) closeToTray = (p[1] == "1");
                        continue;
                    }
                    if (p[0] == "W")
                    {
                        if (p.Length >= 2)
                        {
                            int w;
                            if (int.TryParse(p[1], out w) && w >= 0 && w <= 255)
                            {
                                // 229 = 输入法吞键时误存的假键码，当成没设置，回落到 Alt
                                if (w == 229) w = 0xA4;
                                wheelVk = w;
                            }
                        }
                        continue;
                    }
                    if (p[0] == "WS")
                    {
                        if (p.Length >= 2)
                        {
                            int v;
                            if (int.TryParse(p[1], out v) && v >= 240 && v <= 1400) wheelSize = v;
                        }
                        continue;
                    }
                    if (p[0] == "WA")
                    {
                        if (p.Length >= 2)
                        {
                            int v;
                            if (int.TryParse(p[1], out v) && v >= 30 && v <= 100) wheelOpacity = v;
                        }
                        continue;
                    }
                    if (p[0] == "WL")
                    {
                        if (p.Length >= 2)
                        {
                            int v;
                            if (int.TryParse(p[1], out v) && v >= 2 && v <= 8) wheelSlots = v;
                        }
                        continue;
                    }
                    if (p[0] == "WT")
                    {
                        if (p.Length >= 2) wheelStop = (p[1] == "1");
                        continue;
                    }
                    if (p[0] == "LG")
                    {
                        if (p.Length >= 2) Lang.En = (p[1].Trim() == "en");
                        continue;
                    }
                    if (p[0] == "P")
                    {
                        continue;   // 旧版的手柄总开关，现在由「手柄键 = 0」表示关闭
                    }
                    if (p[0] == "PB")
                    {
                        if (p.Length >= 2)
                        {
                            int v;
                            if (int.TryParse(p[1], out v) && v >= 0 && v <= 0x00030000) padButton = v;
                        }
                        continue;
                    }
                    if (p[0] == "PS")
                    {
                        if (p.Length >= 2) padStickRight = (p[1] == "1");
                        continue;
                    }
                    if (p[0] == "G")
                    {
                        for (int i = 1; i < p.Length; i++)
                        {
                            string g = UnB64(p[i]);
                            if (g.Length > 0 && IndexOfGroup(g) < 0) groupList.Add(g);
                        }
                        continue;
                    }
                    if (p.Length < 5) continue;

                    SoundItem it = new SoundItem();
                    it.Id = int.Parse(p[0]);
                    it.Name = UnB64(p[1]);
                    it.FilePath = UnB64(p[2]);
                    it.Mods = int.Parse(p[3]);
                    it.Vk = int.Parse(p[4]);
                    it.Group = p.Length >= 6 ? UnB64(p[5]) : DEFAULT_GROUP;
                    if (p.Length >= 7)
                    {
                        int lim;
                        if (int.TryParse(p[6], out lim) && lim >= 0 && lim <= 3600) it.LimitSeconds = lim;
                    }
                    if (p.Length >= 8)
                    {
                        int sl;
                        if (int.TryParse(p[7], out sl) && sl >= -2 && sl <= 7) it.WheelSlot = sl;
                    }
                    if (it.Group.Length == 0) it.Group = DEFAULT_GROUP;
                    if (it.Vk != 0 && it.Vk < 8) it.Vk = 0;
                    if (IndexOfGroup(it.Group) < 0) groupList.Add(it.Group);
                    items.Add(it);
                    if (it.Id >= nextId) nextId = it.Id + 1;
                }
                if (groupList.Count == 0) groupList.Add(DEFAULT_GROUP);
                if (IndexOfGroup(currentGroup) < 0) currentGroup = groupList[0];
            }
            catch (Exception ex)
            {
                SetStatus(Lang.T("读取配置失败：", "Failed to read settings: ") + ex.Message);
            }
        }
    }

    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private static Mutex singleMutex;

        [STAThread]
        internal static void Main()
        {
            bool createdNew = true;
            try
            {
                singleMutex = new Mutex(true, "SoundBoard_SingleInstance_9A7F", out createdNew);
            }
            catch { createdNew = true; }

            if (!createdNew)
            {
                MessageBox.Show(Lang.T("音效板已经在运行了（图标在右下角托盘里）。\r\n想打开窗口的话，双击那个托盘图标就行。", "SoundBoard is already running (icon in the tray).\r\nDouble-click the tray icon to open the window."), Lang.T("音效板", "SoundBoard"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AppDomain.CurrentDomain.AssemblyResolve += OnResolve;
            try { SetProcessDPIAware(); }
            catch { }
            try
            {
                Run();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("程序启动失败：", "Startup failed: ") + ex.Message, Lang.T("音效板", "SoundBoard"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Assembly OnResolve(object sender, ResolveEventArgs args)
        {
            if (args.Name.StartsWith("NAudio", StringComparison.OrdinalIgnoreCase))
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NAudio.dll");
                if (s == null) return null;
                byte[] buf = new byte[s.Length];
                int read = 0;
                while (read < buf.Length)
                {
                    int n = s.Read(buf, read, buf.Length - read);
                    if (n <= 0) break;
                    read += n;
                }
                s.Dispose();
                if (read <= 0) return null;
                if (read < buf.Length)
                {
                    byte[] shrunk = new byte[read];
                    Array.Copy(buf, shrunk, read);
                    buf = shrunk;
                }
                return Assembly.Load(buf);
            }
            return null;
        }

        private static void Run()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
