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

// ==================== 版本信息（文件属性里能看到） ====================
[assembly: AssemblyTitle("SoundBoard")]
[assembly: AssemblyDescription("Portable Windows soundboard: global hotkeys, groups, radial wheel, gamepad support")]
[assembly: AssemblyProduct("SoundBoard")]
[assembly: AssemblyCompany("Tsao Zheng")]
[assembly: AssemblyCopyright("Copyright © 2026 Tsao Zheng")]
[assembly: AssemblyVersion("1.5.8.0")]
[assembly: AssemblyFileVersion("1.5.8.0")]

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

    // ==================== 配色（深色 / 浅色，可运行时切换） ====================
    // 语义色集中成一张表：每个键给深色与浅色两个值，切换主题只改这张表。
    // 蓝＝操作/焦点，绿＝正在播放，琥珀＝限时，红＝停止。
#pragma warning disable 649   // 字段由 Apply 通过反射赋值，编译器看不到
    internal static class Palette
    {
        private static Color H(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }

        /// <summary>当前是否深色；只由 Apply 改写。</summary>
        public static bool Dark = true;

        private static readonly Dictionary<string, Color> darkMap = new Dictionary<string, Color>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Color> lightMap = new Dictionary<string, Color>(StringComparer.Ordinal);
        private static Dictionary<string, Color> curMap;

        // —— 表面层次 ——
        public static Color Window, Chrome, HeaderBg, Sidebar, CardBg, CardBg2, InputBg, StatusBg, ListBg;
        public static Color RowAlt, SidebarSel, RowHover, Sel, SelBorder, Playing, PlayingBorder;
        public static Color Slot, SlotHover, SlotPressed, SlotBorder;

        // —— 内容层次 ——
        public static Color Text, Dim, Faint, IconMuted, Border, ControlBorder, BadgeBg, BadgeBorder, BadgeText;

        // —— 操作与状态 ——
        public static Color Accent, AccentFill, AccentHover, AccentPressed, AccentText, AccentDim;
        public static Color PlayText, Warning, Danger, StopFill, StopFillHot, StopText, BtnHover, BtnDown;

        // —— 控件细节（原本写死在绘制代码里，现在也进表） ——
        public static Color PrimaryBottom, PrimaryEdge, RingOnAccent, Divider, GroupRowBg;
        public static Color PlayGlyphHover, PlayCircleOn, PlayCircleOff;
        public static Color KeycapTop, KeycapTopHot, KeycapBottom, KeycapBottomHot, KeycapBg, KeycapSelBg;
        public static Color EmptyCircle, TrackBg, ShadowStrong, ShadowSoft, TickText;
        public static Color BtnTop, BtnTopHover, BtnBottom, BtnBottomHover, BtnBottomActive, BtnBorderHover;
        public static Color WheelStopFill, WheelEmptyFill, WheelSeam, WheelHotEdge;
        public static Color InputTop, InputBorderHover;
        public static Color SwitchTrack, SwitchTrackHover, SwitchBorderOff;
        public static Color BrandTop, BrandBottom, BrandEdge;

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

        static Palette()
        {
            Apply(true);
        }

        public static void Apply(bool dark)
        {
            Dark = dark;
            darkMap.Clear();
            lightMap.Clear();
            curMap = dark ? darkMap : lightMap;

            // —— 表面层次 ——
            Set("Window", 0x111216, 0xF2F2F7);
            Set("Chrome", 0x191A20, 0xFFFFFF);
            Set("HeaderBg", 0x191A20, 0xFFFFFF);
            Set("Sidebar", 0x191A20, 0xF0F0F4);
            Set("CardBg", 0x1D1F26, 0xFFFFFF);
            Set("CardBg2", 0x1B1D24, 0xF7F7FA);
            Set("InputBg", 0x111217, 0xFFFFFF);
            Set("StatusBg", 0x111216, 0xF2F2F7);
            Set("ListBg", 0x111216, 0xF2F2F7);
            Set("RowAlt", 0x20222A, 0xF9F9FB);
            Set("SidebarSel", 0x2A2E3A, 0xE3E3E9);
            Set("RowHover", 0x252832, 0xF4F4F8);
            Set("Sel", 0x173758, 0xDCEBFF);
            Set("SelBorder", 0x2E6298, 0xA9CDF7);
            Set("Playing", 0x123A29, 0xDDF6E6);
            Set("PlayingBorder", 0x2A9864, 0x74CE9B);
            Set("Slot", 0x272A34, 0xEFEFF4);
            Set("SlotHover", 0x303441, 0xE6E6ED);
            Set("SlotPressed", 0x20232C, 0xD9D9E1);
            Set("SlotBorder", 0x383C4A, 0xD7D7DF);

            // —— 内容层次 ——
            Set("Text", 0xF5F5F7, 0x1C1C1E);
            Set("Dim", 0xC3C5CF, 0x3C3C43);
            Set("Faint", 0xA2A5B3, 0x6E6E73);
            Set("IconMuted", 0x8D91A1, 0x8A8A8E);
            Set("Border", 0x30333D, 0xDCDCE2);
            Set("ControlBorder", 0x444856, 0xC9C9D2);
            Set("BadgeBg", 0x2C303B, 0xF0F0F5);
            Set("BadgeBorder", 0x4A5060, 0xD2D2DB);
            Set("BadgeText", 0xE6EBF5, 0x3A3A3C);

            // —— 操作与状态 ——
            Set("Accent", 0x0A84FF, 0x007AFF);
            Set("AccentFill", 0x0A6ADA, 0x0071E3);
            Set("AccentHover", 0x0B70DE, 0x0063C6);
            Set("AccentPressed", 0x085DBE, 0x0057AE);
            Set("AccentText", 0x6CB8FF, 0x0A66D0);
            Set("AccentDim", 0x1D3B5E, 0xD6E7FF);
            Set("PlayText", 0x45DF86, 0x0F7B43);
            Set("Warning", 0xFFC266, 0x9A5B00);
            Set("Danger", 0xFF6961, 0xC1272D);
            Set("StopFill", 0xC9343C, 0xD9363E);
            Set("StopFillHot", 0xD9424B, 0xC22A32);
            Set("StopText", 0xFFE1DE, 0xFFF3F2);
            Set("BtnHover", 0x2A2D38, 0xEDEDF3);
            Set("BtnDown", 0x20232C, 0xE1E1E8);

            // —— 控件细节 ——
            Set("PrimaryBottom", 0x0960C6, 0x0068D6);
            Set("PrimaryEdge", Color.FromArgb(70, 255, 255, 255), Color.FromArgb(28, 0, 0, 0));
            Set("RingOnAccent", Color.FromArgb(230, 255, 255, 255), Color.FromArgb(230, 255, 255, 255));
            Set("Divider", 0x2E323D, 0xE6E6EC);
            Set("GroupRowBg", 0x2A2D38, 0xF0F0F4);
            Set("PlayGlyphHover", 0x6FEFA2, 0x0A6B3A);
            Set("PlayCircleOn", 0x234E7C, 0xD6E7FF);
            Set("PlayCircleOff", 0x2D313D, 0xE6E6EE);
            Set("KeycapTop", 0x313644, 0xF2F2F7);
            Set("KeycapTopHot", 0x3A4152, 0xF7F7FC);
            Set("KeycapBottom", 0x262A36, 0xEBEBF1);
            Set("KeycapBottomHot", 0x303748, 0xEFEFF5);
            Set("KeycapBg", 0x252833, 0xF4F4F9);
            Set("KeycapSelBg", 0x1D446C, 0xDCEBFF);
            Set("EmptyCircle", 0x262A36, 0xEAEAF0);
            Set("TrackBg", 0x383D4B, 0xE3E3E9);
            Set("ShadowStrong", Color.FromArgb(95, 0, 0, 0), Color.FromArgb(38, 0, 0, 0));
            Set("ShadowSoft", Color.FromArgb(70, 0, 0, 0), Color.FromArgb(30, 0, 0, 0));
            Set("TickText", 0x565C6E, 0x86868B);
            Set("BtnTop", 0x2B2F3B, 0xF5F5FA);
            Set("BtnTopHover", 0x3A4050, 0xEAEAF0);
            Set("BtnBottom", 0x232732, 0xE9E9EF);
            Set("BtnBottomHover", 0x303544, 0xE0E0E8);
            Set("BtnBottomActive", 0x1F232E, 0xDCDCE4);
            Set("BtnBorderHover", 0x59647C, 0xBCBCC7);
            Set("WheelStopFill", 0x3D1B21, 0xC8282E);
            Set("WheelEmptyFill", 0x171920, 0xF1F1F6);
            Set("WheelSeam", 0x333745, 0xFAFAFC);
            Set("WheelHotEdge", Color.FromArgb(100, 255, 255, 255), Color.FromArgb(90, 0, 0, 0));
            Set("InputTop", 0x13161E, 0xF6F6FB);
            Set("InputBorderHover", 0x56627C, 0xB9B9C4);
            Set("SwitchTrack", 0x3F4556, 0xACACB8);
            Set("SwitchTrackHover", 0x4D5467, 0xBABAC6);
            Set("SwitchBorderOff", 0x5F657A, 0xC4C4CE);
            Set("BrandTop", 0x0A84FF, 0x0A84FF);
            Set("BrandBottom", 0x4354EB, 0x4354EB);
            Set("BrandEdge", Color.FromArgb(75, 255, 255, 255), Color.FromArgb(75, 255, 255, 255));
        }

        private static void Set(string key, int darkRgb, int lightRgb)
        {
            Set(key, H(darkRgb), H(lightRgb));
        }

        private static void Set(string key, Color darkColor, Color lightColor)
        {
            darkMap[key] = darkColor;
            lightMap[key] = lightColor;
            FieldInfo f = typeof(Palette).GetField(key, BindingFlags.Public | BindingFlags.Static);
            if (f != null) f.SetValue(null, Dark ? darkColor : lightColor);
        }

        /// <summary>把一个颜色还原成语义键（找不到就返回 null）。</summary>
        public static string NameOf(Color c)
        {
            int a = c.ToArgb();
            if (curMap != null)
            {
                foreach (KeyValuePair<string, Color> kv in curMap)
                    if (kv.Value.ToArgb() == a) return kv.Key;
            }
            return null;
        }

        /// <summary>按语义键取指定主题下的颜色。</summary>
        public static Color ValueOf(string key, bool dark)
        {
            Color v;
            Dictionary<string, Color> m = dark ? darkMap : lightMap;
            if (m != null && key != null && m.TryGetValue(key, out v)) return v;
            return Color.Empty;
        }
    }
