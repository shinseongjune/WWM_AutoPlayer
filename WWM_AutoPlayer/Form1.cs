using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WWM_AutoPlayer
{
    public partial class Form1 : Form
    {
        class NoteEvent
        {
            public List<Keys> Keys { get; set; } = new List<Keys>(); // 동시에 누를 키들
            public bool UseShift { get; set; }
            public bool UseCtrl { get; set; }
            public int DurationMs { get; set; }

            public bool IsRest => Keys.Count == 0 && !UseShift && !UseCtrl;
        }

        // ===== WinAPI Hotkey 등록 =====
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_ID_START = 1; // NumPad1
        private const int HOTKEY_ID_STOP = 2; // NumPad2

        private const uint MOD_NONE = 0x0000;
        private const int WM_HOTKEY = 0x0312;

        private CancellationTokenSource? _cts;

        // === SendInput P/Invoke ===

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(
            uint nInputs,
            [MarshalAs(UnmanagedType.LPArray), In] INPUT[] pInputs,
            int cbSize);

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion U;

            public static int Size => Marshal.SizeOf(typeof(INPUT));
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        public const uint INPUT_MOUSE = 0;
        public const uint INPUT_KEYBOARD = 1;
        public const uint INPUT_HARDWARE = 2;

        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_SCANCODE = 0x0008;
        public const uint KEYEVENTF_UNICODE = 0x0004;

        private void KeyDown(Keys key)
        {
            var inputs = new INPUT[1];

            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].U.ki = new KEYBDINPUT
            {
                wVk = (ushort)key,
                wScan = 0,
                dwFlags = 0,
                time = 0,
                dwExtraInfo = IntPtr.Zero
            };

            uint sent = SendInput(1, inputs, INPUT.Size);
            // 디버그용: 필요하면 아래처럼 확인해봐도 됨
            // if (sent == 0) MessageBox.Show("SendInput KeyDown 실패: " + Marshal.GetLastWin32Error());
        }

        private void KeyUp(Keys key)
        {
            var inputs = new INPUT[1];

            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].U.ki = new KEYBDINPUT
            {
                wVk = (ushort)key,
                wScan = 0,
                dwFlags = KEYEVENTF_KEYUP,
                time = 0,
                dwExtraInfo = IntPtr.Zero
            };

            uint sent = SendInput(1, inputs, INPUT.Size);
            // if (sent == 0) MessageBox.Show("SendInput KeyUp 실패: " + Marshal.GetLastWin32Error());
        }

        private static readonly string AllowedKeys = "ZXCVBNMASDFGHJQWERTYU";

        private Keys CharToKey(char c)
        {
            return (Keys)Enum.Parse(typeof(Keys), c.ToString().ToUpper());
        }

        private int CalculateDuration(string lenStr, int baseEighthMs)
        {
            int denom = 8;
            bool dotted = false;

            if (!string.IsNullOrEmpty(lenStr))
            {
                if (lenStr.EndsWith(".5"))
                {
                    dotted = true;
                    lenStr = lenStr.Substring(0, lenStr.Length - 2);
                }

                if (!int.TryParse(lenStr, out denom))
                    denom = 8;
            }

            double factor = 8.0 / denom;
            if (dotted) factor *= 1.5;

            return (int)Math.Round(baseEighthMs * factor);
        }

        public Form1()
        {
            InitializeComponent();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (!RegisterHotKey(this.Handle, HOTKEY_ID_START, MOD_NONE, (uint)Keys.NumPad1))
                MessageBox.Show("NumPad1 핫키 등록 실패");

            if (!RegisterHotKey(this.Handle, HOTKEY_ID_STOP, MOD_NONE, (uint)Keys.NumPad2))
                MessageBox.Show("NumPad2 핫키 등록 실패");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnregisterHotKey(this.Handle, HOTKEY_ID_START);
            UnregisterHotKey(this.Handle, HOTKEY_ID_STOP);

            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();

                if (id == HOTKEY_ID_START)
                {
                    StartPlayback(); // 재생 시작
                }
                else if (id == HOTKEY_ID_STOP)
                {
                    StopPlayback();  // 재생 정지
                }
            }

            base.WndProc(ref m);
        }

        private async void StartPlayback()
        {
            if (_cts != null) return;

            string script = txt_script.Text;
            if (string.IsNullOrWhiteSpace(script)) return;

            int bpm = (int)nud_bpm.Value;
            if (bpm <= 0) return;

            int baseEighthMs = 30000 / bpm;

            var events = ParseScript(script, baseEighthMs);

            // 여기서 이벤트 개수 확인해본 거지?
            // MessageBox.Show($"파싱된 이벤트 개수: {events.Count}");

            if (events.Count == 0) return;

            _cts = new CancellationTokenSource();

            try
            {
                foreach (var ev in events)
                {
                    if (_cts.IsCancellationRequested)
                        break;

                    if (ev.IsRest)
                    {
                        await Task.Delay(ev.DurationMs, _cts.Token);
                        continue;
                    }

                    // modifier 먼저
                    if (ev.UseShift) KeyDown(Keys.ShiftKey);
                    if (ev.UseCtrl) KeyDown(Keys.ControlKey);

                    // 코드(또는 단일음) 동시
                    foreach (var k in ev.Keys)
                        KeyDown(k);

                    await Task.Delay(ev.DurationMs, _cts.Token);

                    // 키들 떼기
                    foreach (var k in ev.Keys)
                        KeyUp(k);

                    // modifier 떼기
                    if (ev.UseCtrl) KeyUp(Keys.ControlKey);
                    if (ev.UseShift) KeyUp(Keys.ShiftKey);
                }
            }
            catch (TaskCanceledException)
            {
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
            }
        }

        private void StopPlayback()
        {
            _cts?.Cancel();
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void btn_start_Click(object sender, EventArgs e) => StartPlayback();
        private void btn_stop_Click(object sender, EventArgs e) => StopPlayback();

        private List<NoteEvent> ParseScript(string script, int baseEighthMs)
        {
            var events = new List<NoteEvent>();

            var regexChord = new Regex(@"\(([A-Za-z]+)\)([#_]?)(\d+(?:\.5)?)?",
                RegexOptions.Compiled);

            var regexNote = new Regex(@"([A-Za-z])([#_]?)(\d+(?:\.5)?)?",
                RegexOptions.Compiled);

            var regexRest = new Regex(@"~(\d+(?:\.5)?)?",
                RegexOptions.Compiled);

            int i = 0;

            while (i < script.Length)
            {
                // 1) 코드 (동시)
                var chordMatch = regexChord.Match(script, i);
                if (chordMatch.Success && chordMatch.Index == i)
                {
                    string letters = chordMatch.Groups[1].Value;
                    string mod = chordMatch.Groups[2].Value;   // # 또는 _
                    string lenStr = chordMatch.Groups[3].Value;

                    int duration = CalculateDuration(lenStr, baseEighthMs);

                    var keys = new List<Keys>();
                    foreach (char ch in letters)
                    {
                        char upper = char.ToUpper(ch);
                        if (!AllowedKeys.Contains(upper)) continue;
                        keys.Add(CharToKey(upper));
                    }

                    if (keys.Count > 0)
                    {
                        events.Add(new NoteEvent
                        {
                            Keys = keys,
                            DurationMs = duration,
                            UseShift = (mod == "#"),
                            UseCtrl = (mod == "_")
                        });
                    }

                    i += chordMatch.Length;
                    continue;
                }

                // 2) 단일 음표
                var noteMatch = regexNote.Match(script, i);
                if (noteMatch.Success && noteMatch.Index == i)
                {
                    char upper = char.ToUpper(noteMatch.Groups[1].Value[0]);
                    if (AllowedKeys.Contains(upper))
                    {
                        string mod = noteMatch.Groups[2].Value;
                        string lenStr = noteMatch.Groups[3].Value;

                        int duration = CalculateDuration(lenStr, baseEighthMs);

                        events.Add(new NoteEvent
                        {
                            Keys = new List<Keys> { CharToKey(upper) },
                            DurationMs = duration,
                            UseShift = (mod == "#"),
                            UseCtrl = (mod == "_")
                        });
                    }

                    i += noteMatch.Length;
                    continue;
                }

                // 3) 쉼표 (~)
                var restMatch = regexRest.Match(script, i);
                if (restMatch.Success && restMatch.Index == i)
                {
                    string lenStr = restMatch.Groups[1].Value;
                    int duration = CalculateDuration(lenStr, baseEighthMs);

                    events.Add(new NoteEvent
                    {
                        DurationMs = duration
                    });

                    i += restMatch.Length;
                    continue;
                }

                // 4) 의미 없는 문자 스킵 (공백, 줄바꿈 등)
                i++;
            }

            return events;
        }
    }
}