#pragma warning restore 649

    // ==================== 主题 ====================
    internal static class Theme
    {
        public const string DarkName = "dark";
        public const string LightName = "light";
        public const string SystemName = "system";

        public static string Mode = DarkName;

        // 界面构建前就要定好主题，所以直接读配置文件里的 TH 行
        public static void ReadFrom(string path)
        {
            Mode = DarkName;
            try
            {
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (line != null && line.StartsWith("TH\t"))
                    {
                        string v = line.Substring(3).Trim();
                        if (v == DarkName || v == LightName || v == SystemName) Mode = v;
                        return;
                    }
                }
            }
            catch { }
        }

        public static bool SystemPrefersDark()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k == null) return true;
                    object v = k.GetValue("AppsUseLightTheme");
                    if (v is int) return ((int)v) == 0;
                    return true;
                }
            }
            catch { return true; }
        }

        public static bool EffectiveDark
        {
            get
            {
                if (Mode == LightName) return false;
                if (Mode == DarkName) return true;
                return SystemPrefersDark();
            }
        }

        public static void Apply()
        {
            Palette.Apply(EffectiveDark);
        }

        public static string DisplayName(string mode)
        {
            if (mode == LightName) return Lang.T("浅色", "Light");
            if (mode == SystemName) return Lang.T("跟随系统", "System");
            return Lang.T("深色", "Dark");
        }
    }

    // ==================== 主题刷新 ====================
    // 语义色变了以后，把已有窗体上“构造时定下颜色”的控件按语义键重新着色。
    internal static class ThemeRefresh
    {
        private static readonly List<object[]> plan = new List<object[]>();

        public static void All()
        {
            try
            {
                plan.Clear();
                List<Form> forms = new List<Form>();
                foreach (Form f in Application.OpenForms) forms.Add(f);
                foreach (Form f in forms)
                {
                    if (f == null || f.IsDisposed) continue;
                    Collect(f);
                }

                Theme.Apply();

                for (int i = 0; i < plan.Count; i++)
                {
                    Control c = (Control)plan[i][0];
                    string fk = (string)plan[i][1];
                    string bk = (string)plan[i][2];
                    if (c == null || c.IsDisposed) continue;
                    try
                    {
                        if (fk != null)
                        {
                            Color v = Palette.ValueOf(fk, Palette.Dark);
                            if (v != Color.Empty) c.ForeColor = v;
                        }
                        if (bk != null)
                        {
                            Color v = Palette.ValueOf(bk, Palette.Dark);
                            if (v != Color.Empty) c.BackColor = v;
                        }
                    }
                    catch { }
                }

                foreach (Form f in forms)
                {
                    if (f == null || f.IsDisposed) continue;
                    try { DarkTitle.Apply(f.Handle); } catch { }
                    f.Invalidate(true);
                    f.Refresh();
                }
            }
            catch { }
            finally
            {
                plan.Clear();
            }
        }

        private static void Collect(Control c)
        {
            plan.Add(new object[] { c, Palette.NameOf(c.ForeColor), Palette.NameOf(c.BackColor) });
            foreach (Control child in c.Controls) Collect(child);
        }
    }

    // ==================== 字体 ====================
    // 跟随系统：中文用微软雅黑 UI，英文用 Segoe UI；数据与快捷键用 Consolas。
    // 字号层级对应桌面端：主内容 10.5pt、强调 10F Bold、辅助 9.5pt、说明 9pt。
    internal static class Fonts
    {
        public static readonly string UiFamily = Lang.En ? "Segoe UI" : "Microsoft YaHei UI";
        public static readonly Font AppTitle       = new Font("Segoe UI", 12F, FontStyle.Bold);
        public static readonly Font Body           = new Font(UiFamily, 10.5F);
        public static readonly Font BodyStrong     = new Font(UiFamily, 10.5F, FontStyle.Bold);
        public static readonly Font Label          = new Font(UiFamily, 10F, FontStyle.Bold);
        public static readonly Font Secondary      = new Font(UiFamily, 9.5F);
        public static readonly Font SecondaryStrong= new Font(UiFamily, 9.5F, FontStyle.Bold);
        public static readonly Font Caption        = new Font(UiFamily, 9F);
        public static readonly Font CaptionStrong  = new Font(UiFamily, 9F, FontStyle.Bold);
        public static readonly Font Section        = new Font(UiFamily, 10.5F, FontStyle.Bold);
        public static readonly Font Numeric        = new Font("Consolas", 10F);
        public static readonly Font NumericSmall   = new Font("Consolas", 9F);
        public static readonly Font Keycap         = new Font("Consolas", 9F, FontStyle.Bold);
        public static readonly Font Value          = new Font("Consolas", 10F, FontStyle.Bold);
        public static readonly Font InputValue     = new Font(UiFamily, 11F, FontStyle.Bold);
        public static readonly Font DialogTitle    = new Font(UiFamily, 15F, FontStyle.Bold);
        public static readonly Font DialogKey      = new Font("Consolas", 18F, FontStyle.Bold);
        public static readonly Font WheelName      = new Font(UiFamily, 11F, FontStyle.Bold);
        public static readonly Font WheelNameHot   = new Font(UiFamily, 12F, FontStyle.Bold);
    }

    // 按给定宽度量出文字换行后实际需要多高，避免对话框里的说明被裁剪。
    internal static class TextMeasure
    {
        public static int Height(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            Size s = TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            return s.Height + 4;
        }

        public static int Width(string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            Size s = TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return s.Width;
        }
    }

    // Windows“显示动画”关闭时，用静态电平条替代持续的播放动画。
    internal static class UiPreferences
    {
        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint flags);

        public static readonly bool ReduceMotion = ReadReduceMotion();

        private static bool ReadReduceMotion()
        {
            try
            {
                bool enabled = true;
                if (SystemParametersInfo(0x1042, 0, ref enabled, 0)) return !enabled; // SPI_GETCLIENTAREAANIMATION
            }
            catch { }
            return false;
        }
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

        public static void FillRoundGradient(Graphics g, Rectangle r, int radius, Color top, Color bottom)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(r, top, bottom, LinearGradientMode.Vertical))
            {
                b.WrapMode = WrapMode.TileFlipXY;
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
        public bool Primary = false;
        private string caption = "";
        public string Caption
        {
            get { return caption; }
            set
            {
                string v = value ?? "";
                if (caption == v) return;
                caption = v;
                AccessibleName = caption;
                Invalidate();
            }
        }
        private bool hover = false;
        private bool down = false;
        private bool keyboardDown = false;

        public IconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.Chrome;
            Font = Fonts.SecondaryStrong;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new IconAccessibleObject(this);
        }

        public void ActivateFromAccessibility()
        {
            if (Enabled) OnClick(EventArgs.Empty);
        }

        private class IconAccessibleObject : ControlAccessibleObject
        {
            private readonly IconButton owner;
            public IconAccessibleObject(IconButton owner) : base(owner) { this.owner = owner; }
            public override string DefaultAction { get { return Lang.T("按下", "Press"); } }
            public override void DoDefaultAction() { owner.ActivateFromAccessibility(); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                down = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { keyboardDown = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && Enabled)
            {
                if (!keyboardDown)
                {
                    keyboardDown = true;
                    Invalidate();
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && keyboardDown)
            {
                keyboardDown = false;
                Invalidate();
                if (Enabled) OnClick(EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            bool active = (down || keyboardDown) && Enabled;
            Color fg;
            if (Primary)
            {
                Color top = active ? Palette.AccentPressed : (hover ? Palette.AccentHover : Palette.AccentFill);
                Color bottom = active ? Palette.AccentPressed : (hover ? Palette.AccentFill : Palette.PrimaryBottom);
                Gfx.FillRoundGradient(g, r, 10, top, bottom);
                using (Pen edge = new Pen(Palette.PrimaryEdge, 1f))
                using (GraphicsPath edgePath = Gfx.Round(new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), 10))
                    g.DrawPath(edge, edgePath);
                fg = Color.White;
            }
            else if (Toggled)
            {
                Gfx.FillRound(g, r, 10, Palette.AccentDim);
                Gfx.StrokeRound(g, r, 10, Palette.Accent, 1f);
                fg = Palette.AccentText;
            }
            else
            {
                if (active) Gfx.FillRound(g, r, 10, Palette.BtnDown);
                else if (hover || AlwaysShowBack) Gfx.FillRound(g, r, 10, Palette.BtnHover);
                fg = Palette.Text;
                if (!Enabled) fg = Palette.IconMuted;
            }

            int iconCx;
            if (Caption.Length > 0)
            {
                Size textSize = TextRenderer.MeasureText(g, Caption, Font, new Size(4096, 256),
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                int totalW = 16 + 7 + textSize.Width;
                iconCx = Math.Max(19, (Width - totalW) / 2 + 8);
            }
            else
            {
                iconCx = Width / 2;
            }
            int cy = Height / 2;
            DrawIcon(g, Kind, iconCx, cy, fg);

            if (Caption.Length > 0)
            {
                Rectangle tr = new Rectangle(iconCx + 14, 0, Math.Max(0, Width - iconCx - 14), Height);
                TextRenderer.DrawText(g, Caption, Font, tr, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            // 键盘焦点：始终可见的描边环，不只依赖鼠标悬停。
            if (Focused && ShowFocusCues && Enabled)
            {
                Color ring = Primary ? Palette.RingOnAccent : Palette.Accent;
                Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 8, ring, 1.6f);
            }
        }

        private void DrawIcon(Graphics g, IconKind kind, int cx, int cy, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(c, 1.8f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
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
                        Gfx.FillRound(g, new Rectangle(cx - 5, cy - 5, 10, 10), 2, c);
                        break;
                    case IconKind.Add:
                        g.DrawLine(p, cx - 6, cy, cx + 6, cy);
                        g.DrawLine(p, cx, cy - 6, cx, cy + 6);
                        break;
                    case IconKind.Remove:
                        g.DrawLine(p, cx - 6, cy - 6, cx - 6, cy + 4);
                        g.DrawArc(p, new RectangleF(cx - 6, cy + 2, 12, 7), 0, 180);
                        g.DrawLine(p, cx + 6, cy + 4, cx + 6, cy - 6);
                        g.DrawLine(p, cx - 8, cy - 6, cx + 8, cy - 6);
                        g.DrawLine(p, cx - 2, cy - 6, cx - 2, cy - 9);
                        g.DrawLine(p, cx - 2, cy - 9, cx + 2, cy - 9);
                        g.DrawLine(p, cx + 2, cy - 9, cx + 2, cy - 6);
                        g.DrawLine(p, cx - 2, cy - 2, cx - 2, cy + 2);
                        g.DrawLine(p, cx + 2, cy - 2, cx + 2, cy + 2);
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
                            for (int i = 0; i < 8; i++)
                            {
                                double ang = i * Math.PI / 4 + Math.PI / 8;
                                float x1 = cx + (float)(Math.Cos(ang) * 6.3);
                                float y1 = cy + (float)(Math.Sin(ang) * 6.3);
                                float x2 = cx + (float)(Math.Cos(ang) * 8.5);
                                float y2 = cy + (float)(Math.Sin(ang) * 8.5);
                                g.DrawLine(p, x1, y1, x2, y2);
                            }
                            g.DrawEllipse(p, cx - 5.6f, cy - 5.6f, 11.2f, 11.2f);
                            g.DrawEllipse(p, cx - 2.1f, cy - 2.1f, 4.2f, 4.2f);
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

    // ==================== 标题栏配色 ====================
    internal static class DarkTitle
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static void Apply(IntPtr handle)
        {
            try
            {
                int dark = Palette.Dark ? 1 : 0;   // 1 = 深色标题栏，0 = 浅色标题栏
                if (DwmSetWindowAttribute(handle, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(handle, 19, ref dark, 4);
            }
            catch { }
        }
    }

    // ==================== 深色右键菜单 ====================
    internal class DarkMenuTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Palette.CardBg; } }
        public override Color ImageMarginGradientBegin { get { return Palette.CardBg; } }
        public override Color ImageMarginGradientMiddle { get { return Palette.CardBg; } }
        public override Color ImageMarginGradientEnd { get { return Palette.CardBg; } }
        public override Color MenuBorder { get { return Palette.ControlBorder; } }
        public override Color MenuItemBorder { get { return Palette.SlotHover; } }
        public override Color MenuItemSelected { get { return Palette.SlotHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Palette.SlotHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Palette.SlotHover; } }
        public override Color MenuItemPressedGradientBegin { get { return Palette.SlotPressed; } }
        public override Color MenuItemPressedGradientEnd { get { return Palette.SlotPressed; } }
        public override Color SeparatorDark { get { return Palette.Border; } }
        public override Color SeparatorLight { get { return Palette.Border; } }
        public override Color CheckBackground { get { return Palette.AccentDim; } }
        public override Color CheckSelectedBackground { get { return Palette.AccentFill; } }
        public override Color CheckPressedBackground { get { return Palette.AccentFill; } }
    }

    internal static class DarkMenu
    {
        public static void Apply(ContextMenuStrip menu)
        {
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuTable());
            menu.BackColor = Palette.CardBg;
            menu.ForeColor = Palette.Text;
            menu.ShowImageMargin = false;
            menu.Font = Fonts.Secondary;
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
                    mi.DropDown.BackColor = Palette.CardBg;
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
        private int keyboardFocus = -2;
        private int scroll = 0;
        private const int TitleH = 50;
        private const int ItemH = 42;
        private const int SidePad = 10;

        public event Action<string> GroupClicked;
        public event Action NewGroupClicked;
        public event Action<string> RenameRequested;
        public event Action<string> DeleteRequested;

        public GroupSidebar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.Sidebar;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = Lang.T("音效分组", "Sound groups");
            AccessibleDescription = Lang.T("用上下方向键选择分组，回车切换；F2 重命名，Delete 删除。", "Use Up and Down to choose a group, Enter to switch; F2 renames, Delete removes.");
            ToolTip tip = new ToolTip();
            tip.SetToolTip(this, Lang.T("分组 · 点右上角 + 新建分组", "Groups · use + above to add one"));
        }

        public void SetData(List<string> gs, string cur, Dictionary<string, int> cnt)
        {
            groups = new List<string>(gs);
            current = cur;
            counts = cnt;
            if (keyboardFocus >= groups.Count) keyboardFocus = -2;
            ClampScroll();
            EnsureIndexVisible(IndexOfCurrent());
            Invalidate();
        }

        private Rectangle AddRect
        {
            get { return new Rectangle(Width - 40, 11, 28, 28); }
        }

        private int MaxScroll
        {
            get { return Math.Max(0, groups.Count * ItemH - Math.Max(ItemH, Height - TitleH - 6)); }
        }

        private void ClampScroll()
        {
            if (scroll < 0) scroll = 0;
            if (scroll > MaxScroll) scroll = MaxScroll;
        }

        private int IndexOfCurrent()
        {
            for (int i = 0; i < groups.Count; i++)
                if (string.Equals(groups[i], current, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private void EnsureIndexVisible(int index)
        {
            if (index < 0) return;
            int top = TitleH + index * ItemH - scroll;
            if (top < TitleH) scroll = index * ItemH;
            else if (top + ItemH > Height - 4) scroll = index * ItemH + ItemH - (Height - TitleH - 4);
            ClampScroll();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Palette.Sidebar);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen p = new Pen(Palette.Divider))
                g.DrawLine(p, Width - 1, 0, Width - 1, Height);

            // 标题与新建按钮放在顶部，始终可见，不把关键操作藏在窗口底边。
            TextRenderer.DrawText(g, Lang.T("分组", "Groups"), Fonts.SecondaryStrong,
                new Rectangle(20, 10, Width - 74, 30), Palette.Dim,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            Rectangle add = AddRect;
            if (hover == -1)
                Gfx.FillRound(g, add, 8, Palette.BtnHover);
            using (Pen p = new Pen(Palette.Accent, 1.9f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, add.X + 9, add.Y + 14, add.X + 19, add.Y + 14);
                g.DrawLine(p, add.X + 14, add.Y + 9, add.X + 14, add.Y + 19);
            }

            for (int i = 0; i < groups.Count; i++)
            {
                int top = TitleH + i * ItemH - scroll;
                if (top + ItemH <= TitleH || top >= Height) continue;
                string name = groups[i];
                bool sel = string.Equals(name, current, StringComparison.OrdinalIgnoreCase);
                Rectangle pill = new Rectangle(SidePad, top + 2, Width - SidePad * 2 - 1, ItemH - 4);

                if (sel)
                    Gfx.FillRound(g, pill, 10, Palette.SidebarSel);
                else if (hover == i)
                    Gfx.FillRound(g, pill, 10, Palette.RowHover);

                // 用小型声波作为分组符号：与产品主题一致，选中态同时改变形状颜色与文字字重。
                int[] wave = new int[] { 5, 11, 8, 4 };
                Color waveColor = sel ? Palette.AccentText : Palette.IconMuted;
                using (SolidBrush b = new SolidBrush(waveColor))
                {
                    for (int w = 0; w < wave.Length; w++)
                    {
                        int bx = 21 + w * 4;
                        int bh = wave[w];
                        Gfx.FillRound(g, new Rectangle(bx, top + ItemH / 2 - bh / 2, 2, bh), 1, waveColor);
                    }
                }

                int cnt = 0;
                counts.TryGetValue(name, out cnt);
                string countText = cnt.ToString();
                Size countSize = TextRenderer.MeasureText(g, countText, Fonts.NumericSmall, new Size(512, 64),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int pillW = Math.Max(26, countSize.Width + 14);
                Rectangle cp = new Rectangle(Width - 18 - pillW, top + (ItemH - 20) / 2, pillW, 20);
                Gfx.FillRound(g, cp, 10, sel ? Palette.AccentDim : Palette.GroupRowBg);
                TextRenderer.DrawText(g, countText, Fonts.NumericSmall, cp, sel ? Palette.AccentText : Palette.Faint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                Rectangle tr = new Rectangle(44, top, Math.Max(20, cp.Left - 50), ItemH);
                TextRenderer.DrawText(g, name, sel ? Fonts.BodyStrong : Fonts.Body, tr, sel || hover == i ? Palette.Text : Palette.Dim,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (Focused && ShowFocusCues && keyboardFocus == i)
                    Gfx.StrokeRound(g, new Rectangle(pill.X + 2, pill.Y + 2, pill.Width - 5, pill.Height - 5), 8, Palette.Accent, 1.6f);
            }

            if (MaxScroll > 0)
            {
                int trackH = Height - TitleH - 8;
                int thumbH = Math.Max(28, trackH * trackH / (groups.Count * ItemH));
                int thumbY = TitleH + scroll * (trackH - thumbH) / MaxScroll;
                Gfx.FillRound(g, new Rectangle(Width - 6, thumbY, 3, thumbH), 1, Palette.ControlBorder);
            }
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Focus();
            base.OnMouseDown(e);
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
                keyboardFocus = h;
                if (GroupClicked != null) GroupClicked(groups[h]);
            }
        }

        private int HitTest(Point p)
        {
            if (AddRect.Contains(p)) return -1;
            if (p.Y < TitleH) return -2;
            int idx = (p.Y - TitleH + scroll) / ItemH;
            if (idx >= 0 && idx < groups.Count) return idx;
            return -2;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (MaxScroll > 0)
            {
                int next = scroll - (e.Delta > 0 ? ItemH : -ItemH);
                if (next < 0) next = 0;
                if (next > MaxScroll) next = MaxScroll;
                if (next != scroll)
                {
                    scroll = next;
                    Invalidate();
                }
            }
            base.OnMouseWheel(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            if (keyboardFocus < 0)
            {
                keyboardFocus = IndexOfCurrent();
                if (keyboardFocus < 0 && groups.Count > 0) keyboardFocus = 0;
            }
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Up || k == Keys.Down || k == Keys.Home || k == Keys.End) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (groups.Count == 0) return;
            if (e.Control && e.KeyCode == Keys.N)
            {
                e.Handled = true;
                if (NewGroupClicked != null) NewGroupClicked();
                return;
            }
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                int idx = keyboardFocus;
                if (idx < 0 || idx >= groups.Count) idx = IndexOfCurrent();
                idx += e.KeyCode == Keys.Down ? 1 : -1;
                if (idx < 0) idx = 0;
                if (idx >= groups.Count) idx = groups.Count - 1;
                keyboardFocus = idx;
                EnsureIndexVisible(idx);
                Invalidate();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
            {
                keyboardFocus = e.KeyCode == Keys.Home ? 0 : groups.Count - 1;
                EnsureIndexVisible(keyboardFocus);
                Invalidate();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if (keyboardFocus >= 0 && keyboardFocus < groups.Count && GroupClicked != null)
                    GroupClicked(groups[keyboardFocus]);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                if (keyboardFocus >= 0 && keyboardFocus < groups.Count && RenameRequested != null)
                    RenameRequested(groups[keyboardFocus]);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                if (keyboardFocus >= 0 && keyboardFocus < groups.Count && DeleteRequested != null)
                    DeleteRequested(groups[keyboardFocus]);
                e.Handled = true;
            }
        }
    }

    // ==================== 音效列表 ====================
    internal class SoundListBox : Control
    {
        private List<SoundItem> items = new List<SoundItem>();
        private List<SoundItem> selection = new List<SoundItem>();
        private int hoverIndex = -1;
        private bool hotkeyHover = false;
        private bool durHover = false;
        private bool wheelHover = false;
        private SoundItem slotMenuTarget = null;
        private int slotMenuX = 0;
        private int slotMenuTop = 0;
        private int scroll = 0;
        private int anchorIndex = -1;
        private bool filtered = false;

        // 拖动排序：按住一行上下拖，松手落到新位置
        private int dragIndex = -1;
        private bool dragging = false;
        private Point dragStart = Point.Empty;
        private Point dragPoint = Point.Empty;
        private int dropIndex = -1;
        private DateTime lastAutoScroll = DateTime.MinValue;

        public const int RowH = 46;
        public const int HeadH = 40;
        private const int PlayCx = 76;
        private const int PlayHitL = 52;
        private const int PlayHitR = 100;

        public event Action<SoundItem> PlayRequested;
        public event Action<SoundItem> StopRequested;
        public event Action SelectionChanged;
        public event Action DeleteRequested;
        public event Action HotkeyRequested;
        public event Action<SoundItem, SoundItem, bool> ReorderRequested;   // 被拖项、参照项、是否插到参照项之后

        public int WheelSlots = 8;   // 轮盘一共几格，决定「轮盘位置」子菜单能选到第几格
        public bool WheelStop = true; // 轮盘最后一格是否放「全停」

        public SoundListBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.ListBg;
            Font = Fonts.Body;
            TabStop = true;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = Lang.T("音效列表", "Sound list");
            AccessibleDescription = Lang.T("上下方向键选择，回车播放，F2 设置热键，Delete 移除；也可点热键徽章设置热键。", "Up and Down select, Enter plays, F2 sets the hotkey, Delete removes; click a hotkey badge to edit it.");
            ToolTip tip = new ToolTip();
            tip.SetToolTip(this, Lang.T("双击播放 · 点热键徽章可设置热键", "Double-click to play · click a hotkey badge to edit it"));
        }

        public List<SoundItem> SelectedItems { get { return new List<SoundItem>(selection); } }
        public SoundItem SelectedItem { get { return selection.Count > 0 ? selection[0] : null; } }
        public int Count { get { return items.Count; } }
        public bool Filtered
        {
            get { return filtered; }
            set
            {
                if (filtered != value) { filtered = value; Invalidate(); }
            }
        }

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
            AccessibleName = Lang.T("音效列表，共 ", "Sound list, ") + items.Count + Lang.T(" 项", " items");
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
                    if (top < HeadH) scroll = Math.Max(0, idx * RowH);
                    else if (top + RowH > Height) scroll = Math.Min(MaxScroll, idx * RowH + RowH - (Height - HeadH));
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

        // ------------- 时长列宽度：按当前内容里最长的那串算，避免「1s / 1:57」被裁 -------------

        private int durWidth = 80;
        private int durSig = int.MinValue;

        private static string DurText(SoundItem it)
        {
            if (it.LimitSeconds > 0) return it.LimitSeconds + "s / " + DurationReader.Format(it.Seconds);
            return DurationReader.Format(it.Seconds);
        }

        private void EnsureDurWidth()
        {
            int sig = items.Count * 17;
            for (int i = 0; i < items.Count; i++)
            {
                SoundItem s = items[i];
                sig = unchecked(sig * 31 + s.Id * 7 + s.LimitSeconds * 131 + (s.Seconds & 0xFFFF));
            }
            if (sig == durSig) return;
            durSig = sig;
            int w = 80;
            for (int i = 0; i < items.Count; i++)
            {
                int m = TextMeasure.Width(DurText(items[i]), Fonts.Numeric) + 10;
                if (m > w) w = m;
            }
            if (w > 148) w = 148;
            durWidth = w;
        }

        private const int ColGap = 14;      // 时长 / 热键 / 轮盘 三列之间的统一间距
        private int hotWidth = 106;
        private int wheelWidth = 78;
        private int rightSig = int.MinValue;

        // 热键列、轮盘列的宽度按内容实测（键帽比固定 106 窄时会留下空白，视觉上两处间距就不一样了）
        private void EnsureRightWidths()
        {
            int sig = items.Count * 13;
            for (int i = 0; i < items.Count; i++)
            {
                SoundItem s = items[i];
                sig = unchecked(sig * 31 + s.Id * 3 + s.Vk * 17 + s.Mods * 7 + s.WheelSlot * 11);
            }
            if (sig == rightSig) return;
            rightSig = sig;

            int hw = TextMeasure.Width(Lang.T("未设置", "Not set"), Fonts.Caption) + 20;
            int pw = TextMeasure.Width(Lang.T("自动", "Auto"), Fonts.Caption) + 18;
            for (int i = 0; i < items.Count; i++)
            {
                SoundItem s = items[i];
                string hk = HotkeyUtil.Format(s.Mods, s.Vk);
                if (hk.Length > 0)
                {
                    int m = TextMeasure.Width(hk, Fonts.Keycap) + 20;
                    if (m > hw) hw = m;
                }
                int m2 = TextMeasure.Width(SlotText(s), Fonts.Caption) + 18;
                if (m2 > pw) pw = m2;
            }
            // 至少放得下两个表头文字
            int headHot = TextMeasure.Width(Lang.T("热键", "Hotkey"), Fonts.Caption) + 12;
            int headWheel = TextMeasure.Width(Lang.T("轮盘", "Wheel"), Fonts.Caption) + 12;
            if (hw < headHot) hw = headHot;
            if (pw < headWheel) pw = headWheel;
            if (hw > 208) hw = 208;
            if (pw > 132) pw = 132;
            hotWidth = hw;
            wheelWidth = pw;
        }

        // 三列统一成同一宽度并居中对齐，表头的「时长 / 热键 / 轮盘」才会等距
        private int ColWidth()
        {
            int w = durWidth;
            if (hotWidth > w) w = hotWidth;
            if (wheelWidth > w) w = wheelWidth;
            if (w < 94) w = 94;
            if (w > 156) w = 156;
            return w;
        }

        private Rectangle WheelRect()
        {
            int cw = ColWidth();
            return new Rectangle(Width - 24 - cw, 0, cw, RowH);
        }

        private void Columns(out Rectangle rIdx, out Rectangle rName, out Rectangle rDur, out Rectangle rHot)
        {
            EnsureDurWidth();
            EnsureRightWidths();
            int cw = ColWidth();
            Rectangle rWheel = new Rectangle(Width - 24 - cw, 0, cw, RowH);
            rHot = new Rectangle(rWheel.Left - ColGap - cw, 0, cw, RowH);
            rDur = new Rectangle(rHot.Left - ColGap - cw, 0, cw, RowH);
            rIdx = new Rectangle(20, 0, 24, RowH);
            rName = new Rectangle(108, 0, Math.Max(40, rDur.Left - 108 - 16), RowH);
        }

        private void DrawHeader(Graphics g)
        {
            Rectangle rIdx, rName, rDur, rHot;
            Columns(out rIdx, out rName, out rDur, out rHot);
            Rectangle card = new Rectangle(0, 0, Width - 1, Height - 1);

            // 只把卡片顶部圆角那一条重新铺成底色，把溢出到表头带的行文字盖掉。
            using (GraphicsPath hp = Gfx.Round(card, 14))
            using (Region hr = new Region(hp))
            using (SolidBrush hb = new SolidBrush(Palette.CardBg))
            {
                hr.Intersect(new Rectangle(0, 0, Width, HeadH));
                g.FillRegion(hb, hr);
            }

            TextRenderer.DrawText(g, "#", Fonts.Caption, new Rectangle(rIdx.X, 0, rIdx.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Lang.T("名称", "Name"), Fonts.Caption, new Rectangle(rName.X, 0, rName.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Lang.T("时长", "Length"), Fonts.Caption, new Rectangle(rDur.X, 0, rDur.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Lang.T("热键", "Hotkey"), Fonts.Caption, new Rectangle(rHot.X, 0, rHot.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            Rectangle rWheel = WheelRect();
            TextRenderer.DrawText(g, Lang.T("轮盘", "Wheel"), Fonts.Caption, new Rectangle(rWheel.X, 0, rWheel.Width, HeadH), Palette.Faint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            using (Pen sep = new Pen(Palette.Divider))
                g.DrawLine(sep, 18, HeadH - 1, Width - 18, HeadH - 1);
            Gfx.StrokeRound(g, card, 14, Palette.Border, 1f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Palette.ListBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 列表是一张圆角内容卡片，表头留在卡片内，去掉原先整条灰色工具栏式表头。
            Rectangle card = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, card, 14, Palette.CardBg);
            Gfx.StrokeRound(g, card, 14, Palette.Border, 1f);

            Rectangle rIdx, rName, rDur, rHot;
            Columns(out rIdx, out rName, out rDur, out rHot);
            DrawHeader(g);

            if (items.Count == 0)
            {
                DrawEmptyState(g);
                if (Focused && ShowFocusCues)
                    Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 12, Palette.Accent, 1.6f);
                return;
            }

            int selectedIndex = SelectedItem != null ? items.IndexOf(SelectedItem) : -1;
            GraphicsState clipState = g.Save();
            g.SetClip(new Rectangle(1, HeadH, Width - 2, Height - HeadH - 1));

            for (int i = 0; i < items.Count; i++)
            {
                int top = HeadH + i * RowH - scroll;
                if (top + RowH <= HeadH || top >= Height) continue;

                SoundItem it = items[i];
                bool sel = selection.Contains(it);
                bool playing = AudioEngine.IsPlaying(it.Id);
                bool hovered = (hoverIndex == i);
                Rectangle rowBg = new Rectangle(10, top + 2, Width - 20, RowH - 4);

                // 正在被拖走的那一行留成虚线空位，落点用蓝色插入线表示
                if (dragging && i == dragIndex)
                {
                    using (Pen dp = new Pen(Palette.ControlBorder, 1.2f))
                    using (GraphicsPath path = Gfx.Round(rowBg, 10))
                    {
                        dp.DashStyle = DashStyle.Dash;
                        g.DrawPath(dp, path);
                    }
                    continue;
                }

                // 选中＝蓝色底板 + 描边 + 加粗名称；播放＝绿色底板 + 停止按钮 + 绿色名称。
                if (sel)
                {
                    Gfx.FillRound(g, rowBg, 10, Palette.Sel);
                    Gfx.StrokeRound(g, new Rectangle(rowBg.X, rowBg.Y, rowBg.Width - 1, rowBg.Height - 1), 10, Palette.SelBorder, 1f);
                }
                else if (playing)
                {
                    Gfx.FillRound(g, rowBg, 10, Palette.Playing);
                    Gfx.StrokeRound(g, new Rectangle(rowBg.X, rowBg.Y, rowBg.Width - 1, rowBg.Height - 1), 10, Palette.PlayingBorder, 1f);
                }
                else if (hovered)
                {
                    Gfx.FillRound(g, rowBg, 10, Palette.RowHover);
                }

                // 序号
                TextRenderer.DrawText(g, (i + 1).ToString(), Fonts.NumericSmall,
                    new Rectangle(rIdx.X, top, rIdx.Width, RowH),
                    playing ? Palette.PlayText : (sel ? Palette.Dim : Palette.Faint),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix);

                // 行首是明确的圆形播放/停止控件，命中区 48×46，形状与颜色同时表达状态。
                int cy = top + RowH / 2;
                Rectangle circle = new Rectangle(PlayCx - 15, cy - 15, 30, 30);
                bool playHover = hovered && !hotkeyHover && !durHover && !wheelHover;
                if (playing)
                {
                    Color gf = playHover ? Palette.PlayGlyphHover : Palette.PlayText;
                    using (SolidBrush b = new SolidBrush(gf))
                        g.FillEllipse(b, circle);
                    using (SolidBrush b = new SolidBrush(Palette.Playing))
                        Gfx.FillRound(g, new Rectangle(PlayCx - 4, cy - 4, 9, 9), 2, Palette.Playing);
                }
                else
                {
                    Color glyph = Palette.AccentText;
                    if (playHover)
                    {
                        Gfx.FillRoundGradient(g, circle, 15, Palette.AccentHover, Palette.AccentFill);
                        glyph = Color.White;
                    }
                    else if (sel)
                    {
                        Gfx.FillRound(g, circle, 15, Palette.PlayCircleOn);
                    }
                    else
                    {
                        Gfx.FillRound(g, circle, 15, Palette.PlayCircleOff);
                    }
                    DrawPlayGlyph(g, PlayCx + 1, cy, glyph);
                }

                // 名称
                TextRenderer.DrawText(g, it.Name, (sel || playing) ? Fonts.BodyStrong : Fonts.Body,
                    new Rectangle(rName.X, top, rName.Width, RowH),
                    playing ? Palette.PlayText : Palette.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                // 时长（若设了播放时长，显示 限制/总长）。点这一格就能改播放时长。
                string durText = DurText(it);
                bool durHot = hovered && durHover;
                TextRenderer.DrawText(g, durText, Fonts.Numeric,
                    new Rectangle(rDur.X, top, rDur.Width, RowH),
                    durHot ? Palette.AccentText : (it.LimitSeconds > 0 ? Palette.Warning : Palette.Dim),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);

                // 热键列本身可点击：已设置显示键帽，未设置显示虚线“＋ 未设置”提示。
                string hk = HotkeyUtil.Format(it.Mods, it.Vk);
                int badgeH = 26;
                int badgeY = top + (RowH - badgeH) / 2;
                bool hotHover = hovered && hotkeyHover;
                if (hk.Length > 0)
                {
                    Size hsz = TextRenderer.MeasureText(g, hk, Fonts.Keycap, new Size(4096, 128),
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    int bw = Math.Min(rHot.Width, hsz.Width + 20);
                    Rectangle br = new Rectangle(rHot.X + (rHot.Width - bw) / 2, badgeY, bw, badgeH);
                    Color topC = hotHover ? Palette.KeycapTopHot : Palette.KeycapTop;
                    Color bottomC = hotHover ? Palette.KeycapBottomHot : Palette.KeycapBottom;
                    Gfx.FillRoundGradient(g, br, 7, topC, bottomC);
                    Gfx.StrokeRound(g, new Rectangle(br.X, br.Y, br.Width - 1, br.Height - 1), 7,
                        hotHover ? Palette.Accent : Palette.BadgeBorder, 1f);
                    TextRenderer.DrawText(g, hk, Fonts.Keycap, br, Palette.BadgeText,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                }
                else
                {
                    string hint = Lang.T("未设置", "Not set");
                    Size hsz = TextRenderer.MeasureText(g, hint, Fonts.Caption, new Size(4096, 128),
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    int bw = Math.Min(rHot.Width, hsz.Width + 20);
                    Rectangle br = new Rectangle(rHot.X + (rHot.Width - bw) / 2, badgeY, bw, badgeH);
                    Gfx.FillRound(g, br, 7, sel ? Palette.KeycapSelBg : Palette.KeycapBg);
                    using (Pen dash = new Pen(hotHover ? Palette.Accent : Palette.ControlBorder, 1f))
                    using (GraphicsPath path = Gfx.Round(br, 7))
                    {
                        dash.DashStyle = DashStyle.Dash;
                        g.DrawPath(dash, path);
                    }
                    TextRenderer.DrawText(g, hint, Fonts.Caption, br, hotHover ? Palette.Text : (sel ? Palette.AccentText : Palette.Faint),
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                }

                // 轮盘格位：点这一格就能指定这条音频进轮盘第几格，或者干脆不进轮盘
                Rectangle wcol = WheelRect();
                string slotText = SlotText(it);
                Size wsz = TextRenderer.MeasureText(g, slotText, Fonts.Caption, new Size(4096, 128),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int wbw = Math.Min(wcol.Width, wsz.Width + 18);
                Rectangle wbr = new Rectangle(wcol.X + (wcol.Width - wbw) / 2, badgeY, wbw, badgeH);
                bool wheelHot = hovered && wheelHover;
                if (it.WheelSlot != -2)
                {
                    bool chosen = it.WheelSlot >= 0;
                    Gfx.FillRoundGradient(g, wbr, 7,
                        chosen ? Palette.AccentHover : Palette.KeycapTop,
                        chosen ? Palette.AccentFill : Palette.KeycapBottom);
                    Gfx.StrokeRound(g, new Rectangle(wbr.X, wbr.Y, wbr.Width - 1, wbr.Height - 1), 7,
                        (chosen || wheelHot) ? Palette.Accent : Palette.BadgeBorder, 1f);
                    TextRenderer.DrawText(g, slotText, Fonts.Caption, wbr,
                        chosen ? Color.White : Palette.BadgeText,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                }
                else
                {
                    Gfx.FillRound(g, wbr, 7, Palette.KeycapBg);
                    using (Pen wp = new Pen(wheelHot ? Palette.Accent : Palette.ControlBorder, 1f))
                    using (GraphicsPath wpath = Gfx.Round(wbr, 7))
                    {
                        wp.DashStyle = DashStyle.Dash;
                        g.DrawPath(wp, wpath);
                    }
                    TextRenderer.DrawText(g, slotText, Fonts.Caption, wbr, wheelHot ? Palette.Text : Palette.Faint,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                }
            }

            // 拖动落点：一条蓝色插入线 + 左端圆点
            if (dragging && dropIndex >= 0)
            {
                int lineY = HeadH + dropIndex * RowH - scroll;
                if (lineY < HeadH + 2) lineY = HeadH + 2;
                if (lineY > Height - 4) lineY = Height - 4;
                using (Pen p = new Pen(Palette.Accent, 2.4f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, 26, lineY, Width - 22, lineY);
                }
                using (SolidBrush b = new SolidBrush(Palette.Accent))
                    g.FillEllipse(b, 19f, lineY - 3.5f, 7f, 7f);
            }

            g.Restore(clipState);

            // 表头最后重绘一次：TextRenderer 走 GDI，不受 SetClip 约束，
            // 列表滚动时首行文字会画进表头带，只能用卡片底色盖回去。
            DrawHeader(g);

            // 滚动条
            if (MaxScroll > 0)
            {
                int trackH = Height - HeadH;
                int thumbH = Math.Max(30, (int)((double)trackH * (trackH - 8) / (items.Count * RowH)));
                int thumbY = HeadH + (int)((double)scroll / MaxScroll * (trackH - thumbH));
                Gfx.FillRound(g, new Rectangle(Width - 8, thumbY + 2, 3, Math.Max(20, thumbH - 4)), 1, Palette.ControlBorder);
            }

            if (Focused && ShowFocusCues)
            {
                if (selectedIndex >= 0)
                {
                    int top = HeadH + selectedIndex * RowH - scroll;
                    if (top >= HeadH && top + RowH <= Height)
                        Gfx.StrokeRound(g, new Rectangle(12, top + 4, Width - 25, RowH - 8), 8, Palette.Accent, 1.6f);
                    else
                        Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 12, Palette.Accent, 1.6f);
                }
                else
                {
                    Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 12, Palette.Accent, 1.6f);
                }
            }

            // 拖动时跟着鼠标走的小标签，写清正在移动的是哪一条
            if (dragging && dragIndex >= 0 && dragIndex < items.Count)
            {
                string nm = items[dragIndex].Name;
                SizeF mf = g.MeasureString(nm, Fonts.BodyStrong);
                int bw = Math.Min(340, Math.Max(92, (int)Math.Ceiling(mf.Width) + 26));
                int bx = dragPoint.X + 14;
                int by = dragPoint.Y + 10;
                if (bx + bw > Width - 6) bx = Math.Max(6, Width - bw - 6);
                if (by + 30 > Height - 6) by = dragPoint.Y - 36;
                if (by < 4) by = 4;
                Rectangle gr = new Rectangle(bx, by, bw, 30);
                Gfx.FillRound(g, gr, 8, Color.FromArgb(240, Palette.CardBg));
                Gfx.StrokeRound(g, new Rectangle(gr.X, gr.Y, gr.Width - 1, gr.Height - 1), 8, Palette.Accent, 1.2f);
                TextRenderer.DrawText(g, nm, Fonts.BodyStrong, new Rectangle(gr.X + 12, gr.Y, gr.Width - 24, gr.Height), Palette.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void DrawEmptyState(Graphics g)
        {
            int cx = Width / 2;
            int cy = HeadH + Math.Max(70, (Height - HeadH) / 2 - 36);
            int r = 28;
            Gfx.FillRound(g, new Rectangle(cx - r, cy - r, r * 2, r * 2), r, Palette.EmptyCircle);

            if (filtered)
            {
                using (Pen p = new Pen(Palette.AccentText, 1.9f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawEllipse(p, cx - 10, cy - 10, 15, 15);
                    g.DrawLine(p, cx + 3, cy + 3, cx + 10, cy + 10);
                }
            }
            else
            {
                int[] heights = new int[] { 8, 16, 24, 15, 9 };
                for (int i = 0; i < heights.Length; i++)
                {
                    int bx = cx - 16 + i * 7;
                    Gfx.FillRound(g, new Rectangle(bx, cy - heights[i] / 2, 3, heights[i]), 1, Palette.AccentText);
                }
            }

            string title = filtered
                ? Lang.T("没有找到匹配的音效", "No matching sounds")
                : Lang.T("这里还没有音效", "No sounds here yet");
            string sub = filtered
                ? Lang.T("试试其它关键词，或按 Esc 清除搜索。", "Try another keyword, or press Esc to clear the search.")
                : Lang.T("把音频文件拖到窗口，或点击顶部的「导入」。", "Drop audio files here, or click Import above.");
            int ty = cy + r + 16;
            TextRenderer.DrawText(g, title, Fonts.BodyStrong, new Rectangle(24, ty, Width - 48, 26), Palette.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, sub, Fonts.Secondary, new Rectangle(36, ty + 28, Width - 72, 48), Palette.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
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

        protected override void OnMouseMove(MouseEventArgs e)
        {
            // 拖动排序优先：移动超过 4 像素才算拖动，松手前可以改落点
            if (dragIndex >= 0 && (e.Button & MouseButtons.Left) != 0)
            {
                if (!dragging && (Math.Abs(e.X - dragStart.X) > 4 || Math.Abs(e.Y - dragStart.Y) > 4))
                {
                    dragging = true;
                    Cursor = Cursors.SizeAll;
                }
                if (dragging)
                {
                    dragPoint = e.Location;
                    AutoScrollForDrag(e.Y);
                    int di = DropIndexAt(e.Y);
                    if (di != dropIndex)
                    {
                        dropIndex = di;
                        Invalidate();
                    }
                    return;
                }
            }
            int h = IndexAt(e.Location);
            Rectangle rIdx, rName, rDur, rHot;
            Columns(out rIdx, out rName, out rDur, out rHot);
            bool hh = h >= 0 && e.X >= rHot.Left && e.X < rHot.Right;
            bool dh = h >= 0 && e.X >= rDur.Left && e.X < rHot.Left;
            Rectangle wcol = WheelRect();
            bool wh = h >= 0 && e.X >= wcol.Left && e.X < Width;
            if (h != hoverIndex || hh != hotkeyHover || dh != durHover || wh != wheelHover)
            {
                hoverIndex = h;
                hotkeyHover = hh;
                durHover = dh;
                wheelHover = wh;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIndex = -1;
            hotkeyHover = false;
            durHover = false;
            wheelHover = false;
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

        // 拖动落点：返回值是「插到第几个之前」（0 … items.Count）
        private int DropIndexAt(int y)
        {
            int rel = y - HeadH + scroll;
            if (rel < 0) return 0;
            int idx = rel / RowH;
            if (idx >= items.Count) return items.Count;
            int within = rel - idx * RowH;
            int target = idx + (within > RowH / 2 ? 1 : 0);
            if (target < 0) target = 0;
            if (target > items.Count) target = items.Count;
            return target;
        }

        // 拖到列表上下边缘时自己滚，避免长列表没法拖到看不见的地方
        private void AutoScrollForDrag(int y)
        {
            if (DateTime.Now - lastAutoScroll < TimeSpan.FromMilliseconds(110)) return;
            if (y < HeadH + 12 && scroll > 0)
            {
                scroll = Math.Max(0, scroll - RowH);
                lastAutoScroll = DateTime.Now;
            }
            else if (y > Height - 14 && scroll < MaxScroll)
            {
                scroll = Math.Min(MaxScroll, scroll + RowH);
                lastAutoScroll = DateTime.Now;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int idx = IndexAt(e.Location);
            // 点行首的圆形按钮 = 只播放 / 只停止这一条，不影响其它正在响的音效
            if (e.Button == MouseButtons.Left && idx >= 0 && e.X >= PlayHitL && e.X <= PlayHitR)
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
            // 点热键列 = 直接编辑这一条的热键。总是只选中被点的那一条，避免误改多选中的第一条。
            Rectangle rIdx, rName, rDur, rHot;
            Columns(out rIdx, out rName, out rDur, out rHot);
            if (e.Button == MouseButtons.Left && idx >= 0 && e.X >= rHot.Left && e.X < rHot.Right)
            {
                SelectSingle(idx);
                if (HotkeyRequested != null) HotkeyRequested();
                return;
            }
            // 点时长列 = 直接给这一条设播放时长（含右侧留白，避开名称列末尾）
            if (e.Button == MouseButtons.Left && idx >= 0 && e.X >= rDur.Left && e.X < rHot.Left)
            {
                SelectSingle(idx);
                EditLimit(items[idx]);
                return;
            }
            // 点轮盘列 = 选这条音频进轮盘的哪一格（菜单放到松手时弹，免得被这次松手立刻关掉）
            Rectangle wcolClick = WheelRect();
            if (e.Button == MouseButtons.Left && idx >= 0 && e.X >= wcolClick.Left)
            {
                SelectSingle(idx);
                slotMenuTarget = items[idx];
                slotMenuX = wcolClick.X;
                slotMenuTop = HeadH + idx * RowH - scroll;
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
                        SelectSingle(idx);
                        // 单击选中之后按住不放可以上下拖，松手落到新位置
                        dragIndex = idx;
                        dragStart = e.Location;
                        dragPoint = e.Location;
                        dragging = false;
                        dropIndex = -1;
                        Capture = true;
                        return;
                    }
                    if (SelectionChanged != null) SelectionChanged();
                    Invalidate();
                }
            }
            base.OnMouseDown(e);
        }

        private void SelectSingle(int idx)
        {
            if (idx < 0 || idx >= items.Count) return;
            selection.Clear();
            selection.Add(items[idx]);
            anchorIndex = idx;
            if (SelectionChanged != null) SelectionChanged();
            Invalidate();
        }

        // 松手：把拖动结果翻译成「移到某个元素之前 / 之后」，交给 MainForm 改全局顺序
        private void CommitReorder(int from, int insertBefore)
        {
            if (from < 0 || from >= items.Count) return;
            if (insertBefore < 0) return;
            if (insertBefore == from || insertBefore == from + 1) return;   // 落回原位，不动
            SoundItem src = items[from];
            SoundItem anchor;
            bool after;
            if (insertBefore >= items.Count)
            {
                anchor = items[items.Count - 1];
                after = true;
            }
            else
            {
                anchor = items[insertBefore];
                after = false;
            }
            if (anchor == null || anchor == src) return;
            if (ReorderRequested != null) ReorderRequested(src, anchor, after);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && slotMenuTarget != null)
            {
                SoundItem target = slotMenuTarget;
                slotMenuTarget = null;
                ShowSlotMenu(target, slotMenuX, slotMenuTop);
                base.OnMouseUp(e);
                return;
            }
            if (e.Button == MouseButtons.Left && (dragging || dragIndex >= 0))
            {
                int from = dragIndex;
                int ins = dropIndex;
                bool wasDragging = dragging;
                // 拖到控件外面很远再松手＝放弃这次移动
                bool outside = e.Y < -60 || e.Y > Height + 60 || e.X < -60 || e.X > Width + 60;
                dragging = false;
                dragIndex = -1;
                dropIndex = -1;
                Capture = false;
                Cursor = Cursors.Hand;
                Invalidate();
                if (wasDragging && !outside) CommitReorder(from, ins);
                return;
            }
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
                    m.Items.Add(new ToolStripSeparator());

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

        private static string SlotText(SoundItem it)
        {
            if (it.WheelSlot == -2) return Lang.T("不进", "Off");
            if (it.WheelSlot >= 0) return Lang.T("第", "") + (it.WheelSlot + 1) + Lang.T("格", "");
            return Lang.T("自动", "Auto");
        }

        // 行内点「轮盘」格：就直接在那一格下面把格位选项平铺出来
        private void ShowSlotMenu(SoundItem it, int cellX, int rowTop)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            int usable = Math.Min(WheelSlots, 8) - (WheelStop ? 1 : 0);
            if (usable < 1) usable = 1;
            ToolStripMenuItem miAuto = new ToolStripMenuItem(Lang.T("自动（按列表顺序填）", "Auto (fill in list order)"));
            miAuto.Checked = (it.WheelSlot == -1);
            miAuto.Click += delegate { SetSlot(it, -1); };
            miAuto.Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add(miAuto);
            m.Items.Add(new ToolStripSeparator());
            for (int k = 0; k < usable; k++)
            {
                int slot = k;
                ToolStripMenuItem one = new ToolStripMenuItem(Lang.T("第 ", "Slot ") + (k + 1) + Lang.T(" 格", ""));
                one.Checked = (it.WheelSlot == k);
                one.Click += delegate { SetSlot(it, slot); };
                m.Items.Add(one);
            }
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem miNo = new ToolStripMenuItem(Lang.T("不放进轮盘", "Not in wheel"));
            miNo.Checked = (it.WheelSlot == -2);
            miNo.Click += delegate { SetSlot(it, -2); };
            m.Items.Add(miNo);
            DarkMenu.Apply(m);
            m.Show(this, new Point(cellX, rowTop + RowH - 4));
        }

        private void SetLimit(SoundItem it, int sec)
        {
            if (sec < 0) sec = 0;
            it.LimitSeconds = sec;
            Invalidate();
            ChangeNotifier.NotifyChange();
        }

        // 点列表里的时长格走这里：输入 0 就是完整播放
        private void EditLimit(SoundItem it)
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
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            // 行首播放控件与热键徽章由单击逻辑处理，双击不再重复触发
            Rectangle rIdx, rName, rDur, rHot;
            Columns(out rIdx, out rName, out rDur, out rHot);
            if ((e.X >= PlayHitL && e.X <= PlayHitR) || e.X >= rHot.Left)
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
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Up || k == Keys.Down || k == Keys.Home || k == Keys.End
                || k == Keys.PageUp || k == Keys.PageDown || k == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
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
            if (e.KeyCode == Keys.F2)
            {
                if (SelectedItem != null && HotkeyRequested != null) HotkeyRequested();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down || e.KeyCode == Keys.Home || e.KeyCode == Keys.End
                || e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown)
            {
                int idx = -1;
                if (selection.Count > 0) idx = items.IndexOf(selection[selection.Count - 1]);
                if (e.KeyCode == Keys.Home) idx = 0;
                else if (e.KeyCode == Keys.End) idx = items.Count - 1;
                else
                {
                    int page = Math.Max(1, (Height - HeadH) / RowH - 1);
                    if (e.KeyCode == Keys.Down) idx++;
                    else if (e.KeyCode == Keys.Up) idx--;
                    else if (e.KeyCode == Keys.PageDown) idx = (idx < 0 ? 0 : idx) + page;
                    else idx = (idx < 0 ? 0 : idx) - page;
                }
                if (idx < 0) idx = 0;
                if (idx >= items.Count) idx = items.Count - 1;
                if (idx >= 0 && idx < items.Count)
                {
                    selection.Clear();
                    selection.Add(items[idx]);
                    anchorIndex = idx;
                    int top = HeadH + idx * RowH - scroll;
                    if (top < HeadH) scroll = Math.Max(0, idx * RowH);
                    else if (top + RowH > Height) scroll = Math.Min(MaxScroll, idx * RowH + RowH - (Height - HeadH));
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
            else if (e.KeyCode == Keys.Space)
            {
                SoundItem it = SelectedItem;
                if (it != null)
                {
                    if (AudioEngine.IsPlaying(it.Id))
                    {
                        if (StopRequested != null) StopRequested(it);
                    }
                    else if (PlayRequested != null) PlayRequested(it);
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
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


    // ==================== 音量滑块 ====================
    internal class VolumeSlider : Control
    {
        private int value = 80;
        private bool dragging = false;
        private bool hover = false;
        private const int PadL = 9;
        private const int PadR = 9;

        public int SmallChange = 5;
        public int TickCount = 0;
        public string AccessibleValueText = null;

        public event Action ValueChanged;

        public VolumeSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.Chrome;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.Slider;
            AccessibleName = Lang.T("音量", "Volume");
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new SliderAccessibleObject(this);
        }

        private class SliderAccessibleObject : ControlAccessibleObject
        {
            private readonly VolumeSlider owner;
            public SliderAccessibleObject(VolumeSlider owner) : base(owner) { this.owner = owner; }
            public override string Value
            {
                get { return owner.AccessibleValueText ?? owner.Value.ToString(); }
                set
                {
                    int v;
                    if (int.TryParse(value, out v)) owner.Value = v;
                }
            }
            public override string DefaultAction { get { return Lang.T("调整", "Adjust"); } }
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

            bool ticks = TickCount > 1;
            int cy = ticks ? Height / 2 - 4 : Height / 2;
            int left = PadL;
            int right = Width - PadR;
            int span = right - left;
            if (span <= 0) return;

            // 细轨道 + 实心强调色已填充段 + 柔软白色圆钮；焦点/悬停都有独立反馈。
            Gfx.FillRound(g, new Rectangle(left, cy - 2, span, 4), 2, Palette.TrackBg);
            int fillW = (int)(span * value / 100.0);
            if (fillW > 0) Gfx.FillRound(g, new Rectangle(left, cy - 2, fillW, 4), 2, Palette.Accent);

            int thumbX = left + fillW;
            int radius = (hover || dragging) ? 7 : 6;
            if (Focused && ShowFocusCues)
                using (Pen ring = new Pen(Palette.Accent, 1.6f))
                    g.DrawEllipse(ring, thumbX - radius - 3, cy - radius - 3, (radius + 3) * 2, (radius + 3) * 2);
            using (SolidBrush shadow = new SolidBrush(Palette.ShadowStrong))
                g.FillEllipse(shadow, thumbX - radius, cy - radius + 1, radius * 2, radius * 2);
            using (SolidBrush b = new SolidBrush(Palette.Text))
                g.FillEllipse(b, thumbX - radius, cy - radius, radius * 2, radius * 2);

            if (ticks)
            {
                for (int i = 0; i < TickCount; i++)
                {
                    int tx = left + (int)Math.Round(span * i / (double)(TickCount - 1));
                    double tv = 100.0 * i / (TickCount - 1);
                    Color tc = tv <= value + 0.5 ? Palette.AccentText : Palette.TickText;
                    using (SolidBrush tb = new SolidBrush(tc))
                        g.FillEllipse(tb, tx - 1.5f, Height - 6f, 3f, 3f);
                }
            }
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
            if (e.Button != MouseButtons.Left) { base.OnMouseDown(e); return; }
            Focus();
            dragging = true;
            hover = true;
            ApplyFromX(e.X);
            Invalidate();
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
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            SetVal(value + (e.Delta > 0 ? 5 : -5), true);
            base.OnMouseWheel(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { dragging = false; Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down
                || k == Keys.Home || k == Keys.End || k == Keys.PageUp || k == Keys.PageDown) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = Math.Max(1, SmallChange);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { SetVal(value - step, true); e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { SetVal(value + step, true); e.Handled = true; }
            else if (e.KeyCode == Keys.PageDown) { SetVal(value - Math.Max(step, 10), true); e.Handled = true; }
            else if (e.KeyCode == Keys.PageUp) { SetVal(value + Math.Max(step, 10), true); e.Handled = true; }
            else if (e.KeyCode == Keys.Home) { SetVal(0, true); e.Handled = true; }
            else if (e.KeyCode == Keys.End) { SetVal(100, true); e.Handled = true; }
        }
    }

    // ==================== 圆角系统按钮 ====================
    // 保留 WinForms Button 的键盘/默认按钮/可访问性语义，只替换外观。
    internal class SoftButton : Button
    {
        public bool Primary = false;
        private bool hover = false;
        private bool down = false;

        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = Fonts.SecondaryStrong;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { down = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fg;
            bool active = down && Enabled;
            if (Primary)
            {
                Color top = active ? Palette.AccentPressed : (hover && Enabled ? Palette.AccentHover : Palette.AccentFill);
                Color bottom = active ? Palette.AccentPressed : (hover && Enabled ? Palette.AccentFill : Palette.PrimaryBottom);
                if (!Enabled) { top = Palette.SlotPressed; bottom = Palette.Slot; }
                Gfx.FillRoundGradient(g, r, 9, top, bottom);
                fg = Enabled ? Color.White : Palette.Faint;
            }
            else
            {
                Color top = active ? Palette.SlotPressed : (hover && Enabled ? Palette.BtnTopHover : Palette.BtnTop);
                Color bottom = active ? Palette.BtnBottomActive : (hover && Enabled ? Palette.BtnBottomHover : Palette.BtnBottom);
                if (!Enabled) { top = Palette.SlotPressed; bottom = Palette.SlotPressed; }
                Gfx.FillRoundGradient(g, r, 9, top, bottom);
                Gfx.StrokeRound(g, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), 9,
                    active ? Palette.AccentFill : (hover && Enabled ? Palette.BtnBorderHover : Palette.ControlBorder), 1f);
                fg = Enabled ? Palette.Text : Palette.Faint;
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(4, 0, Width - 8, Height), fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues && Enabled)
                Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 7,
                    Primary ? Palette.RingOnAccent : Palette.Accent, 1.6f);
        }
    }

    // 自绘圆角容器：子控件使用与内部填充一致的颜色时，可得到干净的圆角输入区/展示区。
    internal class RoundedPanel : Panel
    {
        public int Radius = 12;
        public Color FillColor = Palette.InputBg;
        public Color BorderColor = Palette.ControlBorder;
        public bool Highlight = false;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Window;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, r, Radius, FillColor);
            Gfx.StrokeRound(g, r, Radius, Highlight ? Palette.Accent : BorderColor, Highlight ? 1.6f : 1f);
        }
    }

    // 双缓冲容器，拖动窗口边缘改变大小时不会闪烁。
    internal class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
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

        // 组合键很长时逐级缩小字号，保证中间那行整串都看得见
        private static readonly Font[] KeyFonts = new Font[]
        {
            Fonts.DialogKey,
            new Font("Consolas", 16F, FontStyle.Bold),
            new Font("Consolas", 14F, FontStyle.Bold),
            new Font("Consolas", 12F, FontStyle.Bold),
            new Font("Consolas", 10F, FontStyle.Bold)
        };

        private static Font PickKeyFont(string text, int maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return Fonts.DialogKey;
            foreach (Font f in KeyFonts)
            {
                if (TextMeasure.Width(text, f) <= maxWidth) return f;
            }
            return KeyFonts[KeyFonts.Length - 1];
        }

        public HotkeyDialog(int mods, int vk)
        {
            curMods = mods;
            curVk = vk;

            Text = Lang.T("设置热键", "Set hotkey");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = Fonts.Secondary;
            KeyPreview = true;

            // 说明区有普通态和「单键」警告态两条文字，按较长的那条一次留够高度：
            // 切换提示时窗口不跳、文字也不会被裁
            int hintH = Math.Max(
                TextMeasure.Height(HintTextNormal, Fonts.Secondary, 392),
                TextMeasure.Height(HintTextPlain, Fonts.Secondary, 392));
            if (hintH < 44) hintH = 44;
            int btnY = 102 + hintH + 18;
            ClientSize = new Size(444, btnY + 38 + 22);

            RoundedPanel bigCard = new RoundedPanel();
            bigCard.SetBounds(24, 20, 396, 68);
            bigCard.Radius = 12;
            bigCard.FillColor = Palette.InputBg;
            bigCard.BorderColor = Palette.ControlBorder;
            bigCard.BackColor = Palette.Window;

            big = new Label();
            big.SetBounds(12, 8, 372, 52);
            big.TextAlign = ContentAlignment.MiddleCenter;
            big.Font = Fonts.DialogKey;
            big.BackColor = Palette.InputBg;
            big.ForeColor = Palette.AccentText;
            big.BorderStyle = BorderStyle.None;
            bigCard.Controls.Add(big);
            Controls.Add(bigCard);

            hint = new Label();
            hint.SetBounds(26, 102, 392, hintH);
            hint.ForeColor = Palette.Dim;
            hint.BackColor = Palette.Window;
            hint.Font = Fonts.Secondary;
            Controls.Add(hint);

            SoftButton cancel = MakeDlgButton(Lang.T("取消", "Cancel"), 218, 92, false, btnY);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel);

            SoftButton clear = MakeDlgButton(Lang.T("清除热键", "Clear hotkey"), 24, 132, false, btnY);
            clear.Click += delegate
            {
                Cleared = true;
                ResultVk = 0;
                ResultMods = 0;
                DialogResult = DialogResult.OK;
            };
            Controls.Add(clear);

            SoftButton ok = MakeDlgButton(Lang.T("确定", "OK"), 324, 96, true, btnY);
            ok.Click += delegate
            {
                Cleared = false;
                ResultMods = curMods;
                ResultVk = curVk;
                DialogResult = DialogResult.OK;
            };
            Controls.Add(ok);
            cancel.TabIndex = 1;
            clear.TabIndex = 0;
            ok.TabIndex = 2;
            this.Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.Clear(Palette.Window);
            };
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            UpdateDisplay();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitle.Apply(Handle);
        }

        private SoftButton MakeDlgButton(string text, int x, int w, bool primary, int y)
        {
            SoftButton b = new SoftButton();
            b.Text = text;
            b.SetBounds(x, y, w, 38);
            b.BackColor = Palette.Window;
            b.Primary = primary;
            b.Font = Fonts.SecondaryStrong;
            return b;
        }

        private string HintTextNormal
        {
            get
            {
                return Lang.T("直接在键盘上按下想用的组合键，然后点「确定」。\r\nEsc 取消；「清除热键」可移除已设置的键。",
                    "Press the combo you want on the keyboard, then click OK.\r\nEsc cancels; “Clear hotkey” removes the current key.");
            }
        }

        private string HintTextPlain
        {
            get
            {
                return Lang.T("注意：单键会成为全局热键，会占用该键在其它软件中的正常输入。\r\n建议改用 F1–F12，或加上 Ctrl / Alt 组合键。",
                    "Note: a single key becomes a global hotkey and will swallow that key in other apps.\r\nPrefer F1–F12 or a Ctrl / Alt combo.");
            }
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
            if (curVk == 0)
            {
                big.Font = Fonts.DialogTitle;
                big.Text = Lang.T("（未设置）", "(none)");
            }
            else
            {
                big.Text = HotkeyUtil.Format(curMods, curVk);
                big.Font = PickKeyFont(big.Text, 356);
            }

            bool plain = curMods == 0 && !(curVk >= 112 && curVk <= 123);
            if (plain && curVk != 0)
            {
                hint.ForeColor = Palette.Warning;
                hint.Text = HintTextPlain;
            }
            else
            {
                hint.ForeColor = Palette.Dim;
                hint.Text = HintTextNormal;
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
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = Fonts.Secondary;
            DoubleBuffered = true;

            // 提示文字可能一行也可能三四行，按实际换行后的高度撑开窗口
            int promptH = TextMeasure.Height(prompt, Fonts.Secondary, 392);
            if (promptH < 40) promptH = 40;
            int fieldY = 20 + promptH + 12;
            int btnY = fieldY + 40 + 18;
            ClientSize = new Size(440, btnY + 38 + 22);

            Label lbl = new Label();
            lbl.Text = prompt;
            lbl.SetBounds(24, 20, 392, promptH);
            lbl.ForeColor = Palette.Dim;
            lbl.BackColor = Palette.Window;
            lbl.Font = Fonts.Secondary;
            Controls.Add(lbl);

            RoundedPanel field = new RoundedPanel();
            field.SetBounds(24, fieldY, 392, 40);
            field.Radius = 10;
            field.FillColor = Palette.InputBg;
            field.BorderColor = Palette.ControlBorder;
            field.BackColor = Palette.Window;

            box = new TextBox();
            box.SetBounds(14, 9, 364, 24);
            box.BackColor = Palette.InputBg;
            box.ForeColor = Palette.Text;
            box.BorderStyle = BorderStyle.None;
            box.Font = Fonts.Body;
            box.Text = initial;
            box.Enter += delegate { field.Highlight = true; field.Invalidate(); };
            box.Leave += delegate { field.Highlight = false; field.Invalidate(); };
            field.Controls.Add(box);
            field.Click += delegate { box.Focus(); };
            Controls.Add(field);

            SoftButton ok = new SoftButton();
            ok.Text = Lang.T("确定", "OK");
            ok.SetBounds(240, btnY, 84, 38);
            ok.BackColor = Palette.Window;
            ok.Primary = true;
            ok.Click += delegate { DialogResult = DialogResult.OK; };
            Controls.Add(ok);

            SoftButton cancel = new SoftButton();
            cancel.Text = Lang.T("取消", "Cancel");
            cancel.SetBounds(336, btnY, 84, 38);
            cancel.BackColor = Palette.Window;
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.Focus();
            box.SelectAll();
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
            BackColor = Palette.Window;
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
            g.Clear(Palette.Window);

            float cx = Width / 2f;
            float cy = Height / 2f;
            float R = Math.Min(Width, Height) / 2f - 6f;
            float Rin = R * 0.32f;

            // 径向演奏盘：底盘退到内容层之后，高亮扇区使用语义色，文字全部达到可读对比度。
            using (SolidBrush b = new SolidBrush(Palette.CardBg))
                g.FillEllipse(b, cx - R, cy - R, R * 2f, R * 2f);
            using (Pen p = new Pen(Palette.ControlBorder, 1.5f))
                g.DrawEllipse(p, cx - R, cy - R, R * 2f, R * 2f);

            if (items.Count > 0)
            {
                float step = 360f / items.Count;
                float start = -90f - step / 2f;
                for (int i = 0; i < items.Count; i++)
                {
                    float a0 = start + i * step;
                    SoundItem it = items[i];
                    bool isStop = (i == stopIndex);
                    bool hot = (i == current);
                    Color baseColor;
                    if (isStop) baseColor = Palette.WheelStopFill;
                    else if (it == null) baseColor = Palette.WheelEmptyFill;
                    else baseColor = Palette.Slot;
                    Color fill = hot ? (isStop ? Palette.StopFill : Palette.AccentFill) : baseColor;
                    Color edge = hot ? Palette.WheelHotEdge : Palette.WheelSeam;

                    using (GraphicsPath gp = Sector(cx, cy, R - 2f, Rin, a0 + 0.9f, step - 1.8f))
                    {
                        using (SolidBrush b = new SolidBrush(fill))
                            g.FillPath(b, gp);
                        using (Pen p = new Pen(edge, hot ? 1.4f : 1f))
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
                        subtitle = Lang.T("全部静音", "Silence all");
                        titleColor = hot ? Color.White : Palette.StopText;
                        subColor = hot ? Color.White : Palette.StopText;
                    }
                    else if (it == null)
                    {
                        title = Lang.T("（空）", "(empty)");
                        subtitle = "—";
                        titleColor = Palette.Faint;
                        subColor = Palette.Faint;
                    }
                    else
                    {
                        title = it.Name;
                        string hk = HotkeyUtil.Format(it.Mods, it.Vk);
                        subtitle = hk.Length > 0 ? hk : "—";
                        titleColor = hot ? Color.White : Palette.Text;
                        subColor = hot ? Color.White : Palette.Dim;
                    }

                    TextRenderer.DrawText(g, title, hot ? Fonts.WheelNameHot : Fonts.WheelName, nameRect, titleColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, subtitle, Fonts.Keycap, hkRect, subColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            // 圆心：只做提示，光标停在这里松手＝取消
            using (SolidBrush b = new SolidBrush(Palette.Window))
                g.FillEllipse(b, cx - Rin, cy - Rin, Rin * 2f, Rin * 2f);
            using (Pen p = new Pen(Palette.ControlBorder, 1.6f))
                g.DrawEllipse(p, cx - Rin, cy - Rin, Rin * 2f, Rin * 2f);

            bool onStop = (stopIndex >= 0 && current == stopIndex);
            bool onEmpty = (current >= 0 && current < items.Count && current != stopIndex && items[current] == null);
            string head = onStop ? Lang.T("松开 ", "Release ") + keyName + Lang.T(" 全部停止", " to stop all") : Lang.T("松开 ", "Release ") + keyName + Lang.T(" 播放", " to play");
            TextRenderer.DrawText(g, head, Fonts.SecondaryStrong,
                Rectangle.Round(new RectangleF(cx - Rin + 8f, cy - 23f, Rin * 2f - 16f, 22f)),
                onStop ? Palette.Danger : Palette.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            string sub;
            if (onStop) sub = Lang.T("把正在响的音效全掐掉", "Cut every playing sound");
            else if (onEmpty) sub = Lang.T("这一格还没安排音效", "No sound in this slot");
            else if (current >= 0 && current < items.Count) sub = items[current].Name;
            else sub = Lang.T("移到扇区后松手", "Aim, then release to play.");
            TextRenderer.DrawText(g, sub, Fonts.Caption,
                Rectangle.Round(new RectangleF(cx - Rin + 8f, cy + 3f, Rin * 2f - 16f, 20f)),
                onStop ? Palette.StopText : Palette.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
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
        private bool hover = false;
        public event Action Changed;

        public KeyCaptureBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.CardBg;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = Lang.T("轮盘唤出键", "Wheel key");
            AccessibleDescription = Lang.T("按回车或空格开始录制，然后直接按下想用的键。", "Press Enter or Space to start capturing, then press the key you want.");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            Gfx.FillRoundGradient(g, r, 9, Palette.InputTop, Palette.InputBg);
            Gfx.StrokeRound(g, r, 9, Capturing ? Palette.Accent : (hover ? Palette.InputBorderHover : Palette.ControlBorder), Capturing ? 1.8f : 1f);
            string t = Capturing ? Lang.T("请按下一个键…", "Press a key…") : (Value == 0 ? Lang.T("未设置", "Not set") : HotkeyUtil.KeyName(Value));
            TextRenderer.DrawText(g, t, Fonts.InputValue, r, Capturing ? Palette.AccentText : (Value == 0 ? Palette.Faint : Palette.Text),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues && !Capturing)
                Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 7, Palette.Accent, 1.6f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) { base.OnMouseDown(e); return; }
            Focus();
            Capturing = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Capturing = false; Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Capturing)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    ClickCapture();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                Capturing = false;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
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

        private void ClickCapture()
        {
            Capturing = true;
            Invalidate();
        }
    }

    // ==================== 手柄按键捕获框 ====================
    internal class PadButtonBox : Control
    {
        public int Value = XInput.B_LB;
        public bool Capturing = false;
        public string Notice = "";
        private bool hover = false;
        public event Action Changed;

        private System.Windows.Forms.Timer watch;
        private int prevDown = 0;
        private int waited = 0;

        public PadButtonBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.CardBg;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = Lang.T("手柄唤出键", "Gamepad key");
            AccessibleDescription = Lang.T("按回车或空格开始录制，然后在手柄上按下想用的键。", "Press Enter or Space to start capturing, then press a button on the gamepad.");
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
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            Gfx.FillRoundGradient(g, r, 9, Palette.InputTop, Palette.InputBg);
            Gfx.StrokeRound(g, r, 9, Capturing ? Palette.Accent : (hover ? Palette.InputBorderHover : Palette.ControlBorder), Capturing ? 1.8f : 1f);
            string t = Capturing ? Lang.T("请按手柄上的键…", "Press a button on the gamepad…") : (Notice != "" ? Notice : XInput.ButtonName(Value));
            Color tc = Capturing ? Palette.AccentText : (Value == 0 ? Palette.Faint : (Notice != "" ? Palette.Warning : Palette.Text));
            TextRenderer.DrawText(g, t, Fonts.InputValue, r, tc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues && !Capturing)
                Gfx.StrokeRound(g, new Rectangle(3, 3, Width - 7, Height - 7), 7, Palette.Accent, 1.6f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) { base.OnMouseDown(e); return; }
            Focus();
            StartCapture();
            base.OnMouseDown(e);
        }

        private void StartCapture()
        {
            Capturing = true;
            Notice = "";
            prevDown = 0;
            waited = 0;
            watch.Start();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Capturing)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    StartCapture();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                Capturing = false;
                watch.Stop();
                Notice = "";
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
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

    // ==================== 深色开关（可点击、可 Tab、可空格切换） ====================
    internal class DarkCheckBox : Control
    {
        private bool isChecked = false;
        private bool hover = false;
        private bool down = false;
        public event Action Changed;

        public DarkCheckBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Palette.Window;
            Cursor = Cursors.Hand;
            Font = Fonts.Body;
            Height = 32;
            TabStop = true;
            AccessibleRole = AccessibleRole.CheckButton;
        }

        public bool Checked
        {
            get { return isChecked; }
            set { if (isChecked != value) { isChecked = value; AccessibleDescription = value ? Lang.T("已开启", "On") : Lang.T("已关闭", "Off"); Invalidate(); } }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            AccessibleName = Text;
            AccessibleDescription = isChecked ? Lang.T("已开启", "On") : Lang.T("已关闭", "Off");
            base.OnTextChanged(e);
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new CheckAccessibleObject(this);
        }

        private void ToggleFromAccessibility()
        {
            if (Enabled) Toggle();
        }

        private class CheckAccessibleObject : ControlAccessibleObject
        {
            private readonly DarkCheckBox owner;
            public CheckAccessibleObject(DarkCheckBox owner) : base(owner) { this.owner = owner; }
            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates s = base.State;
                    if (owner.Checked) s |= AccessibleStates.Checked;
                    else s &= ~AccessibleStates.Checked;
                    return s;
                }
            }
            public override string DefaultAction
            {
                get { return owner.Checked ? Lang.T("关闭", "Turn off") : Lang.T("开启", "Turn on"); }
            }
            public override void DoDefaultAction() { owner.ToggleFromAccessibility(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            // 40×24 胶囊轨道 + 18px 白色圆钮；开/关同时改变颜色和圆钮位置，不只靠颜色。
            const int trackW = 40, trackH = 24;
            Rectangle tr = new Rectangle(2, (Height - trackH) / 2, trackW, trackH);
            Color track = isChecked
                ? (down ? Palette.AccentPressed : (hover ? Palette.AccentHover : Palette.AccentFill))
                : (down ? Palette.SlotPressed : (hover ? Palette.SwitchTrackHover : Palette.SwitchTrack));
            Gfx.FillRound(g, tr, trackH / 2, track);
            if (!isChecked) Gfx.StrokeRound(g, tr, trackH / 2, Palette.SwitchBorderOff, 1f);

            const int knob = 18;
            int knobX = isChecked ? tr.Right - knob - 3 : tr.X + 3;
            int knobY = tr.Y + (trackH - knob) / 2;
            using (SolidBrush shadow = new SolidBrush(Palette.ShadowSoft))
                g.FillEllipse(shadow, knobX, knobY + 1, knob, knob);
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillEllipse(b, knobX, knobY, knob, knob);

            TextRenderer.DrawText(g, Text, Font, new Rectangle(tr.Right + 11, 0, Math.Max(0, Width - tr.Right - 12), Height),
                Palette.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
                Gfx.StrokeRound(g, new Rectangle(tr.X - 4, tr.Y - 4, tr.Width + 8, tr.Height + 8), (tr.Height + 8) / 2, Palette.Accent, 1.6f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) { base.OnMouseDown(e); return; }
            Focus();
            down = true;
            Toggle();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        private void Toggle()
        {
            isChecked = !isChecked;
            AccessibleDescription = isChecked ? Lang.T("已开启", "On") : Lang.T("已关闭", "Off");
            Invalidate();
            if (Changed != null) Changed();
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { down = false; Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Toggle();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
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
        private SoftButton btnStick;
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
        private SoftButton btnLangZh;
        private SoftButton btnLangEn;
        private SoftButton btnThemeDark;
        private SoftButton btnThemeLight;
        private SoftButton btnThemeAuto;
        public string ThemeMode;
        private Label tipLine;
        private bool enChoice;

        private const int CardX = 24;
        private const int CardW = 612;

        public SettingsForm(int wheelVk, int size, int opacity, int slots, bool wheelStop, bool autoStart, bool closeToTray, bool topMost, int padButton, bool padStickRight, string theme)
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
            ThemeMode = theme;
            enChoice = Lang.En;

            Text = Lang.T("设置", "Settings");
            ClientSize = new Size(660, 700);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = Fonts.Secondary;
            DoubleBuffered = true;

            // —— 轮盘分组 ——
            Label secWheel = MakeLabel(Lang.T("轮盘", "Wheel"), 40, 16, 260, 24, Palette.Dim, Fonts.SecondaryStrong, Palette.Window);
            Label secGeneral = MakeLabel(Lang.T("通用", "General"), 40, 438, 260, 24, Palette.Dim, Fonts.SecondaryStrong, Palette.Window);

            Label l1 = MakeLabel(Lang.T("唤出键", "Wheel key"), 40, 56, 104, 38, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            keyBox = new KeyCaptureBox();
            keyBox.SetBounds(152, 56, 180, 38);
            keyBox.Value = WheelVk;
            keyBox.Changed += delegate
            {
                WheelVk = keyBox.Value;
                SetStatusLine();
            };

            SoftButton btnOff = MakeBtn(Lang.T("关闭轮盘", "Off"), 340, 56, 96, 38, false, Palette.CardBg);
            btnOff.AccessibleName = Lang.T("关闭轮盘", "Turn wheel off");
            btnOff.Click += delegate
            {
                keyBox.Value = 0;
                WheelVk = 0;
                keyBox.Capturing = false;
                keyBox.Invalidate();
                SetStatusLine();
            };

            Label escHint = MakeLabel(Lang.T("Esc 取消录制", "Esc cancels"), 444, 56, 176, 38, Palette.Faint, Fonts.Caption, Palette.CardBg);
            escHint.TextAlign = ContentAlignment.MiddleRight;

            Label lPad = MakeLabel(Lang.T("手柄唤出键", "Gamepad key"), 40, 101, 104, 38, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            padBox = new PadButtonBox();
            padBox.SetBounds(152, 101, 180, 38);
            padBox.Value = PadButton;
            padBox.Changed += delegate
            {
                PadButton = padBox.Value;
                SetStatusLine();
            };
            SoftButton btnPadOff = MakeBtn(Lang.T("关闭手柄", "Off"), 340, 101, 96, 38, false, Palette.CardBg);
            btnPadOff.AccessibleName = Lang.T("关闭手柄", "Turn gamepad off");
            btnPadOff.Click += delegate
            {
                padBox.CancelCapture();
                padBox.Value = 0;
                padBox.Invalidate();
                PadButton = 0;
                SetStatusLine();
            };
            Label padHint = MakeLabel(Lang.T("可直接按手柄按键", "Press to assign"), 444, 101, 176, 38, Palette.Faint, Fonts.Caption, Palette.CardBg);
            padHint.TextAlign = ContentAlignment.MiddleRight;

            Label lStick = MakeLabel(Lang.T("选格摇杆", "Select stick"), 40, 146, 104, 38, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            btnStick = MakeBtn(PadStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick"), 152, 146, 180, 38, false, Palette.CardBg);
            btnStick.Click += delegate
            {
                PadStickRight = !PadStickRight;
                btnStick.Text = PadStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick");
                SetStatusLine();
            };
            Label stickHint = MakeLabel(Lang.T("点击切换左右摇杆", "Click to switch sticks"), 340, 146, 280, 38, Palette.Faint, Fonts.Caption, Palette.CardBg);

            Label l0 = MakeLabel(Lang.T("轮盘格数", "Wheel slots"), 40, 204, 108, 36, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            slotSlider = new VolumeSlider();
            slotSlider.BackColor = Palette.CardBg;
            slotSlider.SetBounds(156, 204, 300, 36);
            slotSlider.SmallChange = 17;
            slotSlider.TickCount = 7;
            slotSlider.AccessibleName = Lang.T("轮盘格数", "Wheel slots");
            slotSlider.Value = SliderFromSlots(WheelSlots);
            slotSlider.AccessibleValueText = SlotsText(WheelSlots);
            slotVal = MakeLabel(SlotsText(WheelSlots), 464, 204, 156, 36, Palette.AccentText, Fonts.SecondaryStrong, Palette.CardBg);
            slotSlider.ValueChanged += delegate
            {
                WheelSlots = SlotsFromSlider(slotSlider.Value);
                slotVal.Text = SlotsText(WheelSlots);
                slotSlider.AccessibleValueText = slotVal.Text;
                SetStatusLine();
            };

            Label l2 = MakeLabel(Lang.T("轮盘直径", "Wheel size"), 40, 243, 108, 36, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            sizeSlider = new VolumeSlider();
            sizeSlider.BackColor = Palette.CardBg;
            sizeSlider.SetBounds(156, 243, 300, 36);
            sizeSlider.SmallChange = 1;
            sizeSlider.AccessibleName = Lang.T("轮盘直径", "Wheel size");
            sizeSlider.Value = SliderFromSize(WheelSize);
            sizeSlider.AccessibleValueText = WheelSize + " px";
            sizeVal = MakeLabel(WheelSize + " px", 464, 243, 156, 36, Palette.AccentText, Fonts.SecondaryStrong, Palette.CardBg);
            sizeSlider.ValueChanged += delegate
            {
                WheelSize = SizeFromSlider(sizeSlider.Value);
                sizeVal.Text = WheelSize + " px";
                sizeSlider.AccessibleValueText = sizeVal.Text;
                SetStatusLine();
            };

            Label l3 = MakeLabel(Lang.T("不透明度", "Opacity"), 40, 282, 108, 36, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            opSlider = new VolumeSlider();
            opSlider.BackColor = Palette.CardBg;
            opSlider.SetBounds(156, 282, 300, 36);
            opSlider.SmallChange = 1;
            opSlider.AccessibleName = Lang.T("轮盘不透明度", "Wheel opacity");
            opSlider.Value = SliderFromOpacity(WheelOpacity);
            opSlider.AccessibleValueText = WheelOpacity + "%";
            opVal = MakeLabel(WheelOpacity + "%", 464, 282, 156, 36, Palette.AccentText, Fonts.SecondaryStrong, Palette.CardBg);
            opSlider.ValueChanged += delegate
            {
                WheelOpacity = OpacityFromSlider(opSlider.Value);
                opVal.Text = WheelOpacity + "%";
                opSlider.AccessibleValueText = opVal.Text;
                SetStatusLine();
            };

            chkWheelStop = new DarkCheckBox();
            chkWheelStop.Text = Lang.T("「全停」占最后一格", "“Stop all” takes the last slot");
            chkWheelStop.SetBounds(40, 328, 576, 32);
            chkWheelStop.BackColor = Palette.CardBg;
            chkWheelStop.Checked = WheelStop;
            chkWheelStop.Changed += delegate
            {
                WheelStop = chkWheelStop.Checked;
                SetStatusLine();
            };

            tipLine = MakeLabel("", 40, 380, 580, 46, Palette.Dim, Fonts.Caption, Palette.Window);

            // —— 通用分组 ——
            chkAuto = new DarkCheckBox();
            chkAuto.Text = Lang.T("开机自启", "Run at startup");
            chkAuto.SetBounds(40, 470, 272, 32);
            chkAuto.BackColor = Palette.CardBg;
            chkAuto.Checked = AutoStart;

            chkTray = new DarkCheckBox();
            chkTray.Text = Lang.T("关闭时收起到托盘", "Close to tray");
            chkTray.SetBounds(40, 504, 272, 32);
            chkTray.BackColor = Palette.CardBg;
            chkTray.Checked = CloseToTray;

            chkTop = new DarkCheckBox();
            chkTop.Text = Lang.T("窗口置顶", "Always on top");
            chkTop.SetBounds(40, 538, 272, 32);
            chkTop.BackColor = Palette.CardBg;
            chkTop.Checked = TopMostWindow;

            // 右列：语言（两个按钮，选中那个变蓝）
            Label lblLang = MakeLabel(Lang.T("语言", "Language"), 324, 470, 90, 32, Palette.Dim, Fonts.Secondary, Palette.CardBg);
            btnLangZh = MakeBtn("中文", 420, 470, 96, 32, !enChoice, Palette.CardBg);
            btnLangZh.AccessibleName = Lang.T("中文界面", "Chinese interface");
            btnLangZh.Click += delegate
            {
                enChoice = false;
                UpdateLangButtons();
            };
            btnLangEn = MakeBtn("English", 520, 470, 100, 32, enChoice, Palette.CardBg);
            btnLangEn.AccessibleName = Lang.T("英文界面", "English interface");
            btnLangEn.Click += delegate
            {
                enChoice = true;
                UpdateLangButtons();
            };
            Label langHint = MakeLabel(Lang.T("切换语言后需重启生效", "Restart to apply"), 40, 576, 272, 20, Palette.Faint, Fonts.Caption, Palette.CardBg);

            // —— 主题（即时生效，不用重启） ——
            Label lblTheme = MakeLabel(Lang.T("主题", "Theme"), 324, 538, 90, 32, Palette.Dim, Fonts.Secondary, Palette.CardBg);

            btnThemeDark = MakeBtn(Lang.T("深色", "Dark"), 420, 538, 64, 32, false, Palette.CardBg);
            btnThemeDark.AccessibleName = Lang.T("深色主题", "Dark theme");
            btnThemeDark.Click += delegate { SetThemeChoice(Theme.DarkName); };

            btnThemeLight = MakeBtn(Lang.T("浅色", "Light"), 488, 538, 64, 32, false, Palette.CardBg);
            btnThemeLight.AccessibleName = Lang.T("浅色主题", "Light theme");
            btnThemeLight.Click += delegate { SetThemeChoice(Theme.LightName); };

            btnThemeAuto = MakeBtn(Lang.T("自动", "Auto"), 556, 538, 64, 32, false, Palette.CardBg);
            btnThemeAuto.AccessibleName = Lang.T("跟随系统主题", "Follow system theme");
            btnThemeAuto.Click += delegate { SetThemeChoice(Theme.SystemName); };

            UpdateThemeButtons();
            UpdateLangButtons();

            SoftButton btnReset = MakeBtn(Lang.T("恢复默认", "Defaults"), 28, 638, 112, 38, false, Palette.Window);
            btnReset.Click += delegate { ResetDefaults(); };
            SoftButton btnCancel = MakeBtn(Lang.T("取消", "Cancel"), 408, 638, 96, 38, false, Palette.Window);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            SoftButton btnOk = MakeBtn(Lang.T("确定", "OK"), 512, 638, 108, 38, true, Palette.Window);
            btnOk.Click += delegate { ApplyAndClose(); };

            Controls.Add(secWheel);
            Controls.Add(l1);
            Controls.Add(keyBox);
            Controls.Add(btnOff);
            Controls.Add(escHint);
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
            Controls.Add(secGeneral);
            Controls.Add(chkAuto);
            Controls.Add(chkTray);
            Controls.Add(chkTop);
            Controls.Add(lblLang);
            Controls.Add(btnLangZh);
            Controls.Add(btnLangEn);
            Controls.Add(langHint);
            Controls.Add(lblTheme);
            Controls.Add(btnThemeDark);
            Controls.Add(btnThemeLight);
            Controls.Add(btnThemeAuto);
            Controls.Add(btnReset);
            Controls.Add(btnCancel);
            Controls.Add(btnOk);

            keyBox.TabIndex = 0;
            btnOff.TabIndex = 1;
            padBox.TabIndex = 2;
            btnPadOff.TabIndex = 3;
            btnStick.TabIndex = 4;
            slotSlider.TabIndex = 5;
            sizeSlider.TabIndex = 6;
            opSlider.TabIndex = 7;
            chkWheelStop.TabIndex = 8;
            chkAuto.TabIndex = 9;
            chkTray.TabIndex = 10;
            chkTop.TabIndex = 11;
            btnLangZh.TabIndex = 12;
            btnLangEn.TabIndex = 13;
            btnThemeDark.TabIndex = 14;
            btnThemeLight.TabIndex = 15;
            btnThemeAuto.TabIndex = 16;
            btnReset.TabIndex = 17;
            btnCancel.TabIndex = 18;
            btnOk.TabIndex = 19;
            AcceptButton = btnOk;
            CancelButton = btnCancel;

            SetStatusLine();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawCard(g, new Rectangle(CardX, 44, CardW, 330));
            DrawCard(g, new Rectangle(CardX, 462, CardW, 156));
            using (Pen divider = new Pen(Palette.Divider))
                g.DrawLine(divider, 40, 195, 620, 195);
        }

        // 主题：点了就立刻换（三个按钮里选中的那个会变成蓝色实心）
        private void SetThemeChoice(string mode)
        {
            ThemeMode = mode;
            Theme.Mode = mode;
            ThemeRefresh.All();
            MainForm mf = Owner as MainForm;
            if (mf != null) mf.OnThemeChanged();
            UpdateThemeButtons();
        }

        private void UpdateThemeButtons()
        {
            if (btnThemeDark == null) return;
            btnThemeDark.Primary = (ThemeMode == Theme.DarkName);
            btnThemeLight.Primary = (ThemeMode == Theme.LightName);
            btnThemeAuto.Primary = (ThemeMode == Theme.SystemName);
            btnThemeDark.Invalidate();
            btnThemeLight.Invalidate();
            btnThemeAuto.Invalidate();
        }

        private void UpdateLangButtons()
        {
            if (btnLangZh == null) return;
            btnLangZh.Primary = !enChoice;
            btnLangEn.Primary = enChoice;
            btnLangZh.Invalidate();
            btnLangEn.Invalidate();
        }

        private static void DrawCard(Graphics g, Rectangle r)
        {
            Gfx.FillRound(g, r, 14, Palette.CardBg);
            Gfx.StrokeRound(g, r, 14, Palette.Border, 1f);
        }

        private void ResetDefaults()
        {
            WheelVk = 18;
            WheelSize = 640;
            WheelOpacity = 96;
            WheelSlots = 8;
            WheelStop = true;
            keyBox.Capturing = false;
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
            padBox.CancelCapture();
            padBox.Value = PadButton;
            padBox.Invalidate();
            btnStick.Text = Lang.T("左摇杆", "Left stick");
            chkAuto.Checked = false;
            chkTray.Checked = true;
            chkTop.Checked = false;
            chkWheelStop.Checked = true;
            enChoice = false;
            UpdateLangButtons();
            ThemeMode = Theme.DarkName;
            Theme.Mode = ThemeMode;
            ThemeRefresh.All();
            UpdateThemeButtons();
            SetStatusLine();
        }

        private void SetStatusLine()
        {
            if (tipLine == null) return;
            string slotsDesc = WheelStop
                ? ((WheelSlots - 1) + Lang.T(" 个音效格 + 全停", " sounds + Stop all"))
                : (WheelSlots + Lang.T(" 个音效格", " slots"));
            if (WheelVk == 0)
                tipLine.Text = Lang.T("轮盘已关闭，设一个唤出键即可开启。", "Wheel off — set a key to turn it on.");
            else if (PadButton == 0)
                tipLine.Text = Lang.T("长按 ", "Hold ") + HotkeyUtil.KeyName(WheelVk) + Lang.T(" 弹出 · ", " · ") + slotsDesc
                    + Lang.T(" · 手柄关闭 · 点列表里的「轮盘」格可指定格子", " · gamepad off · click a “Wheel” cell in the list");
            else
                tipLine.Text = Lang.T("长按 ", "Hold ") + HotkeyUtil.KeyName(WheelVk) + Lang.T(" 弹出 · ", " · ") + slotsDesc
                    + Lang.T(" · 手柄 ", " · ")
                    + XInput.ButtonName(PadButton) + " + " + (PadStickRight ? Lang.T("右摇杆", "Right stick") : Lang.T("左摇杆", "Left stick")) + Lang.T("选格", " to select")
                    + Lang.T(" · 点列表里的「轮盘」格可指定格子", " · click a “Wheel” cell in the list");
            if (Lang.En) tipLine.Text = tipLine.Text.Replace(" · right-click", Environment.NewLine + "right-click");
        }

        private static int SlotsClamp(int s)
        {
            if (s < 2) s = 2;
            if (s > 8) s = 8;
            return s;
        }

        private static string SlotsText(int s)
        {
            return s + Lang.T(" 格", " slots");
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
                    Lang.T("语言已切换，重启后生效。", "Restart to apply the new language."),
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

        private static Label MakeLabel(string text, int x, int y, int w, int h, Color color, Font font, Color back)
        {
            Label l = new Label();
            l.Text = text;
            l.SetBounds(x, y, w, h);
            l.ForeColor = color;
            l.BackColor = back;
            l.AutoSize = false;
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            l.Font = font;
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private static SoftButton MakeBtn(string text, int x, int y, int w, int h, bool primary, Color back)
        {
            SoftButton b = new SoftButton();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.BackColor = back;
            b.Primary = primary;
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
        private Bitmap headerAppIcon;
        private Panel searchWrap;
        private TextBox searchBox;
        private Label searchHint;
        private Label searchClear;
        private bool searchFocus = false;
        private Label lblVolume;
        private VolumeSlider trackVolume;

        private IconButton btnPlay;
        private IconButton btnStop;
        private IconButton btnImport;
        private IconButton btnRemove;
        private IconButton btnSettings;

        private GroupSidebar sidebar;
        private SoundListBox soundList;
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
        private int themeTicks;                          // 跟随系统时用来控制检查频率

        public MainForm()
        {
            configPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "soundboard.cfg");
            Lang.En = Lang.ReadFrom(configPath);
            Theme.ReadFrom(configPath);   // 深色 / 浅色 / 跟随系统：界面构建前就要定下来
            Theme.Apply();
            Text = Lang.T("音效板 · SoundBoard", "SoundBoard");
            ClientSize = new Size(1120, 720);
            MinimumSize = new Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen;
            SizeGripStyle = SizeGripStyle.Hide;
            BackColor = Palette.Window;
            ForeColor = Palette.Text;
            Font = Fonts.Body;
            KeyPreview = true;
            DoubleBuffered = true;

            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            try
            {
                using (Stream icoRes = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                {
                    if (icoRes != null)
                    {
                        using (Icon resIcon = new Icon(icoRes, 30, 30))
                        {
                            headerAppIcon = resIcon.ToBitmap();
                        }
                    }
                }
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
            DarkTitle.Apply(Handle);
        }

        private void BuildUi()
        {
            tips = new ToolTip();
            tips.AutoPopDelay = 6000;
            tips.InitialDelay = 450;
            tips.ReshowDelay = 100;

            Panel main = new BufferedPanel();
            main.Dock = DockStyle.Fill;
            main.BackColor = Palette.Window;

            sidebar = new GroupSidebar();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 208;
            sidebar.GroupClicked += delegate(string g) { SwitchGroup(g); };
            sidebar.NewGroupClicked += delegate { NewGroup(); };
            sidebar.RenameRequested += delegate(string g) { RenameGroup(g); };
            sidebar.DeleteRequested += delegate(string g) { DeleteGroup(g); };


            soundList = new SoundListBox();
            soundList.Dock = DockStyle.Fill;
            soundList.PlayRequested += delegate(SoundItem it) { PlayItem(it); };
            soundList.StopRequested += delegate(SoundItem it) { StopItem(it); };
            soundList.SelectionChanged += delegate { UpdateStatusBar(); };
            soundList.DeleteRequested += delegate { RemoveSelected(); };
            soundList.HotkeyRequested += delegate { SetHotkeyForSelected(); };
            soundList.ReorderRequested += delegate(SoundItem src, SoundItem anchor, bool after) { ReorderItem(src, anchor, after); };

            Panel right = new BufferedPanel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Palette.Window;
            right.Padding = new Padding(18, 16, 18, 14);
            right.Controls.Add(soundList);

            main.Controls.Add(right);
            main.Controls.Add(sidebar);

            statusBar = new BufferedPanel();
            statusBar.Dock = DockStyle.Bottom;
            statusBar.Height = 30;
            statusBar.BackColor = Palette.StatusBg;
            statusBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Palette.Divider))
                    e.Graphics.DrawLine(p, 0, 0, statusBar.Width, 0);
            };

            statusLeft = new Label();
            statusLeft.AutoSize = false;
            statusLeft.AutoEllipsis = true;
            statusLeft.UseMnemonic = false;
            statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            statusLeft.ForeColor = Palette.Dim;
            statusLeft.Font = Fonts.Caption;
            statusLeft.BackColor = Palette.StatusBg;

            statusRight = new Label();
            statusRight.AutoSize = false;
            statusRight.UseMnemonic = false;
            statusRight.TextAlign = ContentAlignment.MiddleRight;
            statusRight.ForeColor = Palette.Faint;
            statusRight.Font = Fonts.Caption;
            statusRight.BackColor = Palette.StatusBg;
            statusRight.Text = Lang.T("Ctrl+Tab 切换分组 · Ctrl+F 搜索 · Del 移除", "Ctrl+Tab group · Ctrl+F search · Del remove");

            statusBar.Controls.Add(statusLeft);
            statusBar.Controls.Add(statusRight);
            statusBar.Resize += delegate { LayoutStatusBar(); };

            header = new BufferedPanel();
            header.Dock = DockStyle.Top;
            header.Height = 66;
            header.BackColor = Palette.Chrome;
            header.Paint += delegate(object s, PaintEventArgs e) { PaintHeader(e.Graphics); };

            btnImport = MakeHeaderButton(IconKind.Add, Lang.T("导入", "Import"), 90);
            btnImport.Primary = true;
            btnImport.Click += delegate { DoImport(); };
            header.Controls.Add(btnImport);

            btnPlay = MakeHeaderButton(IconKind.Play, Lang.T("试听", "Preview"), 88);
            btnPlay.Click += delegate
            {
                SoundItem it = soundList.SelectedItem;
                if (it == null) SetStatus(Lang.T("请先在列表里选中一个音效", "Select a sound in the list first"));
                else PlayItem(it);
            };
            header.Controls.Add(btnPlay);

            btnStop = MakeHeaderButton(IconKind.Stop, Lang.T("全停", "Stop all"), 90);
            btnStop.Click += delegate
            {
                AudioEngine.StopAll();
                soundList.Invalidate();
                SetStatus(Lang.T("已停止全部正在播放的音效", "Stopped all playing sounds"));
            };
            header.Controls.Add(btnStop);

            btnRemove = MakeHeaderButton(IconKind.Remove, Lang.T("移除", "Remove"), 88);
            btnRemove.Click += delegate { RemoveSelected(); };
            header.Controls.Add(btnRemove);

            btnSettings = MakeHeaderButton(IconKind.Gear, Lang.T("设置", "Settings"), 88);
            btnSettings.Click += delegate { ShowSettings(); };
            header.Controls.Add(btnSettings);

            tips.SetToolTip(btnImport, Lang.T("导入音频文件（也可以直接拖进窗口）", "Import audio files (or drop them into the window)"));
            tips.SetToolTip(btnPlay, Lang.T("播放选中的音效（也可以双击条目或按 Enter）", "Play the selected sound (or double-click it / press Enter)"));
            tips.SetToolTip(btnStop, Lang.T("停止所有正在播放的音效", "Stop every playing sound"));
            tips.SetToolTip(btnRemove, Lang.T("从音效板移除选中条目（不会删除磁盘上的音频文件）", "Remove selected entries from the board (audio files on disk are kept)"));

            // 搜索框：输入即筛选；有内容时出现清除按钮，Esc 也可清除。
            searchWrap = new BufferedPanel();
            searchWrap.BackColor = Palette.Chrome;
            searchWrap.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, searchWrap.Width - 1, searchWrap.Height - 1);
                Gfx.FillRound(g, r, 10, Palette.InputBg);
                Gfx.StrokeRound(g, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), 10,
                    searchFocus ? Palette.Accent : Palette.ControlBorder, searchFocus ? 1.6f : 1f);
                Color ic = searchFocus ? Palette.AccentText : Palette.Faint;
                using (Pen p = new Pen(ic, 1.6f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    float cy = searchWrap.Height / 2f;
                    g.DrawEllipse(p, 12f, cy - 6.5f, 10f, 10f);
                    g.DrawLine(p, 20f, cy + 2.5f, 24f, cy + 6.5f);
                }
            };
            header.Controls.Add(searchWrap);

            searchBox = new TextBox();
            searchBox.BorderStyle = BorderStyle.None;
            searchBox.BackColor = Palette.InputBg;
            searchBox.ForeColor = Palette.Text;
            searchBox.Font = Fonts.Body;
            searchBox.AccessibleName = Lang.T("搜索音效", "Search sounds");
            searchBox.AccessibleDescription = Lang.T("输入即筛选当前分组；按 Esc 清除搜索。", "Typing filters the current group immediately; press Esc to clear.");
            searchBox.TextChanged += delegate
            {
                filterText = searchBox.Text.Trim();
                bool empty = searchBox.Text.Length == 0;
                searchHint.Visible = empty;
                if (searchClear != null) searchClear.Visible = !empty;
                RefreshAll();
            };
            searchBox.Enter += delegate { searchFocus = true; searchWrap.Invalidate(); };
            searchBox.Leave += delegate { searchFocus = false; searchWrap.Invalidate(); };
            searchBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape && searchBox.Text.Length > 0)
                {
                    searchBox.Clear();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            searchWrap.Controls.Add(searchBox);

            searchHint = new Label();
            searchHint.Text = Lang.T("搜索音效", "Search sounds");
            searchHint.ForeColor = Palette.Faint;
            searchHint.BackColor = Palette.InputBg;
            searchHint.Font = Fonts.Body;
            searchHint.AutoSize = true;
            searchHint.UseMnemonic = false;
            searchHint.Click += delegate { searchBox.Focus(); };
            searchWrap.Controls.Add(searchHint);
            searchHint.BringToFront();

            searchClear = new Label();
            searchClear.Text = "×";
            searchClear.AutoSize = false;
            searchClear.TextAlign = ContentAlignment.MiddleCenter;
            searchClear.ForeColor = Palette.Dim;
            searchClear.BackColor = Palette.InputBg;
            searchClear.Font = Fonts.SecondaryStrong;
            searchClear.Cursor = Cursors.Hand;
            searchClear.Visible = false;
            searchClear.AccessibleName = Lang.T("清除搜索", "Clear search");
            searchClear.MouseEnter += delegate { searchClear.ForeColor = Palette.Text; };
            searchClear.MouseLeave += delegate { searchClear.ForeColor = Palette.Dim; };
            searchClear.Click += delegate
            {
                searchBox.Clear();
                searchBox.Focus();
            };
            searchWrap.Controls.Add(searchClear);
            searchClear.BringToFront();

            // 音量
            lblVolume = new Label();
            lblVolume.Text = Lang.T("音量 80", "Volume 80");
            lblVolume.AutoSize = false;
            lblVolume.UseMnemonic = false;
            lblVolume.TextAlign = ContentAlignment.MiddleRight;
            lblVolume.ForeColor = Palette.Dim;
            lblVolume.Font = Fonts.Caption;
            lblVolume.BackColor = Palette.Chrome;
            header.Controls.Add(lblVolume);

            trackVolume = new VolumeSlider();
            trackVolume.SmallChange = 5;
            trackVolume.AccessibleDescription = Lang.T("拖动，或用方向键微调主音量。", "Drag, or use the arrow keys, to adjust master volume.");
            trackVolume.Value = 80;
            trackVolume.ValueChanged += delegate
            {
                AudioEngine.Volume = trackVolume.Value;
                lblVolume.Text = Lang.T("音量 ", "Volume ") + trackVolume.Value;
            };
            header.Controls.Add(trackVolume);
            tips.SetToolTip(trackVolume, Lang.T("主音量：拖动，或滚轮 / 方向键微调", "Master volume: drag, or use the wheel / arrow keys"));
            tips.SetToolTip(lblVolume, Lang.T("主音量", "Master volume"));

            header.Resize += delegate { LayoutHeader(); };

            Controls.Add(main);
            Controls.Add(statusBar);
            Controls.Add(header);

            LayoutHeader();
            LayoutStatusBar();

            uiTimer = new System.Windows.Forms.Timer();
            uiTimer.Interval = 80;
            uiTimer.Tick += delegate { TickUpdate(); };
            uiTimer.Start();
        }

        private void PaintHeader(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Palette.Chrome);
            Rectangle logo = new Rectangle(18, 18, 30, 30);
            if (headerAppIcon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(headerAppIcon, logo);
            }
            else
            {
                Gfx.FillRoundGradient(g, logo, 9, Palette.BrandTop, Palette.BrandBottom);
                using (Pen edge = new Pen(Palette.BrandEdge, 1f))
                using (GraphicsPath path = Gfx.Round(logo, 9))
                    g.DrawPath(edge, path);
                int[] heights = new int[] { 6, 11, 18, 13, 7 };
                for (int i = 0; i < heights.Length; i++)
                    Gfx.FillRound(g, new Rectangle(23 + i * 4, 33 - heights[i] / 2, 3, heights[i]), 1, Color.White);
            }

            // 宽度足够时显示字标；窄窗口只保留品牌标记，把空间让给工具操作。
            if (header.ClientSize.Width >= 1060)
                TextRenderer.DrawText(g, "SoundBoard", Fonts.AppTitle, new Rectangle(56, 0, 140, header.Height), Palette.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            using (Pen p = new Pen(Palette.Divider))
                g.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);
        }

        private void LayoutStatusBar()
        {
            if (statusBar == null || statusLeft == null || statusRight == null) return;
            int w = statusBar.ClientSize.Width;
            int hintW = Math.Min(380, Math.Max(0, w - 380));
            statusRight.SetBounds(w - 18 - hintW, 1, hintW, statusBar.Height - 1);
            statusLeft.SetBounds(18, 1, Math.Max(80, statusRight.Left - 32), statusBar.Height - 1);
        }

        private IconButton MakeHeaderButton(IconKind kind, string caption, int width)
        {
            IconButton b = new IconButton();
            b.Kind = kind;
            b.Caption = caption;
            b.Size = new Size(width, 38);
            b.Location = new Point(0, 14);
            return b;
        }

        private void LayoutHeader()
        {
            if (header == null) return;
            bool wide = header.ClientSize.Width >= 1060;
            int x = wide ? 180 : 72;
            int h = 38;
            int y = (header.Height - h) / 2;
            IconButton[] lefts = new IconButton[] { btnImport, btnPlay, btnStop, btnRemove };
            foreach (IconButton b in lefts)
            {
                if (b == null) continue;
                b.Location = new Point(x, y);
                x += b.Width + 6;
            }
            x += 10;

            int right = header.ClientSize.Width - 18;

            // 设置固定在右上角，向左依次是主音量滑块与数值。
            if (btnSettings != null)
            {
                btnSettings.Location = new Point(right - btnSettings.Width, y);
                right -= btnSettings.Width + 12;
            }

            if (trackVolume != null)
            {
                trackVolume.SetBounds(right - 104, y + 7, 104, 24);
                right -= 104 + 6;
            }
            if (lblVolume != null)
            {
                lblVolume.SetBounds(right - 82, y, 82, h);
                right -= 82 + 12;
            }

            if (searchWrap != null)
            {
                int sw = Math.Max(120, Math.Min(220, right - x - 10));
                searchWrap.SetBounds(x, y + 1, sw, 36);
                searchBox.SetBounds(35, 8, Math.Max(24, sw - 72), 22);
                searchHint.Location = new Point(36, 7);
                if (searchClear != null) searchClear.SetBounds(sw - 33, 6, 24, 24);
            }
            header.Invalidate();
        }

        private void TickUpdate()
        {
            // 先处理播放时长限制（窗口藏在托盘里也要生效）
            AudioEngine.CheckLimits();

            // 跟随系统：系统深浅色变了就跟着换（约 1.5 秒看一眼注册表）
            if (Theme.Mode == Theme.SystemName)
            {
                themeTicks++;
                if (themeTicks >= 19)
                {
                    themeTicks = 0;
                    if (Theme.SystemPrefersDark() != Palette.Dark)
                    {
                        ThemeRefresh.All();
                        OnThemeChanged();
                    }
                }
            }

            if (!Visible) return;

            // 播放状态变化时重绘列表（播放/停止按钮切换）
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
            bool activeFilter = filterText.Length > 0;
            soundList.Filtered = activeFilter;
            soundList.SetItems(shown);
            RefreshGroupsOnly();
        }

        // 拖动排序：直接改全局 items 的顺序（保存 cfg 时就是按这个顺序写的），
        // 轮盘里「自动」的填充顺序也跟着变。
        private void ReorderItem(SoundItem src, SoundItem anchor, bool after)
        {
            if (src == null || anchor == null || src == anchor) return;
            int from = items.IndexOf(src);
            if (from < 0) return;
            items.RemoveAt(from);
            int at = items.IndexOf(anchor);
            if (at < 0) { items.Insert(from, src); return; }
            if (after) at++;
            if (at < 0) at = 0;
            if (at > items.Count) at = items.Count;
            items.Insert(at, src);
            RefreshAll();
            soundList.SelectById(src.Id);
            SetStatus(Lang.T("已移动：", "Moved: ") + src.Name);
            SaveConfig();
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
            statusLeft.Text = s;
        }

        private void SetStatus(string text)
        {
            statusLeft.Text = text;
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

            DarkMenu.Apply(trayMenu);   // 托盘菜单跟着当前主题走
        }

        // 主题换了：托盘菜单是常驻的，得按新配色重画一遍
        public void OnThemeChanged()
        {
            RebuildTrayMenu();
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

            string msg = Lang.T("已导入 ", "Imported ") + added + Lang.T(" 个音频到「", " audio file(s) into “") + currentGroup + Lang.T("」，点行内的热键徽章即可设置热键", "”; click the hotkey badge on its row");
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
                SetStatus(Lang.T("轮盘：已停止全部正在播放的音效", "Wheel: stopped all playing sounds"));
            }
            else if (emptySlot) SetStatus(Lang.T("轮盘：这一格还没有安排音效（点列表里的「轮盘」格指定）", "Wheel: this slot has no sound (click a “Wheel” cell in the list)"));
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
            string themeBefore = Theme.Mode;
            SettingsForm dlg = new SettingsForm(wheelVk, wheelSize, wheelOpacity, wheelSlots, wheelStop, autoNow, closeToTray, TopMost, padButton, padStickRight, Theme.Mode);
            DialogResult r = dlg.ShowDialog(this);
            if (r == DialogResult.OK)
            {
                Theme.Mode = dlg.ThemeMode;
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
            else
            {
                // 点「取消」：主题回到打开设置之前的样子
                Theme.Mode = themeBefore;
                ThemeRefresh.All();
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
            if (keyData == (Keys.Control | Keys.F))
            {
                if (searchBox != null)
                {
                    searchBox.Focus();
                    searchBox.SelectAll();
                }
                return true;
            }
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
                lines.Add("TH\t" + Theme.Mode);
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
