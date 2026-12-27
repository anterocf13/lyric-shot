// Motor do overlay "Lyric Shot" 3.0 (compilado pelo LyricShot.ps1 ao iniciar). C# 5 / .NET 4.8 / WPF.
// - AudioMeter: escuta o som do PC (WASAPI loopback), acha batidas, graves, BPM e a "vibe" da música
// - Stage: desenha a letra letra-por-letra e anima conforme vibe + batida + bebedeira
// - Hud: selo "ativo", balões e painel de atalhos
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace LB
{
    public static class Native
        {
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr pid);
        [DllImport("shell32.dll")] public static extern int SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string id);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
        public delegate IntPtr SubclassProc(IntPtr h, int msg, IntPtr w, IntPtr l, UIntPtr id, UIntPtr data);
        [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(IntPtr h, SubclassProc p, UIntPtr id, UIntPtr data);
        [DllImport("comctl32.dll")] static extern IntPtr DefSubclassProc(IntPtr h, int msg, IntPtr w, IntPtr l);
        static SubclassProc subclass;   // guardado para o coletor de lixo não apagar
        static IntPtr Subclass(IntPtr h, int msg, IntPtr w, IntPtr l, UIntPtr id, UIntPtr data)
        {
            IntPtr r = DefSubclassProc(h, msg, w, l);
            if (msg == 0x7C && w.ToInt64() == -20)   // WM_STYLECHANGING, estilo estendido: transparente ao clique + layered sempre
            { int novo = Marshal.ReadInt32(l, 4); Marshal.WriteInt32(l, 4, novo | 0x20 | 0x80000); }
            return r;
        }
        public static void ManterClickThrough(IntPtr hwnd) { if (subclass == null) subclass = Subclass; SetWindowSubclass(hwnd, subclass, UIntPtr.Zero, UIntPtr.Zero); }
        [StructLayout(LayoutKind.Sequential)] public struct MARGINS { public int L, R, T, B; }
        [DllImport("dwmapi.dll")] public static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS m);
        public static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr hWnd);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        // traz a janela pra frente mesmo com o jogo em foco
        public static void ForceForeground(IntPtr hwnd)
        {
            IntPtr fg = GetForegroundWindow();
            uint a = GetCurrentThreadId(), b = fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, IntPtr.Zero);
            bool att = b != 0 && b != a && AttachThreadInput(a, b, true);
            BringWindowToTop(hwnd); SetForegroundWindow(hwnd);
            if (att) AttachThreadInput(a, b, false);
        }
        }

    public static class U
        {
        static readonly Stopwatch clock = Stopwatch.StartNew();
        public static double Now { get { return clock.Elapsed.TotalSeconds; } }
        public static double Clamp(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        public static double BackOut(double x) { const double c1 = 1.70158, c3 = c1 + 1; double y = x - 1; return 1 + c3 * y * y * y + c1 * y * y; }
        public static double EaseOut(double x) { double y = 1 - Clamp(x); return 1 - y * y * y; }
        public static double Hash(int n) { unchecked { uint h = (uint)n * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xFFFFFF) / 16777215.0; } }
        public static Color Lerp(Color a, Color b, double k)
        {
            k = Clamp(k);
            return Color.FromArgb((byte)(a.A + (b.A - a.A) * k), (byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
        }
        public static Color Rgb(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }

        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
            v = mx; s = mx <= 0 ? 0 : d / mx;
            if (d <= 0) h = 0;
            else if (mx == r) h = 60 * (((g - b) / d) % 6);
            else if (mx == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
            if (h < 0) h += 360;
        }

        // cores da capa do álbum: { base clarinha, destaque forte, destaque 2 }  (null se a capa for cinza)
        public static Color[] CoverPalette(System.IO.Stream input)
        {
            var ms = new System.IO.MemoryStream();
            input.CopyTo(ms); ms.Position = 0;
            var dec = System.Windows.Media.Imaging.BitmapDecoder.Create(ms, System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            System.Windows.Media.Imaging.BitmapSource src = dec.Frames[0];
            double k = 48.0 / Math.Max(src.PixelWidth, src.PixelHeight);
            if (k < 1) src = new System.Windows.Media.Imaging.TransformedBitmap(src, new ScaleTransform(k, k));
            src = new System.Windows.Media.Imaging.FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            int w = src.PixelWidth, h = src.PixelHeight, stride = w * 4;
            var px = new byte[h * stride];
            src.CopyPixels(px, stride, 0);
            var wt = new double[24]; var sr = new double[24]; var sg = new double[24]; var sb = new double[24];
            for (int i = 0; i < px.Length; i += 4)
            {
                var c = Color.FromRgb(px[i + 2], px[i + 1], px[i]);
                double hh, ss, vv; ToHsv(c, out hh, out ss, out vv);
                if (ss < 0.22 || vv < 0.22) continue;
                double wgt = ss * ss * vv;
                int bkt = (int)(hh / 15) % 24;
                wt[bkt] += wgt; sr[bkt] += c.R * wgt; sg[bkt] += c.G * wgt; sb[bkt] += c.B * wgt;
            }
            int b1 = -1, b2 = -1;
            for (int i = 0; i < 24; i++) if (b1 < 0 || wt[i] > wt[b1]) b1 = i;
            if (b1 < 0 || wt[b1] < 0.5) return null;
            for (int i = 0; i < 24; i++)
            {
                int dist = Math.Min(Math.Abs(i - b1), 24 - Math.Abs(i - b1));
                if (dist >= 3 && wt[i] > wt[b1] * 0.12 && (b2 < 0 || wt[i] > wt[b2])) b2 = i;
            }
            Func<int, Color> vivid = bk =>
            {
                var c = Color.FromRgb((byte)(sr[bk] / wt[bk]), (byte)(sg[bk] / wt[bk]), (byte)(sb[bk] / wt[bk]));
                double hh, ss, vv; ToHsv(c, out hh, out ss, out vv);
                return Hsv(hh, Math.Max(0.6, Math.Min(0.9, ss)), Math.Max(0.92, vv));
            };
            Color hi = vivid(b1), hi2 = b2 >= 0 ? vivid(b2) : hi;
            double h1, s1, v1; ToHsv(hi, out h1, out s1, out v1);
            return new[] { Hsv(h1, 0.12, 1), hi, hi2 };
        }
        public static Color Hsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360; double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c, r, g, b;
            if (h < 60) { r = c; g = x; b = 0; } else if (h < 120) { r = x; g = c; b = 0; } else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; } else if (h < 300) { r = x; g = 0; b = c; } else { r = c; g = 0; b = x; }
            return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
        }

        static readonly Dictionary<string, FontFamily> fams = new Dictionary<string, FontFamily>();
        static HashSet<string> installed;
        // fontes que vêm junto com o mod (pasta overlay\fontes), sem precisar instalar no Windows
        public static string FontDir, IconPath;
        public static ImageSource Icon() { try { if (!string.IsNullOrEmpty(IconPath) && System.IO.File.Exists(IconPath)) return System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(IconPath)); } catch { } return null; }
        static Dictionary<string, FontFamily> priv;
        static void LoadPriv()
        {
            if (priv != null) return;
            priv = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (string.IsNullOrEmpty(FontDir) || !System.IO.Directory.Exists(FontDir)) return;
                foreach (var f in Fonts.GetFontFamilies(new Uri(FontDir.TrimEnd('\\') + "\\")))
                    foreach (var n in f.FamilyNames.Values) if (!priv.ContainsKey(n)) priv[n] = f;
            }
            catch { }
        }
        public static string[] PrivateNames() { LoadPriv(); var l = new List<string>(priv.Keys); l.Sort(); return l.ToArray(); }
        public static bool HasFont(string name) { LoadPriv(); if (priv.ContainsKey(name)) return true; Available(new string[0]); return installed.Contains(name); }
        public static FontFamily Fam(string name)
        {
            FontFamily f;
            if (!fams.TryGetValue(name, out f))
            {
                LoadPriv();
                if (!priv.TryGetValue(name, out f)) f = new FontFamily(name);
                fams[name] = f;
            }
            return f;
        }
        public static string[] Available(string[] specs)
        {
            if (installed == null)
            {
                installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in Fonts.SystemFontFamilies) installed.Add(f.Source);
                LoadPriv(); foreach (var n in priv.Keys) installed.Add(n);
            }
            var list = new List<string>();
            foreach (var s in specs) if (installed.Contains(s.Split('|')[0])) list.Add(s);
            if (list.Count == 0) list.Add("Segoe UI|Bold");
            return list.ToArray();
        }
        public static FontWeight Weight(string spec)
        {
            string[] p = spec.Split('|');
            if (p.Length < 2) return FontWeights.Bold;
            switch (p[1].ToLowerInvariant())
            {
                case "black": return FontWeights.Black;
                case "normal": return FontWeights.Normal;
                case "semibold": return FontWeights.SemiBold;
                default: return FontWeights.Bold;
            }
        }
        }

    // ================================================================== idioma (português / inglês)
    // L.T("texto em português", "text in English"): devolve o do idioma escolhido no painel.
    // "auto" = português se o Windows estiver em português, inglês nos outros casos.
    public static class L
    {
        public static bool En;
        public static string T(string pt, string en) { return En ? en : pt; }
        public static bool WindowsPt { get { return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt"; } }
        public static void Set(string idioma)
        {
            idioma = (idioma ?? "").ToLowerInvariant();
            En = idioma == "en" || (idioma != "pt" && !WindowsPt);
        }
        // nomes das posições da letra (o valor salvo continua em português)
        static readonly Dictionary<string, string> modos = new Dictionary<string, string> {
            { "Vivo", "Live" }, { "Arco", "Arc" }, { "Esquerda", "Left" }, { "Direita", "Right" }, { "Baixo", "Bottom" }, { "Espalhado", "Scattered" },
            { "Onda", "Wave" }, { "Escada", "Stairs" }, { "Pilha", "Stack" }, { "Adesivos", "Stickers" }, { "Manchete", "Headline" } };
        public static string Modo(string m) { string e; return En && m != null && modos.TryGetValue(m, out e) ? e : m; }
        static readonly Dictionary<string, string> vibes = new Dictionary<string, string> {
            { "Auto", "Automatic" }, { "Calma", "Chill" }, { "Dancante", "Groovy" }, { "Pesada", "Heavy" }, { "Agitada", "Hyped" } };
        static readonly Dictionary<string, string> vibesPt = new Dictionary<string, string> {
            { "Auto", "Automática" }, { "Calma", "Calma" }, { "Dancante", "Dançante" }, { "Pesada", "Pesada" }, { "Agitada", "Agitada" } };
        public static string Vibe(string v) { string s; return v != null && (En ? vibes : vibesPt).TryGetValue(v, out s) ? s : v; }
        public static string Nivel(double d)
        {
            if (d < 0.15) return T("Sóbrio", "Sober"); if (d < 0.35) return T("Alegrinho", "Tipsy"); if (d < 0.55) return T("Tonto", "Buzzed");
            if (d < 0.8) return T("Bêbado", "Drunk"); return "PUKEY";
        }
    }

    // ================================================================== embaralhamento
    public static class Drunk
        {
        static readonly char[] Sym = "@#$%&*!?~^".ToCharArray();
        public static string Scramble(string text, double d, int seed)
        {
            if (d < 0.25 || string.IsNullOrEmpty(text)) return text;
            var rng = new Random(seed);
            var words = new List<string>();
            foreach (var w in text.Split(' ')) if (w.Length > 0) words.Add(w);
            double pShuffle = Math.Min(1.0, (d - 0.25) * 1.6);
            for (int i = 0; i < words.Count; i++)
            {
                string w = words[i];
                if (w.Length >= 4 && rng.NextDouble() < pShuffle && new StringInfo(w).LengthInTextElements == w.Length)   // emoji/acento separado: não embaralha (quebraria o caractere)
                {
                    char[] mid = w.Substring(1, w.Length - 2).ToCharArray();
                    for (int k = mid.Length - 1; k > 0; k--) { int j = rng.Next(k + 1); char tmp = mid[k]; mid[k] = mid[j]; mid[j] = tmp; }
                    words[i] = w[0] + new string(mid) + w[w.Length - 1];
                }
            }
            if (d >= 0.55 && words.Count > 1)
            {
                double pSwap = (d - 0.55) * 0.9;
                for (int i = 0; i < words.Count - 1; i++)
                    if (rng.NextDouble() < pSwap) { string tmp = words[i]; words[i] = words[i + 1]; words[i + 1] = tmp; i++; }
                if (rng.NextDouble() < d - 0.5) { int k = rng.Next(words.Count); words.Insert(k, words[k]); }
            }
            string outp = string.Join(" ", words);
            if (d >= 0.75)
            {
                double pSym = (d - 0.75) * 0.7;
                char[] c = outp.ToCharArray();
                for (int i = 0; i < c.Length; i++)
                {
                    if (c[i] == ' ' || char.IsSurrogate(c[i]) || CharUnicodeInfo.GetUnicodeCategory(c[i]) == UnicodeCategory.NonSpacingMark) continue;
                    if (i + 1 < c.Length && CharUnicodeInfo.GetUnicodeCategory(c[i + 1]) == UnicodeCategory.NonSpacingMark) continue;   // letra com acento separado
                    double r = rng.NextDouble();
                    if (r < pSym) c[i] = Sym[rng.Next(Sym.Length)];
                    else if (r < pSym * 3) c[i] = char.IsUpper(c[i]) ? char.ToLower(c[i]) : char.ToUpper(c[i]);
                }
                outp = new string(c);
            }
            return outp;
        }
        }

    // ================================================================== ouvido (WASAPI loopback)
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
        {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
        {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
        {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defPeriod, out long minPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
        }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
        {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePos, out ulong qpcPos);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
        }

    public class AudioMeter
        {
        public const int CALMA = 0, DANCANTE = 1, PESADA = 2, AGITADA = 3;
        static readonly string[] vibePt = { "CALMA", "DANÇANTE", "PESADA", "AGITADA" }, vibeEn = { "CHILL", "GROOVY", "HEAVY", "HYPED" };
        public static string[] VibeNames { get { return L.En ? vibeEn : vibePt; } }

        // leitura (thread da interface)
        public double Energy, Bass, Bpm, OnsetRate, BeatStrength, Loud, BassShare, LastAudio = -100;
        public string Error = "", Device = "";
        public bool Synthetic; public int SynthVibe = DANCANTE;
        public int Forced = -1;              // -1 = automático
        public double LyricRate;              // palavras/s da letra (plano B sem áudio)
        public int Vibe = DANCANTE;

        double lastBeat = -100; int beatCount;
        bool running; Thread th;
        readonly object lk = new object();
        readonly List<double> onT = new List<double>(), onS = new List<double>();

        public void Start() { running = true; th = new Thread(Loop) { IsBackground = true, Name = "LB-audio" }; th.Start(); }
        public void Stop() { running = false; }

        public int BeatCount { get { return beatCount; } }
        public bool Active(double now) { return Synthetic || now - LastAudio < 1.5; }
        public double BeatPulse(double now) { return Active(now) ? Math.Exp(-(now - lastBeat) / 0.13) : 0; }
        public double Phase(double now)
        {
            double per = Bpm > 40 ? 60.0 / Bpm : 0.55;
            double ph = (now - lastBeat) / per;
            return ph - Math.Floor(ph);
        }

        void Loop()
        {
            while (running)
            {
                if (Synthetic) { SynthStep(); Thread.Sleep(5); continue; }
                try { Capture(); }
                catch (Exception ex) { Error = ex.Message; }
                Thread.Sleep(1500);
            }
        }

        // ---------- batida de mentira para o modo demo
        void SynthStep()
        {
            double now = U.Now;
            double[] bpm = { 72, 112, 94, 168 }, en = { 0.35, 0.7, 0.9, 0.85 }, ld = { 0.3, 0.7, 0.9, 0.8 };
            int v = SynthVibe;
            Bpm = bpm[v]; Loud = ld[v]; LastAudio = now; BassShare = v == PESADA ? 0.75 : 0.4;
            Energy = en[v] * (0.85 + 0.15 * Math.Sin(now * 3));
            Bass = v == PESADA ? 0.9 : 0.5;
            OnsetRate = Bpm / 60.0 * (v == CALMA ? 0.4 : 1); BeatStrength = v == PESADA ? 0.6 : 0.3;
            if (now - lastBeat >= 60.0 / Bpm) { lastBeat = now; beatCount++; }
        }

        static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

        void Capture()
        {
            // tudo que é aberto aqui é solto no finally, mesmo se der erro no meio
            // (sem saída de som, por exemplo: antes ele tentava de novo a cada 1,5 s e ia acumulando memória)
            var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            IMMDevice dev = null; IAudioClient client = null; IAudioCaptureClient cap = null; IntPtr fmt = IntPtr.Zero; bool started = false;
            try
            {
                Check(en.GetDefaultAudioEndpoint(0, 1, out dev));
                string id; dev.GetId(out id); Device = id;
                Guid iidClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
                object o; Check(dev.Activate(ref iidClient, 23, IntPtr.Zero, out o));
                client = (IAudioClient)o;
                Check(client.GetMixFormat(out fmt));
                int ch = Marshal.ReadInt16(fmt, 2), fs = Marshal.ReadInt32(fmt, 4), bits = Marshal.ReadInt16(fmt, 14);
                Check(client.Initialize(0, 0x00020000, 10000000, 0, fmt, IntPtr.Zero));
                Guid iidCap = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");
                Check(client.GetService(ref iidCap, out o));
                cap = (IAudioCaptureClient)o;
                Check(client.Start()); started = true;
                Error = "";
                Setup(fs);
                double lastDevCheck = U.Now;
                float[] fbuf = new float[0]; short[] sbuf = new short[0];
                while (running && !Synthetic)
                {
                    Thread.Sleep(8);
                    uint n; Check(cap.GetNextPacketSize(out n));
                    while (n > 0)
                    {
                        IntPtr data; uint frames, flags; ulong p1, p2;
                        Check(cap.GetBuffer(out data, out frames, out flags, out p1, out p2));
                        int count = (int)frames * ch;
                        bool silent = (flags & 2) != 0;
                        if (bits == 32)
                        {
                            if (fbuf.Length < count) fbuf = new float[count];
                            if (!silent) Marshal.Copy(data, fbuf, 0, count); else Array.Clear(fbuf, 0, count);
                            for (int f = 0; f < frames; f++) { double x = 0; for (int c = 0; c < ch; c++) x += fbuf[f * ch + c]; Sample(x / ch); }
                        }
                        else if (bits == 16)
                        {
                            if (sbuf.Length < count) sbuf = new short[count];
                            if (!silent) Marshal.Copy(data, sbuf, 0, count); else Array.Clear(sbuf, 0, count);
                            for (int f = 0; f < frames; f++) { double x = 0; for (int c = 0; c < ch; c++) x += sbuf[f * ch + c] / 32768.0; Sample(x / ch); }
                        }
                        Check(cap.ReleaseBuffer(frames));
                        Check(cap.GetNextPacketSize(out n));
                    }
                    if (U.Now - lastDevCheck > 2)
                    {
                        lastDevCheck = U.Now;
                        IMMDevice d2; string id2 = null;
                        if (en.GetDefaultAudioEndpoint(0, 1, out d2) >= 0) { d2.GetId(out id2); Marshal.ReleaseComObject(d2); }
                        if (id2 != null && id2 != id) break;        // headset/saída trocou: reabre
                    }
                }
            }
            finally
            {
                if (started) { try { client.Stop(); } catch { } }
                if (fmt != IntPtr.Zero) Marshal.FreeCoTaskMem(fmt);
                if (cap != null) Marshal.ReleaseComObject(cap);
                if (client != null) Marshal.ReleaseComObject(client);
                if (dev != null) Marshal.ReleaseComObject(dev);
                Marshal.ReleaseComObject(en);
            }
        }

        // ---------- análise
        double lpA, lp, sumSq, sumB; int hopN, hopLen;
        double peak = 1e-3, peakB = 1e-3, avgB, avgE, prevB, prevE, lastOnset = -100, loudSlow, shareSlow;
        bool primed;

        void Setup(int fs) { hopLen = Math.Max(64, fs / 100); lpA = 1 - Math.Exp(-2 * Math.PI * 140.0 / fs); }

        void Sample(double x)
        {
            lp += lpA * (x - lp);
            sumSq += x * x; sumB += lp * lp;
            if (++hopN >= hopLen) { Hop(Math.Sqrt(sumSq / hopN), Math.Sqrt(sumB / hopN)); sumSq = 0; sumB = 0; hopN = 0; }
        }

        void Hop(double rms, double bass)
        {
            double now = U.Now;
            bool sound = rms > 0.003;
            if (sound) LastAudio = now;
            peak = Math.Max(rms, peak * 0.9993); if (peak < 1e-3) peak = 1e-3;
            peakB = Math.Max(bass, peakB * 0.9993); if (peakB < 1e-3) peakB = 1e-3;
            double e = rms / peak, b = bass / peakB;
            Energy += (e - Energy) * 0.06;
            Bass += (b - Bass) * 0.06;
            if (sound)
            {
                double db = 20 * Math.Log10(rms + 1e-9), share = bass / (rms + 1e-9);
                if (!primed) { loudSlow = db; shareSlow = share; primed = true; }
                loudSlow += (db - loudSlow) * 0.004;
                shareSlow += (share - shareSlow) * 0.004;
                Loud = U.Clamp((loudSlow + 32) / 22);          // -32 dB -> 0   -10 dB -> 1
                BassShare = shareSlow;
            }
            avgB += (b - avgB) * 0.03; avgE += (e - avgE) * 0.03;
            bool rb = b > prevB, re = e > prevE; prevB = b; prevE = e;
            if (sound && now - lastOnset > 0.2)
            {
                double sb = b - (avgB * 1.3 + 0.06), se = e - (avgE * 1.45 + 0.08);
                if ((sb > 0 && rb) || (se > 0 && re)) { lastOnset = now; Onset(now, Math.Max(sb, se)); }
            }
        }

        void Onset(double now, double strength)
        {
            lock (lk)
            {
                lastBeat = now; beatCount++;
                onT.Add(now); onS.Add(strength);
                while (onT.Count > 0 && now - onT[0] > 8) { onT.RemoveAt(0); onS.RemoveAt(0); }
                int n6 = 0; double s6 = 0;
                for (int i = 0; i < onT.Count; i++) if (now - onT[i] <= 6) { n6++; s6 += onS[i]; }
                OnsetRate = n6 / 6.0; BeatStrength = n6 > 0 ? s6 / n6 : 0;
                // BPM: histograma dos intervalos dobrados para 70-170
                var hist = new double[51];
                for (int i = 1; i < onT.Count; i++)
                    for (int j = Math.Max(0, i - 4); j < i; j++)
                    {
                        double iv = onT[i] - onT[j];
                        if (iv < 0.2) continue;
                        while (iv < 0.353) iv *= 2;
                        while (iv > 0.857) iv /= 2;
                        double bpm = 60 / iv; int k = (int)Math.Round((bpm - 70) / 2);
                        if (k >= 0 && k <= 50) { hist[k] += 1.0 / (i - j); if (k > 0) hist[k - 1] += 0.4 / (i - j); if (k < 50) hist[k + 1] += 0.4 / (i - j); }
                    }
                int best = -1; double bv = 0;
                for (int k = 0; k <= 50; k++) if (hist[k] > bv) { bv = hist[k]; best = k; }
                if (best >= 0 && bv >= 2)
                {
                    double est = 70 + best * 2;
                    if (est < 100 && OnsetRate * 60 > est * 1.6) est *= 2;      // batida em todo tempo: é o dobro
                    Bpm = Bpm <= 0 || Math.Abs(est - Bpm) > 40 ? est : Bpm + (est - Bpm) * 0.25;
                }
            }
        }

        // ---------- vibe (com histerese)
        int cand = -1; double candSince;
        public int Classify(double now)
        {
            if (Forced >= 0) { Vibe = Forced; return Vibe; }
            if (Synthetic) { Vibe = SynthVibe; return Vibe; }
            int c;
            if (Active(now))
            {
                if (Loud < 0.42 || OnsetRate < 1.0 || (BeatStrength < 0.12 && BassShare < 0.45)) c = CALMA;
                else if (Bpm >= 150 && OnsetRate >= 2.0) c = AGITADA;
                else if (BassShare >= 0.5 && Loud >= 0.6 && OnsetRate >= 1.1) c = PESADA;
                else if (OnsetRate >= 3.2) c = AGITADA;
                else c = DANCANTE;
            }
            else if (LyricRate > 0)
                c = LyricRate > 3.2 ? AGITADA : (LyricRate < 1.3 ? CALMA : DANCANTE);
            else return Vibe;
            if (c != cand) { cand = c; candSince = now; }
            if (c != Vibe && now - candSince > 3) Vibe = c;
            return Vibe;
        }
        }

    // ================================================================== estilos por vibe
    // ================================================================== microfone (karaokê)
    // Só responde uma pergunta: tem voz agora? O som é medido na hora e jogado fora (não grava, não envia, não reconhece palavras).
    public class Mic
    {
        public volatile bool Voz, Mudo; int zeros; public double Nivel; public volatile string Erro = "";
        volatile bool ligado; Thread th;
        public bool Ligado { get { return ligado; } }
        public void Ligar(bool sim)
        {
            if (sim == ligado) return;
            ligado = sim;
            if (sim) { if (th == null || !th.IsAlive) { th = new Thread(Loop) { IsBackground = true, Name = "LB-mic" }; th.Start(); } }
            else { Voz = false; Nivel = 0; Erro = ""; }
        }
        void Loop()
        {
            while (ligado)
            {
                try { Captura(); }
                catch (UnauthorizedAccessException) { Erro = "bloqueado"; }
                catch (Exception ex) { Erro = ex.HResult == unchecked((int)0x80070490) ? "sem microfone" : ex.Message; }
                Voz = false; Nivel = 0;
                for (int i = 0; i < 20 && ligado; i++) Thread.Sleep(100);
            }
        }
        void Captura()
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            IMMDevice dev = null; IAudioClient client = null; IAudioCaptureClient cap = null; IntPtr fmt = IntPtr.Zero; bool started = false;
            try
            {
                Check(en.GetDefaultAudioEndpoint(1, 1, out dev));           // 1 = entrada (microfone padrão do Windows)
                string id; dev.GetId(out id);
                Guid iidClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), iidCap = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");
                object o; Check(dev.Activate(ref iidClient, 23, IntPtr.Zero, out o)); client = (IAudioClient)o;
                Check(client.GetMixFormat(out fmt));
                int ch = Marshal.ReadInt16(fmt, 2), fs = Marshal.ReadInt32(fmt, 4), bits = Marshal.ReadInt16(fmt, 14);
                Check(client.Initialize(0, 0, 2000000, 0, fmt, IntPtr.Zero));
                Check(client.GetService(ref iidCap, out o)); cap = (IAudioCaptureClient)o;
                Check(client.Start()); started = true; Erro = ""; Zera();
                int hop = Math.Max(64, fs / 100), nh = 0; double soma = 0, grave = 0, k = 1 - Math.Exp(-2 * Math.PI * 100.0 / fs), ult = U.Now;
                float[] fb = new float[0]; short[] sb = new short[0];
                while (ligado)
                {
                    Thread.Sleep(8);
                    uint n; Check(cap.GetNextPacketSize(out n));
                    while (n > 0)
                    {
                        IntPtr data; uint fr, fl; ulong p1, p2; Check(cap.GetBuffer(out data, out fr, out fl, out p1, out p2));
                        int c = (int)fr * ch; bool mudo = (fl & 2) != 0;
                        if (bits == 32) { if (fb.Length < c) fb = new float[c]; if (mudo) Array.Clear(fb, 0, c); else Marshal.Copy(data, fb, 0, c); }
                        else if (bits == 16) { if (sb.Length < c) sb = new short[c]; if (mudo) Array.Clear(sb, 0, c); else Marshal.Copy(data, sb, 0, c); }
                        for (int f = 0; f < fr; f++)
                        {
                            double x = 0; for (int q = 0; q < ch; q++) { double v = bits == 32 ? fb[f * ch + q] : bits == 16 ? sb[f * ch + q] / 32768.0 : 0; if (Math.Abs(v) > Math.Abs(x)) x = v; }   // o canal mais forte
                            grave += k * (x - grave); x -= grave;             // tira o ronco (mesa, ventilador)
                            soma += x * x;
                            if (++nh >= hop) { Pedaco(Math.Sqrt(soma / nh)); soma = 0; nh = 0; }
                        }
                        Check(cap.ReleaseBuffer(fr)); Check(cap.GetNextPacketSize(out n));
                    }
                    if (U.Now - ult > 2)
                    {
                        ult = U.Now; IMMDevice d2; string id2 = null;
                        if (en.GetDefaultAudioEndpoint(1, 1, out d2) >= 0) { d2.GetId(out id2); Marshal.ReleaseComObject(d2); }
                        if (id2 != null && id2 != id) break;                 // trocou de microfone: reabre no novo
                    }
                }
            }
            finally
            {
                if (started) { try { client.Stop(); } catch { } }
                if (fmt != IntPtr.Zero) Marshal.FreeCoTaskMem(fmt);
                if (cap != null) Marshal.ReleaseComObject(cap);
                if (client != null) Marshal.ReleaseComObject(client);
                if (dev != null) Marshal.ReleaseComObject(dev);
                Marshal.ReleaseComObject(en);
            }
        }
        static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

        // um pedaço de 10 ms. Voz = bem acima do barulho do quarto por pelo menos 50 ms (clique de teclado é mais curto que isso)
        double chao, suave; int nIni, acima, solta;
        public void Zera() { zeros = 0; Mudo = false; chao = 0; suave = 0; nIni = 0; acima = 0; solta = 0; }
        public void Pedaco(double rms)
        {
            zeros = rms < 1e-7 ? zeros + 1 : 0; Mudo = zeros > 150;                // silêncio perfeito = botão de mudo (microfone de verdade sempre chia um pouco)
            if (nIni < 30) { nIni++; chao += (rms - chao) / nIni; return; }     // 0,3 s pra conhecer o barulho do quarto
            suave += (rms - suave) * 0.4;
            double corte = Math.Max(0.006, chao * 3);
            if (rms > corte) acima = Math.Min(10, acima + 1); else acima = Math.Max(0, acima - 2);
            if (acima >= 5) solta = 18; else if (solta > 0) solta--;
            Voz = solta > 0;
            chao += (rms - chao) * (rms < chao ? 0.1 : Voz ? 0.00005 : 0.004);
            Nivel = U.Clamp(suave / 0.12);
        }
    }

    public class VibeStyle
        {
        public string[] Fonts; public Color[][] Pal;
        public double EntryDur, Stagger, SizeMul, ExitDur;
        public int Entry, Exit;            // 0 pop 1 slam 2 rise 3 slide  |  0 fall 1 explode 2 float 3 swipe
        public bool Reveal, Upper, Italic, Rainbow;
        }

    // ================================================================== letra animada
    public class Glyph
        {
        public TextBlock TB; public MatrixTransform MT;
        public double X, Y, Angle, W, H, Born, SungAt = -1, Rnd, Dir;
        public int Index, Word, WordFirst;
        public SolidColorBrush Hi;
        }

    public class LineVis
        {
        public int Id, Mode, Vibe;
        public double ExitStart = -1, Cx, Cy, Tilt, BLeft, BRight, BBottom, ExitDir;
        public List<Glyph> Glyphs = new List<Glyph>();
        public SolidColorBrush BaseBrush; public Color BaseColor;
        public List<SolidColorBrush> HiBrushes = new List<SolidColorBrush>(); public List<Color> HiColors = new List<Color>();
        public VibeStyle Style;
        // letra no mundo 3D: ponto do mundo onde a linha nasceu e onde ela está na tela agora
        public bool Anch; public double AnchAt, AX, AY, AZ, ARoll, D0, Sx = double.NaN, Sy, Sk = 1, Sr, Vis = 1;
        // rastro (frases antigas que ficam no ar), perspectiva de lado e tempo fora da tela
        public double DX, DY, Sw = 1, Fade = 1, FadeTo = 1, TrailAt = -1, Up, UpTo, Back, BackTo, Side, SideTo, Fora; public int Slot, Lado = 1;
        public void Largura(out double a, out double b) { a = Cx; b = Cx; foreach (var g in Glyphs) { a = Math.Min(a, g.X - g.W / 2); b = Math.Max(b, g.X + g.W / 2); } }
        }

    // câmera do jogo (vem do mod do UE4SS em %TEMP%\LyricShot_cam3d.txt), pra prender a letra num ponto do mundo
    public class Cam3D
        {
        public static string File = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LyricShot_cam3d.txt");
        public double X, Y, Z, Pitch, Yaw, Roll, Fov = 90, OrthoW; public bool Ortho;
        public double[] F = { 1, 0, 0 }, R = { 0, 1, 0 }, Up = { 0, 0, 1 };
        long seq = -1; double lastNew = -100, lastAdv = -100;
        public bool Fresh(double t) { return t - lastNew < 0.75; }

        // O jogo manda a câmera ~57x por segundo, mas sem ritmo certo (chega 2 juntas, depois 40 ms sem nada) e o overlay
        // desenha no ritmo dele. Se a letra pulasse direto pra cada amostra, ela andaria aos trancos. Então a câmera
        // daqui é "filtrada": ela segue as amostras e, entre uma e outra, continua andando na mesma velocidade (filtro alfa-beta).
        readonly double[] fx = new double[6], fv = new double[6];   // x, y, z, pitch, yaw, roll  e as velocidades
        bool init;
        const double ALFA = 0.55, BETA = 0.22;
        static double Wrap(double a) { while (a > 180) a -= 360; while (a < -180) a += 360; return a; }

        public void Read(double t)
        {
            Predict(t);      // primeiro anda até agora...
            TryRead(t);      // ...depois corrige com a amostra nova, se chegou
            Basis();
        }

        void TryRead(double t)
        {
            string s;
            try
            {
                using (var fs = new System.IO.FileStream(File, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete))
                using (var rd = new System.IO.StreamReader(fs)) s = rd.ReadToEnd();
            }
            catch { return; }
            var p = s.Split(';');
            if (p.Length < 11 || p[10].Trim() != "#") return;     // linha pela metade (o jogo estava escrevendo)
            var ci = CultureInfo.InvariantCulture; long sq; double[] v = new double[9];
            if (!long.TryParse(p[0], NumberStyles.Integer, ci, out sq)) return;
            for (int i = 0; i < 9; i++) if (!double.TryParse(p[i + 1], NumberStyles.Float, ci, out v[i])) return;
            if (sq == seq) return;
            double dtm = t - lastNew;
            seq = sq; lastNew = t;
            Fov = v[6] > 5 && v[6] < 170 ? v[6] : 90; Ortho = v[7] == 1; OrthoW = v[8];
            // pulo grande (troca de cena, câmera cortou): vai direto, sem deslizar
            double jump = Math.Abs(v[0] - fx[0]) + Math.Abs(v[1] - fx[1]) + Math.Abs(v[2] - fx[2]);
            double turn = Math.Abs(Wrap(v[4] - fx[4])) + Math.Abs(v[3] - fx[3]);
            if (!init || dtm > 0.5 || jump > 250 || turn > 70)
            {
                for (int i = 0; i < 6; i++) { fx[i] = v[i]; fv[i] = 0; }
                init = true; return;
            }
            dtm = Math.Max(0.008, Math.Min(0.1, dtm));
            for (int i = 0; i < 6; i++)
            {
                double r = i >= 3 ? Wrap(v[i] - fx[i]) : v[i] - fx[i];
                fx[i] += ALFA * r;
                if (r * fv[i] < 0) fv[i] *= 0.5;          // a câmera freou/voltou: corta o embalo pra não passar do ponto
                fv[i] += BETA * r / dtm;
                if (i >= 3) fx[i] = Wrap(fx[i]);
            }
        }

        void Predict(double t)
        {
            double dt = Math.Max(0, Math.Min(0.05, t - lastAdv)); lastAdv = t;
            if (!init) return;
            // entre as amostras continua o movimento; se o jogo parou de mandar, freia
            double since = t - lastNew;
            double damp = since > 0.06 ? Math.Exp(-dt * 12) : 1;
            for (int i = 0; i < 6; i++)
            {
                fv[i] *= damp;
                if (since < 0.12) fx[i] += fv[i] * dt;
                if (i >= 3) fx[i] = Wrap(fx[i]);
            }
        }

        void Basis()
        {
            if (!init) return;
            X = fx[0]; Y = fx[1]; Z = fx[2]; Pitch = fx[3]; Yaw = fx[4]; Roll = fx[5];
            // eixos da câmera (mesma conta da FRotationMatrix da Unreal: X frente, Y direita, Z cima)
            double cp = Math.Cos(Pitch * Math.PI / 180), sp = Math.Sin(Pitch * Math.PI / 180);
            double cy = Math.Cos(Yaw * Math.PI / 180), sy = Math.Sin(Yaw * Math.PI / 180);
            double cr = Math.Cos(Roll * Math.PI / 180), sr = Math.Sin(Roll * Math.PI / 180);
            F[0] = cp * cy; F[1] = cp * sy; F[2] = sp;
            R[0] = sr * sp * cy - cr * sy; R[1] = sr * sp * sy + cr * cy; R[2] = -sr * cp;
            Up[0] = -(cr * sp * cy + sr * sy); Up[1] = cy * sr - cr * sp * sy; Up[2] = cr * cp;
        }
        // ponto do mundo -> tela. depth = distância na frente da câmera (negativa = atrás)
        public void Project(double ax, double ay, double az, double W, double H, out double sx, out double sy, out double depth)
        {
            double vx = ax - X, vy = ay - Y, vz = az - Z;
            depth = vx * F[0] + vy * F[1] + vz * F[2];
            double rr = vx * R[0] + vy * R[1] + vz * R[2], uu = vx * Up[0] + vy * Up[1] + vz * Up[2];
            if (Ortho && OrthoW > 1) { double k = W / OrthoW; sx = W / 2 + rr * k; sy = H / 2 - uu * k; return; }
            double f = (W / 2) / Math.Tan(Fov * Math.PI / 360);          // o FOV da Unreal é o horizontal
            double d = Math.Max(depth, 1);
            sx = W / 2 + rr / d * f; sy = H / 2 - uu / d * f;
        }
        }

    class Tok { public string S; public FontFamily Fam; public double Size; public FontWeight Wt; public FontStyle St; public double W, H, Adv; public bool Space; public int Word; }

    class PopVis { public TextBlock TB; public ScaleTransform S; public TranslateTransform T; public double Born, X, Y; }

    public class Stage
        {
        public const int ARCO = 0, ESQUERDA = 1, DIREITA = 2, BAIXO = 3, ESPALHADO = 4,
                         ONDA = 5, ESCADA = 6, PILHA = 7, ADESIVOS = 8, MANCHETE = 9;

        public Canvas Layer, HudLayer;
        public UIElement Ghost; public TranslateTransform GhostT; public Border BlurHost;
        public double W, H;
        public double HeadX = 0.5, HeadY = 0.40, Radius = 0.20, BaseSize = 40;

        // áudio (atualizado a cada quadro pelo Overlay)
        public double Beat, Phase, Energy, Bass; public int BeatCount;

        public VibeStyle[] Styles;
        public FontPreset Preset;          // null = segue a vibe
        public string CustomFont;          // fonte escolhida no painel (vence a do estilo)
        public double SizeMul = 1;
        public Color[] CoverPal;           // cores da capa do álbum (null = usa as da vibe)
        public bool UseCover = true;
        public double ForgetFrom = -100, ForgetUntil = -100;   // apagão: a letra some nesse intervalo
        string[] allFonts;
        static readonly Color[] ChorusPal = { U.Rgb(255, 45, 111), U.Rgb(255, 255, 255) };
        static readonly Color SickBase = U.Rgb(214, 255, 196), SickHi = U.Rgb(150, 232, 86);

        LineVis current;
        readonly List<LineVis> exiting = new List<LineVis>();
        readonly List<PopVis> pops = new List<PopVis>();
        readonly TextBlock preview;
        readonly Random rnd = new Random();
        readonly BlurEffect blur = new BlurEffect();
        double hicUntil = -1;
        bool visible = true;
        public bool Calibrating;
        readonly Ellipse calib; readonly Line calibH, calibV;

        static Color[] P(byte r1, byte g1, byte b1, byte r2, byte g2, byte b2) { return new[] { U.Rgb(r1, g1, b1), U.Rgb(r2, g2, b2) }; }

        public Stage(Canvas layer, Canvas hud, double w, double h)
        {
            Layer = layer; HudLayer = hud; W = w; H = h;
            Styles = new VibeStyle[4];
            Styles[AudioMeter.CALMA] = new VibeStyle {
                Fonts = U.Available(new[] { "Segoe Script|Bold", "Gabriola|Bold", "Georgia|Normal", "Segoe Print|Normal", "Ink Free|Bold" }),
                Pal = new[] { P(238, 232, 255, 167, 139, 250), P(230, 246, 255, 110, 200, 255), P(255, 236, 244, 255, 143, 184), P(255, 250, 235, 255, 214, 140) },
                EntryDur = 0.9, Stagger = 0.045, SizeMul = 1.05, ExitDur = 1.0, Entry = 2, Exit = 2 };
            Styles[AudioMeter.DANCANTE] = new VibeStyle {
                Fonts = U.Available(new[] { "Comic Sans MS|Bold", "Ink Free|Bold", "MV Boli|Bold", "Segoe UI|Black", "Bahnschrift|Bold", "Segoe Print|Bold" }),
                Pal = new[] { P(255, 255, 255, 255, 45, 111), P(255, 255, 255, 255, 213, 74), P(255, 236, 244, 77, 227, 255), P(255, 255, 255, 182, 255, 92) },
                EntryDur = 0.38, Stagger = 0.02, SizeMul = 1.0, ExitDur = 0.5, Entry = 0, Exit = 0, Rainbow = true };
            Styles[AudioMeter.PESADA] = new VibeStyle {
                Fonts = U.Available(new[] { "Impact", "Arial|Black", "Bahnschrift|Bold", "Segoe UI|Black" }),
                Pal = new[] { P(255, 255, 255, 255, 45, 111), P(255, 255, 255, 255, 59, 48), P(255, 240, 240, 255, 200, 0), P(255, 255, 255, 190, 60, 255) },
                EntryDur = 0.24, Stagger = 0, SizeMul = 1.2, ExitDur = 0.45, Entry = 1, Exit = 1, Reveal = true, Upper = true };
            Styles[AudioMeter.AGITADA] = new VibeStyle {
                Fonts = U.Available(new[] { "Bahnschrift|Bold", "Impact", "Segoe UI|Black", "Arial|Black" }),
                Pal = new[] { P(255, 255, 255, 255, 225, 77), P(255, 255, 255, 0, 230, 255), P(255, 255, 255, 255, 45, 111) },
                EntryDur = 0.14, Stagger = 0.006, SizeMul = 1.0, ExitDur = 0.35, Entry = 3, Exit = 3, Reveal = true, Italic = true };
            var all = new List<string>();
            foreach (var s in Styles) all.AddRange(s.Fonts);
            allFonts = all.ToArray();

            preview = new TextBlock { FontFamily = U.Fam("Segoe UI"), FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
                                      TextWrapping = TextWrapping.Wrap, MaxWidth = W * 0.32, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            Layer.Children.Add(preview);

            var pink = new SolidColorBrush(U.Rgb(255, 45, 111));
            calib = new Ellipse { Stroke = pink, StrokeThickness = 3, StrokeDashArray = new DoubleCollection(new double[] { 4, 3 }), Visibility = Visibility.Collapsed };
            calibH = new Line { Stroke = pink, StrokeThickness = 2, Visibility = Visibility.Collapsed };
            calibV = new Line { Stroke = pink, StrokeThickness = 2, Visibility = Visibility.Collapsed };
            HudLayer.Children.Add(calib); HudLayer.Children.Add(calibH); HudLayer.Children.Add(calibV);
        }

        public bool Visible
        {
            get { return visible; }
            set { visible = value; Layer.Visibility = value ? Visibility.Visible : Visibility.Hidden; if (!value) Ghost.Visibility = Visibility.Collapsed; }
        }

        public void SetPreview(string text) { if (preview.Text != (text ?? "")) preview.Text = text ?? ""; }

        // ---------- troca de linha
        public void SetLine(int id, string text, int mode, int seed, bool chorus, double d, double t, int vibe)
        {
            if (current != null && current.Id == id && current.Mode == mode && current.Vibe == vibe && current.ExitStart < 0)
            {
                int prevSung = 0;
                foreach (var g in current.Glyphs) if (g.SungAt >= 0) prevSung++;
                var old = current;
                Remove(current);
                current = string.IsNullOrEmpty(text) ? null : Build(id, text, mode, seed, chorus, d, vibe);
                if (current != null)
                {
                    // mesma linha, só re-embaralhada (bêbada): continua presa no mesmo ponto do cenário 3D
                    // (antes ela prendia de novo na frente da câmera a cada segundo e ficava pulando)
                    current.Anch = old.Anch; current.AnchAt = old.AnchAt; current.AX = old.AX; current.AY = old.AY; current.AZ = old.AZ;
                    current.ARoll = old.ARoll; current.D0 = old.D0;
                    current.DX = old.DX; current.DY = old.DY; current.Sw = old.Sw; current.Fade = old.Fade; current.Fora = old.Fora;
                    if (old.Anch && !double.IsNaN(old.Sx)) { current.Sx = old.Sx; current.Sy = old.Sy; current.Sk = old.Sk; current.Sr = old.Sr; current.Vis = old.Vis; }
                }
                if (current != null)
                    foreach (var g in current.Glyphs)
                    {
                        g.Born = t - 2;
                        if (g.Index < prevSung) { g.SungAt = t - 2; g.TB.Foreground = g.Hi; }
                    }
                return;
            }
            // no cenário, a frase cantada não some na hora: fica no ar, atrás da nova (só frases de verdade, não "♪ ♫ ♪")
            bool rastro = Trail3D && current != null && current.Id != id && current.Id >= 0 && current.Id < 100000 && current.Anch && current.Fora <= 0 && WorldLive(t);
            if (rastro) { current.TrailAt = t; trail.Add(current); current = null; }
            else if (current != null) { current.ExitStart = t; exiting.Add(current); current = null; }
            if (string.IsNullOrEmpty(text)) return;
            current = Build(id, text, mode, seed, chorus, d, vibe);
            PushTrail();
            double stagger = Math.Min(current.Style.Stagger, 0.6 / Math.Max(1, current.Glyphs.Count));
            foreach (var g in current.Glyphs) g.Born = t + g.Index * stagger;
        }

        // cada frase nova manda as antigas pros lados e pro fundo do cenário (o meio fica livre pra personagem); a quarta some
        readonly List<LineVis> trail = new List<LineVis>();
        static readonly double[] TrailOp = { 1, 0.62, 0.42, 0.24, 0 }, TrailY = { 0.2, 0.36, 0.26, 0.16, 0.12 };
        int trailLado = 1;
        void PushTrail()
        {
            double a, b; current.Largura(out a, out b);
            foreach (var lv in trail)
            {
                lv.Slot++;
                int s = Math.Min(lv.Slot, 4);
                if (lv.Slot == 1) { lv.Lado = trailLado; trailLado = -trailLado; }
                double x0, x1; lv.Largura(out x0, out x1);
                double larg = Math.Max(1, x1 - x0), q = Math.Max(1 + 0.4 * s, larg / (W * 0.26)), w = larg / q;      // frase comprida vai mais longe, pra caber no lado
                bool cabeE = a > w + 50, cabeD = W - b > w + 50;
                int lado = lv.Lado < 0 ? (cabeE || !cabeD ? -1 : 1) : (cabeD || !cabeE ? 1 : -1);
                lv.BackTo = q - 1;
                lv.SideTo = (lado < 0 ? 36 + w / 2 : W - 36 - w / 2) - (x0 + x1) / 2;
                lv.UpTo = H / 2 - (H / 2 - lv.Cy) / q - TrailY[s] * H;
                lv.FadeTo = TrailOp[s] * (cabeE || cabeD ? 1 : 0.5);
            }
        }
        void UpdateTrail(double t, double dt, double d, double hic)
        {
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                var lv = trail[i];
                if (t - lv.TrailAt > 9) lv.FadeTo = 0;
                if (!WorldLive(t) || !Trail3D) lv.FadeTo = 0;
                double s = 1 - Math.Exp(-dt * 4);
                lv.Fade += (lv.FadeTo - lv.Fade) * s; lv.Up += (lv.UpTo - lv.Up) * s; lv.Back += (lv.BackTo - lv.Back) * s; lv.Side += (lv.SideTo - lv.Side) * s;
                if (lv.FadeTo <= 0 && lv.Fade < 0.02) { Remove(lv); trail.RemoveAt(i); continue; }
                UpdateWorld(lv, t, dt, true);
                Animate(lv, t, d, int.MaxValue, hic, false);
            }
        }

        void Remove(LineVis lv) { foreach (var g in lv.Glyphs) Layer.Children.Remove(g.TB); }

        LineVis Build(int id, string text, int mode, int seed, bool chorus, double d, int vibe)
        {
            var rng = new Random(seed);
            var st = Styles[vibe];
            var lv = new LineVis { Id = id, Mode = mode, Vibe = vibe, Style = st, ExitDir = rng.NextDouble() < 0.5 ? -1 : 1 };
            var pr = Preset;
            bool upper = pr != null ? pr.Upper : st.Upper;
            if (upper && !chorus) text = text.ToUpper(CultureInfo.CurrentCulture);
            var cov = UseCover ? CoverPal : null;
            Color[] pal = pr != null ? new[] { pr.Base, pr.Hi }
                        : cov != null ? (chorus ? new[] { Colors.White, cov[2] } : new[] { cov[0], rng.NextDouble() < 0.3 ? cov[2] : cov[1] })
                        : (chorus ? ChorusPal : st.Pal[rng.Next(st.Pal.Length)]);
            lv.BaseColor = pal[0]; lv.BaseBrush = new SolidColorBrush(pal[0]);

            string lineFont = !string.IsNullOrEmpty(CustomFont) ? CustomFont : (pr != null ? pr.Font : st.Fonts[rng.Next(st.Fonts.Length)]);
            bool italic = pr != null ? pr.Italic : (st.Italic || (!chorus && rng.NextDouble() < 0.15));
            bool rainbow = pr != null ? pr.Rainbow : (st.Rainbow && !chorus && cov == null);
            double modeMul = mode == ARCO ? 0.92 : mode == MANCHETE ? 1.2 : mode == PILHA ? 1.1 : mode == ADESIVOS ? 1.05 : 1.0;
            double size = BaseSize * SizeMul * st.SizeMul * (chorus ? 1.22 : 1.0) * modeMul * (0.9 + rng.NextDouble() * 0.2);
            double spacing = vibe == AudioMeter.CALMA ? size * 0.05 : (rng.NextDouble() < 0.2 ? size * 0.06 : 0);
            bool ransom = d >= 0.8;

            string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            // cor de destaque: uma por palavra (arco-íris) ou uma só
            double hue0 = rng.NextDouble() * 360;
            for (int w = 0; w < words.Length; w++)
            {
                Color c = rainbow ? U.Hsv(hue0 + w * 47, 0.75, 1) : pal[1];
                lv.HiColors.Add(c); lv.HiBrushes.Add(new SolidColorBrush(c));
            }

            int maxRows = mode == ARCO || mode == BAIXO || mode == ONDA || mode == MANCHETE ? 2
                        : mode == ESCADA ? 6 : mode == PILHA ? 7 : mode == ESPALHADO ? 99 : 4;
            for (int attempt = 0; attempt < 7; attempt++)
            {
                var toks = MakeTokens(words, lineFont, size, italic, ransom, d, spacing, seed);
                if (mode == ESPALHADO)
                {
                    if (words.Length <= 14 || attempt == 6) { PlaceScatter(lv, toks, words.Length, rng); break; }
                }
                else if (mode == ADESIVOS)
                {
                    if (PlaceStickers(lv, toks, words.Length, rng, attempt == 6)) break;
                }
                else
                {
                    var rows = WrapRows(toks, mode);
                    if (rows.Count <= maxRows || attempt == 6)
                    {
                        if (mode == ONDA) PlaceWave(lv, rows, rng);
                        else if (mode == ESCADA) PlaceStairs(lv, rows, rng);
                        else if (mode == PILHA) PlaceStack(lv, rows, rng);
                        else Place(lv, rows, mode, rng);
                        break;
                    }
                }
                size *= 0.86;
            }
            return lv;
        }

        List<Tok> MakeTokens(string[] words, string lineFont, double size, bool italic, bool ransom, double d, double spacing, int seed)
        {
            var rng = new Random(seed ^ 0x5bd1e99);
            var list = new List<Tok>();
            for (int wi = 0; wi < words.Length; wi++)
            {
                string spec = lineFont; double sz = size; bool it = italic;
                if (ransom) { spec = allFonts[rng.Next(allFonts.Length)]; sz = size * (0.8 + rng.NextDouble() * 0.5); it = rng.NextDouble() < 0.4; }
                else
                {
                    if (d >= 0.4) sz = size * (0.92 + rng.NextDouble() * 0.16);
                    if (words[wi].Length > 3 && rng.NextDouble() < 0.12) sz *= 1.25;
                }
                var fam = U.Fam(spec.Split('|')[0]);
                var wt = U.Weight(spec);
                var fs = it ? FontStyles.Italic : FontStyles.Normal;
                var tf = new Typeface(fam, fs, wt, FontStretches.Normal);
                if (wi > 0) list.Add(new Tok { Space = true, Adv = size * 0.30, Word = wi });
                // por "caractere de verdade" (emoji e letra com acento separado ficam inteiros, em vez de virar dois quadradinhos)
                var te = StringInfo.GetTextElementEnumerator(words[wi]);
                while (te.MoveNext())
                {
                    string s = te.GetTextElement();
                    var ft = new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, sz, Brushes.White, 1.0);
                    double w = ft.WidthIncludingTrailingWhitespace;
                    list.Add(new Tok { S = s, Fam = fam, Size = sz, Wt = wt, St = fs, W = w, H = ft.Height, Adv = w + spacing, Word = wi });
                }
            }
            return list;
        }

        List<List<Tok>> WrapRows(List<Tok> toks, int mode)
        {
            double maxW = mode == ARCO ? Radius * H * 2.5 : (mode == ESQUERDA || mode == DIREITA) ? W * 0.30
                        : mode == ONDA ? W * 0.84 : mode == ESCADA ? W * 0.11 : mode == PILHA ? W * 0.19 : mode == MANCHETE ? W * 0.64 : W * 0.78;
            var rows = new List<List<Tok>>();
            var row = new List<Tok>(); double rowW = 0;
            int i = 0;
            while (i < toks.Count)
            {
                Tok space = null; int j = i;
                if (toks[j].Space) { space = toks[j]; j++; }
                var word = new List<Tok>(); double ww = 0;
                while (j < toks.Count && !toks[j].Space) { word.Add(toks[j]); ww += toks[j].Adv; j++; }
                double sp = space != null && row.Count > 0 ? space.Adv : 0;
                if (row.Count > 0 && rowW + sp + ww > maxW) { rows.Add(row); row = new List<Tok>(); rowW = 0; sp = 0; }
                if (sp > 0) { row.Add(space); rowW += sp; }
                row.AddRange(word); rowW += ww;
                i = j;
            }
            if (row.Count > 0) rows.Add(row);
            return rows;
        }

        void Place(LineVis lv, List<List<Tok>> rows, int mode, Random rng)
        {
            int n = rows.Count, idx = 0;
            var rw = new double[n]; var rh = new double[n];
            for (int r = 0; r < n; r++)
                foreach (var tk in rows[r]) { rw[r] += tk.Adv; if (!tk.Space && tk.H > rh[r]) rh[r] = tk.H; }
            for (int r = 0; r < n; r++) if (rh[r] <= 0) rh[r] = BaseSize;
            var wf = new Dictionary<int, int>();

            if (mode == ARCO)
            {
                double cx = HeadX * W, cy = HeadY * H, R = Radius * H;
                lv.Cx = cx; lv.Cy = cy;
                var radii = new double[n];
                radii[n - 1] = R;
                for (int r = n - 2; r >= 0; r--) radii[r] = radii[r + 1] + rh[r] * 1.05;
                for (int r = 0; r < n; r++)
                {
                    double rr = radii[r], ang0 = -Math.PI / 2 - (rw[r] / rr) / 2, cum = 0;
                    foreach (var tk in rows[r])
                    {
                        if (!tk.Space)
                        {
                            double th = ang0 + (cum + tk.Adv / 2) / rr;
                            Add(lv, tk, cx + rr * Math.Cos(th), cy + rr * Math.Sin(th), th * 180 / Math.PI + 90, idx++, rng, wf);
                        }
                        cum += tk.Adv;
                    }
                }
                lv.BLeft = cx - R; lv.BRight = cx + R; lv.BBottom = cy;
                return;
            }

            double total = 0, maxW = 0;
            for (int r = 0; r < n; r++) { total += rh[r]; if (rw[r] > maxW) maxW = rw[r]; }
            double anchorX, y0;
            if (mode == ESQUERDA) { anchorX = W * 0.05; y0 = H * 0.48 - total / 2; lv.Tilt = -4; }
            else if (mode == DIREITA) { anchorX = W * 0.95; y0 = H * 0.48 - total / 2; lv.Tilt = 4; }
            else if (mode == MANCHETE) { anchorX = W * 0.5; y0 = H * 0.12; lv.Tilt = rng.NextDouble() < 0.5 ? -6 : 6; }
            else { anchorX = W * 0.5; y0 = H * 0.86 - total; lv.Tilt = 0; }
            double y = y0;
            for (int r = 0; r < n; r++)
            {
                double x = mode == ESQUERDA ? anchorX : (mode == DIREITA ? anchorX - rw[r] : anchorX - rw[r] / 2);
                foreach (var tk in rows[r])
                {
                    if (!tk.Space) Add(lv, tk, x + tk.Adv / 2, y + rh[r] - tk.H / 2, 0, idx++, rng, wf);
                    x += tk.Adv;
                }
                y += rh[r];
            }
            if (mode == ESQUERDA) { lv.BLeft = anchorX; lv.BRight = anchorX + maxW; }
            else if (mode == DIREITA) { lv.BLeft = anchorX - maxW; lv.BRight = anchorX; }
            else { lv.BLeft = anchorX - maxW / 2; lv.BRight = anchorX + maxW / 2; }
            lv.Cx = (lv.BLeft + lv.BRight) / 2; lv.Cy = y0 + total / 2; lv.BBottom = y0 + total;
        }

        static void RowMetrics(List<List<Tok>> rows, double fallback, out double[] rw, out double[] rh)
        {
            int n = rows.Count; rw = new double[n]; rh = new double[n];
            for (int r = 0; r < n; r++)
            {
                foreach (var tk in rows[r]) { rw[r] += tk.Adv; if (!tk.Space && tk.H > rh[r]) rh[r] = tk.H; }
                if (rh[r] <= 0) rh[r] = fallback;
            }
        }

        // ONDA: a linha ondula atravessando o alto da tela (e a onda corre no Animate)
        void PlaceWave(LineVis lv, List<List<Tok>> rows, Random rng)
        {
            double[] rw, rh; RowMetrics(rows, BaseSize, out rw, out rh);
            var wf = new Dictionary<int, int>(); int idx = 0;
            double A = H * (0.038 + rng.NextDouble() * 0.018), lam = W * (0.32 + rng.NextDouble() * 0.2), phi = rng.NextDouble() * 6.28;
            double y = H * 0.13 + A, minX = W, maxX = 0;
            for (int r = 0; r < rows.Count; r++)
            {
                double x = W / 2 - rw[r] / 2; minX = Math.Min(minX, x); maxX = Math.Max(maxX, x + rw[r]);
                foreach (var tk in rows[r])
                {
                    if (!tk.Space)
                    {
                        double gx = x + tk.Adv / 2, k = 2 * Math.PI / lam;
                        double gy = y + A * Math.Sin(gx * k + phi + r * 1.7);
                        double ang = Math.Atan(A * k * Math.Cos(gx * k + phi + r * 1.7)) * 180 / Math.PI;
                        Add(lv, tk, gx, gy + rh[r] / 2 - tk.H / 2, ang, idx++, rng, wf);
                    }
                    x += tk.Adv;
                }
                y += rh[r] + A * 1.2;
            }
            lv.BLeft = minX; lv.BRight = maxX; lv.Cx = W / 2; lv.Cy = H * 0.15 + (y - H * 0.15) / 2; lv.BBottom = y;
        }

        // ESCADA: pedaços da linha descendo (ou subindo) em degraus a partir de um lado da tela
        void PlaceStairs(LineVis lv, List<List<Tok>> rows, Random rng)
        {
            double[] rw, rh; RowMetrics(rows, BaseSize, out rw, out rh);
            int n = rows.Count;
            bool left = rng.NextDouble() < 0.5, up = rng.NextDouble() < 0.3;
            double maxRw = 0, total = 0; for (int r = 0; r < n; r++) { maxRw = Math.Max(maxRw, rw[r]); total += rh[r] * 0.95; }
            double stepX = n > 1 ? Math.Max(0, Math.Min(BaseSize * 4.0, (W * 0.46 - W * 0.04 - maxRw) / (n - 1))) : 0;
            double y0 = Math.Max(H * 0.15, H * 0.5 - total / 2);
            var wf = new Dictionary<int, int>(); int idx = 0;
            double minX = W, maxX = 0;
            for (int r = 0; r < n; r++)
            {
                int step = up ? n - 1 - r : r;
                double y = y0 + step * rh[r] * 0.95;
                double x = left ? W * 0.04 + r * stepX : W * 0.96 - r * stepX - rw[r];
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x + rw[r]);
                foreach (var tk in rows[r])
                {
                    if (!tk.Space) Add(lv, tk, x + tk.Adv / 2, y + rh[r] - tk.H / 2, 0, idx++, rng, wf);
                    x += tk.Adv;
                }
            }
            lv.Tilt = left ? 3 : -3;
            lv.BLeft = minX; lv.BRight = maxX; lv.Cx = (minX + maxX) / 2; lv.Cy = y0 + total / 2; lv.BBottom = y0 + total;
        }

        // PILHA: uma ou duas palavras por andar, em zigue-zague, numa coluna do lado
        void PlaceStack(LineVis lv, List<List<Tok>> rows, Random rng)
        {
            double[] rw, rh; RowMetrics(rows, BaseSize, out rw, out rh);
            int n = rows.Count;
            double colX = rng.NextDouble() < 0.5 ? W * 0.16 : W * 0.84;
            double total = 0, maxRw = 0; for (int r = 0; r < n; r++) { total += rh[r] * 0.92; maxRw = Math.Max(maxRw, rw[r]); }
            colX = Math.Max(W * 0.03 + maxRw / 2 + BaseSize * 0.5, Math.Min(W * 0.97 - maxRw / 2 - BaseSize * 0.5, colX));
            double y = Math.Max(H * 0.15, H * 0.5 - total / 2), y0 = y;
            var wf = new Dictionary<int, int>(); int idx = 0;
            double z = rng.NextDouble() < 0.5 ? 1 : -1;
            for (int r = 0; r < n; r++)
            {
                double zig = (r % 2 == 0 ? -1 : 1) * z;
                double rcx = colX + zig * BaseSize * 0.45, rcy = y + rh[r] / 2;
                double rot = zig * (4 + rng.NextDouble() * 3), rr = rot * Math.PI / 180, cs = Math.Cos(rr), sn = Math.Sin(rr);
                double x = -rw[r] / 2;
                foreach (var tk in rows[r])
                {
                    if (!tk.Space)
                    {
                        double lx = x + tk.Adv / 2, ly = rh[r] / 2 - tk.H / 2;
                        Add(lv, tk, rcx + lx * cs - ly * sn, rcy + lx * sn + ly * cs, rot, idx++, rng, wf);
                    }
                    x += tk.Adv;
                }
                y += rh[r] * 0.92;
            }
            lv.BLeft = colX - maxRw / 2; lv.BRight = colX + maxRw / 2; lv.Cx = colX; lv.Cy = (y0 + y) / 2; lv.BBottom = y;
        }

        // ADESIVOS: palavras soltas e tortas, como figurinhas coladas no alto e embaixo da tela (lê da esquerda pra direita, de cima pra baixo)
        bool PlaceStickers(LineVis lv, List<Tok> toks, int nWords, Random rng, bool force)
        {
            var ws = new double[nWords]; var hs = new double[nWords];
            double sum = 0;
            for (int w = 0; w < nWords; w++)
            {
                foreach (var tk in toks) if (!tk.Space && tk.Word == w) { ws[w] += tk.Adv; if (tk.H > hs[w]) hs[w] = tk.H; }
                sum += ws[w] + BaseSize * 0.9;
            }
            // primeira metade (em largura) vai no alto, o resto embaixo
            int split = nWords; double acc = 0;
            for (int w = 0; w < nWords; w++) { acc += ws[w] + BaseSize * 0.9; if (acc > sum / 2 && w < nWords - 1) { split = w + 1; break; } }
            if (nWords <= 2) split = nWords;
            double[] bandL = { W * 0.22, W * 0.06 }, bandR = { W * 0.94, W * 0.94 }, bandY = { H * 0.17, H * 0.80 };
            for (int band = 0; band < 2; band++)
            {
                int a = band == 0 ? 0 : split, b = band == 0 ? split : nWords;
                double need = 0; for (int w = a; w < b; w++) need += ws[w];
                double room = bandR[band] - bandL[band];
                if (need > room * 0.92 && !force) return false;
            }
            var wf = new Dictionary<int, int>(); int idx = 0;
            for (int band = 0; band < 2; band++)
            {
                int a = band == 0 ? 0 : split, b = band == 0 ? split : nWords;
                if (b <= a) continue;
                double need = 0; for (int w = a; w < b; w++) need += ws[w];
                double gap = (bandR[band] - bandL[band] - need) / (b - a + 1);
                double x = bandL[band] + Math.Max(0, gap);
                for (int w = a; w < b; w++)
                {
                    double px = x + ws[w] / 2 + (rng.NextDouble() - 0.5) * Math.Max(0, gap) * 0.5;
                    double py = bandY[band] + (rng.NextDouble() - 0.5) * H * 0.07;
                    double rot = (rng.NextDouble() - 0.5) * 26, rr = rot * Math.PI / 180, cs = Math.Cos(rr), sn = Math.Sin(rr);
                    double lx0 = -ws[w] / 2;
                    foreach (var tk in toks)
                    {
                        if (tk.Space || tk.Word != w) continue;
                        double lx = lx0 + tk.Adv / 2, ly = hs[w] / 2 - tk.H / 2;
                        Add(lv, tk, px + lx * cs - ly * sn, py + lx * sn + ly * cs, rot, idx++, rng, wf);
                        lx0 += tk.Adv;
                    }
                    x += ws[w] + Math.Max(0, gap);
                }
            }
            lv.BLeft = W * 0.06; lv.BRight = W * 0.94; lv.Cx = W / 2; lv.Cy = H / 2; lv.BBottom = H * 0.85;
            return true;
        }

        // palavras soltas em volta da cabeça, da esquerda para a direita por cima
        void PlaceScatter(LineVis lv, List<Tok> toks, int nWords, Random rng)
        {
            double cx = HeadX * W, cy = HeadY * H;
            double rx = Math.Min(W * 0.33, cx - W * 0.06), ry = Math.Min(H * 0.30, cy - H * 0.07);
            lv.Cx = cx; lv.Cy = cy;
            var wf = new Dictionary<int, int>();
            int idx = 0;
            bool twoRings = nWords > 7;
            for (int w = 0; w < nWords; w++)
            {
                var word = toks.FindAll(tk => !tk.Space && tk.Word == w);
                if (word.Count == 0) continue;
                double ww = 0, wh = 0;
                foreach (var tk in word) { ww += tk.Adv; if (tk.H > wh) wh = tk.H; }
                double f = nWords == 1 ? 0.5 : (double)w / (nWords - 1);
                double ang = (-168 + 156 * f + (rng.NextDouble() - 0.5) * 8) * Math.PI / 180;
                double ring = twoRings && (w % 2 == 1) ? 0.66 : 1.0;
                ring *= 0.92 + rng.NextDouble() * 0.12;
                double px = cx + Math.Cos(ang) * rx * ring, py = cy + Math.Sin(ang) * ry * ring;
                px = Math.Max(W * 0.03 + ww / 2, Math.Min(W * 0.97 - ww / 2, px));
                py = Math.Max(H * 0.07 + wh / 2, Math.Min(H * 0.9, py));
                double rot = (rng.NextDouble() - 0.5) * 22, rr = rot * Math.PI / 180, cs = Math.Cos(rr), sn = Math.Sin(rr);
                double x = -ww / 2;
                foreach (var tk in word)
                {
                    double lx = x + tk.Adv / 2, ly = wh / 2 - tk.H / 2;
                    Add(lv, tk, px + lx * cs - ly * sn, py + lx * sn + ly * cs, rot, idx++, rng, wf);
                    x += tk.Adv;
                }
            }
            lv.BLeft = cx - rx; lv.BRight = cx + rx; lv.BBottom = cy;
        }

        void Add(LineVis lv, Tok tk, double x, double y, double angle, int index, Random rng, Dictionary<int, int> wordFirst)
        {
            int wf;
            if (!wordFirst.TryGetValue(tk.Word, out wf)) { wf = index; wordFirst[tk.Word] = index; }
            var hi = lv.HiBrushes[Math.Min(tk.Word, lv.HiBrushes.Count - 1)];
            var tb = new TextBlock { Text = tk.S, FontFamily = tk.Fam, FontSize = tk.Size, FontWeight = tk.Wt, FontStyle = tk.St,
                                     Foreground = lv.BaseBrush, Opacity = 0, IsHitTestVisible = false };
            var mt = new MatrixTransform();
            tb.RenderTransform = mt;
            Layer.Children.Add(tb);
            lv.Glyphs.Add(new Glyph { TB = tb, MT = mt, X = x, Y = y, Angle = angle, W = tk.W, H = tk.H, Index = index, Word = tk.Word, WordFirst = wf,
                                      Rnd = rng.NextDouble() * 2 - 1, Dir = rng.NextDouble() < 0.5 ? -1 : 1, Hi = hi });
        }

        // ---------- efeitos pontuais
        public void Pop(string text, double x, double y, Color c, double size, double t, string font)
        {
            var tb = new TextBlock { Text = text, FontSize = size, FontWeight = FontWeights.Black, Foreground = new SolidColorBrush(c),
                                     FontFamily = U.Fam(font ?? "Impact"), IsHitTestVisible = false };
            tb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var tg = new TransformGroup();
            var s = new ScaleTransform(0, 0); var tr = new TranslateTransform();
            tg.Children.Add(s); tg.Children.Add(new RotateTransform(rnd.Next(-14, 15))); tg.Children.Add(tr);
            tb.RenderTransform = tg; tb.RenderTransformOrigin = new Point(0.5, 0.5);
            Layer.Children.Add(tb);
            pops.Add(new PopVis { TB = tb, S = s, T = tr, Born = t, X = x - tb.DesiredSize.Width / 2, Y = y - tb.DesiredSize.Height / 2 });
        }

        static readonly string[] ShotWords = { "GLUP!", "SHOT!", "SAÚDE!", "+1 DOSE", "KANPAI!" };
        public void Shot(double t, bool vomit)
        {
            double x = HeadX * W + (rnd.NextDouble() - 0.5) * Radius * H * 1.2;
            double y = HeadY * H - Radius * H * 0.35;
            if (vomit) Pop("BLEEEH!", x, y, SickHi, 64, t, "Impact");
            else Pop(ShotWords[rnd.Next(ShotWords.Length)], x, y, U.Rgb(255, 45, 111), 54, t, "Impact");
        }

        void UpdatePops(double t)
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                double a = (t - p.Born) / 1.2;
                if (a >= 1) { Layer.Children.Remove(p.TB); pops.RemoveAt(i); continue; }
                double sc = a < 0.18 ? U.BackOut(a / 0.18) : 1;
                p.S.ScaleX = sc; p.S.ScaleY = sc;
                p.T.X = p.X; p.T.Y = p.Y - a * 70;
                p.TB.Opacity = a < 0.7 ? 1 : (1 - a) / 0.3;
            }
        }

        // ---------- quadro a quadro
        public void Update(double t, double dt, double prog, double d)
        {
            if (current != null)
            {
                double k = (d - 0.7) / 0.3;
                current.BaseBrush.Color = U.Lerp(current.BaseColor, SickBase, k);
                for (int i = 0; i < current.HiBrushes.Count; i++) current.HiBrushes[i].Color = U.Lerp(current.HiColors[i], SickHi, k);
            }
            if (d > 0.4 && rnd.NextDouble() < d * 0.12 * dt)
            {
                hicUntil = t + 0.3;
                if (current != null && visible) Pop("*hic*", current.Cx + (rnd.NextDouble() - 0.5) * 160, current.Cy - 60, Colors.White, 26, t, "Comic Sans MS");
            }
            double hic = t < hicUntil ? -22 : 0;

            if (current != null) { UpdateWorld(current, t, dt, false); Animate(current, t, d, (int)(prog * current.Glyphs.Count + 0.0001), hic, false); }
            for (int i = exiting.Count - 1; i >= 0; i--)
            {
                var lv = exiting[i];
                if (t - lv.ExitStart > lv.Style.ExitDur + 0.05) { Remove(lv); exiting.RemoveAt(i); continue; }
                UpdateWorld(lv, t, dt, true);
                Animate(lv, t, d, 0, hic, true);
            }
            UpdateTrail(t, dt, d, hic);
            UpdatePops(t);
            UpdatePreview();

            // apagão: a letra some e volta devagar (as linhas cantadas nesse meio tempo se perdem)
            double fo = 1;
            if (t >= ForgetFrom && t < ForgetUntil + 1.2) fo = t < ForgetUntil ? 0 : (t - ForgetUntil) / 1.2;
            Layer.Opacity = fo;

            double go = d > 0.45 ? Math.Min(0.5, d - 0.45) : 0;
            go *= fo;
            Ghost.Opacity = go;
            Ghost.Visibility = go > 0 && visible ? Visibility.Visible : Visibility.Collapsed;
            GhostT.X = Math.Sin(t * 1.3) * 34 * d; GhostT.Y = Math.Cos(t * 0.9) * 10 * d;
            if (d > 0.6) { blur.Radius = Math.Min(3.5, (d - 0.6) * 9); if (BlurHost.Effect != blur) BlurHost.Effect = blur; }
            else if (BlurHost.Effect != null) BlurHost.Effect = null;
            UpdateCalib();
        }

        // ---------- letra presa no mundo 3D (igual o mod do Minecraft): a linha nasce num ponto à frente da câmera
        // e fica lá; virando a câmera ela fica pra trás, chegando perto ela cresce.
        public bool World3D = true, Trail3D = true; public Cam3D Cam; public double WorldDist = 320;
        public bool WorldLive(double t) { return World3D && Cam != null && Cam.Fresh(t); }
        void UpdateWorld(LineVis lv, double t, double dt, bool isExiting)
        {
            double tx = lv.Cx, ty = lv.Cy, tk = 1, tr = 0, tv = 1, tw = 1;
            bool volta = false;
            if (WorldLive(t))
            {
                if (!lv.Anch && !isExiting)
                {
                    // o ponto do mundo que está exatamente atrás do centro da linha, a WorldDist da câmera
                    double a, b;
                    if (Cam.Ortho && Cam.OrthoW > 1) { double kk = W / Cam.OrthoW; a = (lv.Cx - W / 2) / kk / WorldDist; b = -(lv.Cy - H / 2) / kk / WorldDist; }
                    else { double fpx = (W / 2) / Math.Tan(Cam.Fov * Math.PI / 360); a = (lv.Cx - W / 2) / fpx; b = -(lv.Cy - H / 2) / fpx; }
                    lv.AX = Cam.X + (Cam.F[0] + Cam.R[0] * a + Cam.Up[0] * b) * WorldDist;
                    lv.AY = Cam.Y + (Cam.F[1] + Cam.R[1] * a + Cam.Up[1] * b) * WorldDist;
                    lv.AZ = Cam.Z + (Cam.F[2] + Cam.R[2] * a + Cam.Up[2] * b) * WorldDist;
                    lv.D0 = WorldDist; lv.ARoll = Cam.Roll; lv.Anch = true; lv.AnchAt = t;
                    double nx = lv.AX - Cam.X, ny = lv.AY - Cam.Y, nl = Math.Sqrt(nx * nx + ny * ny);
                    if (nl > 1) { lv.DX = nx / nl; lv.DY = ny / nl; }      // pra onde a frase está virada (de frente pra quem a viu nascer)
                }
                if (lv.Anch)
                {
                    double sx, sy, depth;
                    double px = lv.AX, py = lv.AY, pz = lv.AZ;
                    if (lv.TrailAt >= 0)
                    {
                        // rastro: vai pro fundo do cenário e sobe (Up e Side estão em pixels da tela)
                        double emMundo = Cam.Ortho && Cam.OrthoW > 1 ? Cam.OrthoW / W : lv.D0 / ((W / 2) / Math.Tan(Cam.Fov * Math.PI / 360)) * (1 + lv.Back);
                        px += lv.DX * lv.Back * lv.D0 - lv.DY * lv.Side * emMundo; py += lv.DY * lv.Back * lv.D0 + lv.DX * lv.Side * emMundo; pz += lv.Up * emMundo;
                    }
                    Cam.Project(px, py, pz, W, H, out sx, out sy, out depth);
                    if (!Cam.Ortho && (lv.DX != 0 || lv.DY != 0))
                    {
                        // vista de lado, a frase fica mais estreita, como uma placa parada no cenário
                        double ox = px - Cam.X, oy = py - Cam.Y, ol = Math.Sqrt(ox * ox + oy * oy);
                        if (ol > 1) tw = Math.Max(0.22, Math.Abs((ox * lv.DX + oy * lv.DY) / ol));
                    }
                    // virou a câmera e perdeu a frase que está sendo cantada: depois de um instante ela renasce na frente
                    if (!isExiting)
                    {
                        bool fora = depth < 25 || sx < -W * 0.08 || sx > W * 1.08 || sy < -H * 0.08 || sy > H * 1.08;
                        lv.Fora = fora ? lv.Fora + dt : 0;
                        if (lv.Fora > 1.1) { lv.Fora = 0; lv.Anch = false; lv.Sx = double.NaN; lv.Fade = 0; volta = true; }
                        else lv.Fade += (1 - lv.Fade) * (1 - Math.Exp(-dt * 6));
                    }
                    tx = sx; ty = sy; tr = -(Cam.Roll - lv.ARoll);
                    if (!Cam.Ortho) tk = Math.Max(0.3, Math.Min(2.6, lv.D0 / Math.Max(depth, 1)));
                    tv = Cam.Ortho ? 1 : U.Clamp((depth - 25) / 60);         // atrás da câmera: some
                }
            }
            else { lv.Anch = false; if (!isExiting) { lv.Fade = 1; lv.Fora = 0; } }      // sem câmera (menu, 2D, mod desligado): volta pro lugar normal e prende de novo depois
            if (volta) return;         // no próximo quadro ela prende de novo, já na frente da câmera
            if (double.IsNaN(lv.Sx)) { lv.Sw = tw; lv.Sx = tx; lv.Sy = ty; lv.Sk = tk; lv.Sr = tr; lv.Vis = tv; return; }
            // com a câmera ao vivo a câmera já vem filtrada: segue quase direto. Ao prender/soltar, desliza devagar.
            double sm = WorldLive(t) && lv.Anch && t - lv.AnchAt > 0.4 ? 1 - Math.Exp(-dt * 90) : 1 - Math.Exp(-dt * 14);
            lv.Sx += (tx - lv.Sx) * sm; lv.Sy += (ty - lv.Sy) * sm; lv.Sk += (tk - lv.Sk) * sm; lv.Sr += (tr - lv.Sr) * sm; lv.Vis += (tv - lv.Vis) * sm; lv.Sw += (tw - lv.Sw) * sm;
        }

        void Animate(LineVis lv, double t, double d, int cut, double hic, bool isExiting)
        {
            var st = lv.Style; int vibe = lv.Vibe;
            double p = Beat, ph = Phase, e = Energy, b = Bass; int bc = BeatCount;

            // movimento do grupo inteiro
            double sway, gScale = 1, gdx = 0, gdy = hic;
            double drunkSway = Math.Sin(t * 0.7) * 6 * d * d + (d > 0.8 ? Math.Sin(t * 0.9) * (d - 0.8) * 5 * 40 : 0);
            switch (vibe)
            {
                case AudioMeter.CALMA: sway = Math.Sin(t * 0.25) * 7; gScale = 1 + 0.035 * Math.Sin(t * 0.8); break;
                case AudioMeter.DANCANTE: sway = Math.Sin(Math.PI * (bc + ph)) * 5; gScale = 1 + 0.04 * p; break;
                case AudioMeter.PESADA:
                    sway = (U.Hash(bc * 3 + 1) - 0.5) * 6 * p; gScale = 1 + 0.09 * p * (0.5 + b);
                    gdx = (U.Hash(bc * 7) - 0.5) * 26 * p; gdy += (U.Hash(bc * 11) - 0.5) * 20 * p; break;
                default: sway = Math.Sin(t * 9) * 1.5 * (0.3 + e) + (U.Hash(bc) - 0.5) * 4 * p; gScale = 1 + 0.05 * p; break;
            }
            if (lv.Mode != ARCO && lv.Mode != ESPALHADO) sway += lv.Tilt;
            sway += drunkSway;
            double rad = sway * Math.PI / 180, cs = Math.Cos(rad), sn = Math.Sin(rad);
            double amp = d > 0.1 ? 11 * d : 0;
            double xe = isExiting ? U.Clamp((t - lv.ExitStart) / st.ExitDur) : 0;

            foreach (var g in lv.Glyphs)
            {
                int i = g.Index;
                bool sung = !isExiting && g.WordFirst < cut;
                if (!isExiting)
                {
                    if (sung && g.SungAt < 0) { g.SungAt = t; g.TB.Foreground = g.Hi; }
                    else if (!sung && g.SungAt >= 0) { g.SungAt = -1; g.TB.Foreground = lv.BaseBrush; }
                }
                double e0;
                if (isExiting) e0 = 1;
                else if (st.Reveal) { if (g.SungAt < 0) { g.TB.Opacity = 0; continue; } e0 = U.Clamp((t - Math.Max(g.SungAt, g.Born)) / st.EntryDur); }
                else e0 = U.Clamp((t - g.Born) / st.EntryDur);
                if (e0 <= 0) { g.TB.Opacity = 0; continue; }

                double sc = 1, op = 1, dx = 0, dy = 0, da = 0;
                // entrada
                switch (st.Entry)
                {
                    case 1: sc = 1 + (1 - U.EaseOut(e0)) * 0.75; op = Math.Min(1, e0 * 3); da += (1 - e0) * g.Rnd * 14; dy -= (1 - U.EaseOut(e0)) * 30; break; // SLAM
                    case 2: sc = 0.92 + 0.08 * e0; dy += (1 - U.EaseOut(e0)) * 40; op = e0; break;                                 // RISE
                    case 3: dx += (1 - U.EaseOut(e0)) * 140 * g.Dir; op = Math.Min(1, e0 * 2); da += (1 - e0) * g.Dir * -12; break; // SLIDE
                    default: sc = U.BackOut(e0); dy += (1 - e0) * 26; op = Math.Min(1, e0 * 1.6); da += (1 - e0) * g.Rnd * 25; break; // POP
                }
                // movimento pela vibe (no ritmo)
                switch (vibe)
                {
                    case AudioMeter.CALMA:
                        dy += Math.Sin(t * 0.9 + i * 0.25) * 7 * (0.6 + e);
                        dx += Math.Sin(t * 0.55 + i * 0.15) * 3;
                        da += Math.Sin(t * 0.7 + i * 0.3) * 3;
                        sc *= 1 + 0.03 * Math.Sin(t * 1.3 + i * 0.1);
                        break;
                    case AudioMeter.DANCANTE:
                        double hop = Math.Abs(Math.Sin(Math.PI * (ph + (g.Word % 2 == 0 ? 0 : 0.5))));
                        dy -= hop * (8 + 14 * e);
                        da += Math.Sin(Math.PI * (bc + ph) + g.Word) * 6;
                        sc *= 1 + 0.08 * p;
                        break;
                    case AudioMeter.PESADA:
                        sc *= 1 + 0.16 * p * (0.5 + b);
                        dx += (U.Hash(bc * 31 + i) - 0.5) * 2 * p * 9;
                        dy += (U.Hash(bc * 17 + i) - 0.5) * 2 * p * 9;
                        da += g.Rnd * p * 12;
                        break;
                    default:
                        dx += Math.Sin(t * 31 + i * 7) * 2.6 * (0.4 + e);
                        dy += Math.Cos(t * 27 + i * 5) * 2.6 * (0.4 + e);
                        da += Math.Sin(t * 17 + i) * 4 * (0.3 + e);
                        sc *= 1 + 0.12 * p;
                        break;
                }
                // a onda corre pela linha
                if (lv.Mode == ONDA) { double wv = t * 2.4 - g.X * 0.011; dy += Math.Sin(wv) * 9; da += Math.Cos(wv) * 5; }
                // figurinhas balançam cada uma no seu tempo
                if (lv.Mode == ADESIVOS) da += Math.Sin(t * 1.6 + g.Word * 2.1) * 3;
                // bebedeira por cima
                dy += Math.Sin(t * 3.1 + i * 0.45) * amp;
                if (d > 0.5) dx += Math.Sin(t * 1.7 + i * 0.9) * amp * 0.35;
                if (d > 0.3) da += Math.Sin(t * 2.3 + i * 1.3) * (d - 0.3) * 18;

                if (!isExiting)
                {
                    if (g.SungAt >= 0) { double q = U.Clamp((t - g.SungAt) / 0.3); double bb = (1 - q) * (1 - q); sc *= 1 + (st.Reveal ? 0.15 : 0.42) * bb; dy -= 10 * bb; }
                    else if (vibe == AudioMeter.CALMA) op *= 0.45;
                    else { sc *= 0.9; op *= 0.78; }
                }
                else
                {
                    switch (st.Exit)
                    {
                        case 1:
                            double vx = g.X - lv.Cx, vy = g.Y - lv.Cy, len = Math.Sqrt(vx * vx + vy * vy) + 1;
                            dx += vx / len * xe * 180; dy += vy / len * xe * 180; da += xe * g.Rnd * 200; sc *= 1 + 0.3 * xe; break;
                        case 2: dy -= xe * 55; sc *= 1 + 0.08 * xe; break;
                        case 3: dx += xe * xe * 420 * lv.ExitDir; da += xe * 10 * lv.ExitDir; break;
                        default: dy += xe * xe * 80; da += xe * g.Rnd * 50; sc *= 1 - 0.35 * xe; break;
                    }
                    op *= 1 - xe;
                }

                double lx = (g.X + dx - lv.Cx) * gScale, ly = (g.Y + dy - lv.Cy) * gScale;
                double px = lv.Cx + lx * cs - ly * sn + gdx, py = lv.Cy + lx * sn + ly * cs + gdy;
                Matrix m = Matrix.Identity;
                m.Translate(-g.W / 2, -g.H / 2);
                m.Scale(sc * gScale, sc * gScale);
                m.Rotate(g.Angle + sway + da);
                m.Translate(px, py);
                if (!double.IsNaN(lv.Sx) && (lv.Sk != 1 || lv.Sw != 1 || lv.Sr != 0 || lv.Sx != lv.Cx || lv.Sy != lv.Cy))
                {
                    // a linha inteira vai junto com o ponto do mundo onde ela nasceu
                    m.Translate(-lv.Cx, -lv.Cy); m.Scale(lv.Sk * lv.Sw, lv.Sk); m.Rotate(lv.Sr); m.Translate(lv.Sx, lv.Sy);
                    op *= lv.Vis;
                }
                g.MT.Matrix = m;
                g.TB.Opacity = op * lv.Fade;
            }
        }

        void UpdatePreview()
        {
            if (current == null || (current.Mode != ESQUERDA && current.Mode != DIREITA && current.Mode != BAIXO) || preview.Text.Length == 0)
            { if (preview.Visibility != Visibility.Collapsed) preview.Visibility = Visibility.Collapsed; return; }
            preview.Visibility = Visibility.Visible;
            preview.FontSize = BaseSize * 0.55;
            preview.TextAlignment = current.Mode == DIREITA ? TextAlignment.Right : (current.Mode == BAIXO ? TextAlignment.Center : TextAlignment.Left);
            preview.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double w = Math.Min(preview.DesiredSize.Width, preview.MaxWidth);
            double x = current.Mode == ESQUERDA ? current.BLeft : (current.Mode == DIREITA ? current.BRight - w : (current.BLeft + current.BRight) / 2 - w / 2);
            Canvas.SetLeft(preview, x); Canvas.SetTop(preview, current.BBottom + 10);
            preview.Opacity = 0.62;
        }

        void UpdateCalib()
        {
            var v = Calibrating ? Visibility.Visible : Visibility.Collapsed;
            calib.Visibility = v; calibH.Visibility = v; calibV.Visibility = v;
            if (!Calibrating) return;
            double cx = HeadX * W, cy = HeadY * H, R = Radius * H;
            calib.Width = R * 2; calib.Height = R * 2;
            Canvas.SetLeft(calib, cx - R); Canvas.SetTop(calib, cy - R);
            calibH.X1 = cx - 20; calibH.X2 = cx + 20; calibH.Y1 = cy; calibH.Y2 = cy;
            calibV.X1 = cx; calibV.X2 = cx; calibV.Y1 = cy - 20; calibV.Y2 = cy + 20;
        }
        }

    // ================================================================== selo + balões + atalhos
    class ToastItem { public string Text; public double Secs; public bool Big; }

    // ================================================================== modo karaokê
    // Linha atual grande embaixo, pintando no tempo em que é cantada; a próxima logo abaixo e a anterior subindo e sumindo.
    // Antes da voz voltar, três bolinhas contam o tempo. Sem embaralhar: é pra ler e cantar junto.
    public class Karaoke
        {
        public bool On;
        public string Font = "Segoe UI|Black"; public bool Upper; public Color Base = Colors.White, Fill = Color.FromRgb(255, 45, 111);
        readonly Canvas root; readonly double W, H, Big;
        readonly TextBlock[] tb = new TextBlock[3];
        readonly ScaleTransform[] sc = new ScaleTransform[3];
        readonly double[] y = new double[3], s = new double[3], a = new double[3], sk = { 1, 1, 1 };
        readonly GradientStop g1, g2, g0, g3; readonly LinearGradientBrush sweep; readonly SolidColorBrush baseB;
        readonly TextBlock dots; double dotsA;
        int iPrev = 0, iCur = 1, iNext = 2;
        string cur = "", next = "", prev = "";
        double tStart, tEnd = 1, nextStart = -1, vis;
        // microfone: a palavra cantada na hora certa brilha; a que passou batida apaga (só se a pessoa estiver cantando)
        public bool MicOn, Voz;
        class Pal { public double A, B, Tempo, ComVoz, Brilho, Apaga; public GradientStop[] S, G; }
        readonly List<Pal> pals = new List<Pal>();
        TextBlock glow, micIco; double cantouEm = -100, micA; string palsDe = null;
        public int Brilhando { get { int k = 0; foreach (var w in pals) if (w.Brilho > 0.5) k++; return k; } }
        public int Apagadas { get { int k = 0; foreach (var w in pals) if (w.Apaga > 0.5) k++; return k; } }

        void MontaPalavras()
        {
            var b = tb[iCur]; palsDe = b.Text + "|" + b.FontSize; pals.Clear();
            var tf = new Typeface(b.FontFamily, b.FontStyle, b.FontWeight, b.FontStretch);
            Func<int, double> larg = n => new FormattedText(b.Text.Substring(0, n), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, b.FontSize, Brushes.White).WidthIncludingTrailingWhitespace;
            double tot = Math.Max(1, larg(b.Text.Length));
            var sBr = new GradientStopCollection(); var gBr = new GradientStopCollection();
            for (int i = 0; i < b.Text.Length; )
            {
                while (i < b.Text.Length && char.IsWhiteSpace(b.Text[i])) i++;
                int j = i; while (j < b.Text.Length && !char.IsWhiteSpace(b.Text[j])) j++;
                if (j == i) break;
                var w = new Pal { A = larg(i) / tot, B = larg(j) / tot, S = new GradientStop[4], G = new GradientStop[4] };
                for (int k = 0; k < 4; k++) { w.S[k] = new GradientStop(Base, k < 2 ? w.A : w.B); w.G[k] = new GradientStop(Colors.Transparent, k < 2 ? w.A : w.B); sBr.Add(w.S[k]); gBr.Add(w.G[k]); }
                pals.Add(w); i = j;
            }
            b.Foreground = new LinearGradientBrush(sBr, new Point(0, 0.5), new Point(1, 0.5));
            glow.Text = b.Text; glow.FontFamily = b.FontFamily; glow.FontWeight = b.FontWeight; glow.FontSize = b.FontSize;
            glow.Foreground = new LinearGradientBrush(gBr, new Point(0, 0.5), new Point(1, 0.5));
        }

        void AtualizaMic(double t, double dt, double p, double sm)
        {
            var b = tb[iCur];
            micA += ((MicOn && cur.Length > 0 ? (Voz ? 1 : 0.4) : 0) - micA) * sm; micIco.Opacity = micA;
            if (!MicOn || cur.Length == 0)
            {
                if (palsDe != null) { palsDe = null; pals.Clear(); b.Foreground = sweep; }
                glow.Opacity = 0; return;
            }
            if (palsDe != b.Text + "|" + b.FontSize) MontaPalavras();
            bool cantando = t - cantouEm < 6;
            Color forte = U.Lerp(Fill, Colors.White, 0.86), fraca = Color.FromArgb(105, Fill.R, Fill.G, Fill.B);
            double q = 1 - Math.Exp(-dt * 14);
            foreach (var w in pals)
            {
                bool dentro = p > w.A && p < w.B, passou = p >= w.B;
                if (dentro) { w.Tempo += dt; if (Voz) { w.ComVoz += dt; cantouEm = t; } }
                bool boa = w.ComVoz > 0 && w.ComVoz >= w.Tempo * 0.35;
                w.Brilho += ((boa ? 1 : 0) - w.Brilho) * q;
                w.Apaga += ((passou && !boa && cantando ? 1 : 0) - w.Apaga) * q;
                double corte = Math.Max(w.A, Math.Min(w.B, p));
                Color c = U.Lerp(U.Lerp(Fill, forte, w.Brilho), fraca, w.Apaga);
                w.S[0].Color = w.S[1].Color = c; w.S[1].Offset = w.S[2].Offset = corte;
                Color g = Color.FromArgb((byte)(255 * w.Brilho), Fill.R, Fill.G, Fill.B);
                w.G[0].Color = w.G[1].Color = g; w.G[1].Offset = w.G[2].Offset = corte;
            }
            glow.Opacity = b.Opacity;
            var gs = (ScaleTransform)glow.RenderTransform; gs.ScaleX = sc[iCur].ScaleX; gs.ScaleY = sc[iCur].ScaleY;
            Canvas.SetLeft(glow, Canvas.GetLeft(b)); Canvas.SetTop(glow, Canvas.GetTop(b));
        }

        readonly DropShadowEffect brilhoFx, brilhoFx2;
        public Karaoke(Canvas host, double w, double h)
        {
            W = w; H = h; Big = Math.Round(h * 0.058);
            root = new Canvas { Width = w, Height = h, IsHitTestVisible = false, Opacity = 0, Visibility = Visibility.Collapsed };
            var band = new Rectangle { Width = w, Height = h * 0.36, IsHitTestVisible = false,
                Fill = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, 0, 0, 0), 0), new GradientStop(Color.FromArgb(150, 10, 0, 12), 0.55), new GradientStop(Color.FromArgb(190, 10, 0, 12), 1) }, 90) };
            Canvas.SetTop(band, h * 0.64); root.Children.Add(band);
            var txt = new Canvas { Width = w, Height = h, Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 10, Color = Colors.Black, Opacity = 1 } };
            // camada do brilho, atrás da letra
            glow = new TextBlock { FontSize = Big, RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0 };
            brilhoFx = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 34, Color = Fill, Opacity = 1 };
            var forteFx = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 14, Color = Fill, Opacity = 1 }; brilhoFx2 = forteFx;
            var gc = new Canvas { Width = w, Height = h, Effect = forteFx }; gc.Children.Add(glow);
            root.Children.Add(new Border { Child = gc, Effect = brilhoFx });
            root.Children.Add(txt);
            micIco = new TextBlock { Text = "\uE720", FontFamily = U.Fam("Segoe MDL2 Assets"), FontSize = Big * 0.5, Foreground = new SolidColorBrush(Fill), Opacity = 0 };
            Canvas.SetLeft(micIco, w / 2 - Big * 0.25); Canvas.SetTop(micIco, h * 0.945); txt.Children.Add(micIco);
            baseB = new SolidColorBrush(Base);
            g0 = new GradientStop(Fill, 0); g1 = new GradientStop(Fill, 0); g2 = new GradientStop(Base, 0); g3 = new GradientStop(Base, 1);
            sweep = new LinearGradientBrush(new GradientStopCollection { g0, g1, g2, g3 }, new Point(0, 0.5), new Point(1, 0.5));
            for (int i = 0; i < 3; i++)
            {
                sc[i] = new ScaleTransform(1, 1);
                tb[i] = new TextBlock { FontSize = Big, Foreground = baseB, RenderTransform = sc[i], RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0 };
                txt.Children.Add(tb[i]);
            }
            dots = new TextBlock { FontSize = Big * 0.8, Foreground = new SolidColorBrush(Fill), Opacity = 0, FontFamily = U.Fam("Segoe UI"), FontWeight = FontWeights.Black };
            txt.Children.Add(dots);
            host.Children.Add(root);
            Place(iPrev, YPrev, 0.6, 0, true); Place(iCur, YCur, 1, 0, true); Place(iNext, YNext, 0.62, 0, true);
        }

        double YPrev { get { return H * 0.715; } }
        double YCur { get { return H * 0.805; } }
        double YNext { get { return H * 0.895; } }

        void Place(int i, double ty, double ts, double ta, bool snap)
        {
            y[i] = ty; s[i] = ts; a[i] = ta;
            if (snap) { Canvas.SetTop(tb[i], ty - tb[i].DesiredSize.Height / 2); sk[i] = ts; sc[i].ScaleX = sc[i].ScaleY = ts; tb[i].Opacity = ta; }
        }

        void Text(int i, string txt)
        {
            var b = tb[i];
            if (Upper) txt = txt.ToUpperInvariant();
            b.Text = txt;
            b.FontFamily = U.Fam(Font.Split('|')[0]); b.FontWeight = U.Weight(Font);
            b.FontSize = Big;
            b.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double max = W * 0.88;
            if (b.DesiredSize.Width > max) { b.FontSize = Math.Max(14, Big * max / b.DesiredSize.Width); b.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); }
            Canvas.SetLeft(b, (W - b.DesiredSize.Width) / 2);
        }

        public void ApplyLook()
        {
            baseB.Color = Base; g2.Color = g3.Color = Base; g0.Color = g1.Color = Fill;
            ((SolidColorBrush)dots.Foreground).Color = Fill; ((SolidColorBrush)micIco.Foreground).Color = Fill; brilhoFx.Color = brilhoFx2.Color = Fill; palsDe = null;
            Text(iPrev, prev); Text(iCur, cur); Text(iNext, next);
        }

        public void Set(string nPrev, string nCur, string nNext, double start, double end, double nStart)
        {
            nPrev = nPrev ?? ""; nCur = nCur ?? ""; nNext = nNext ?? "";
            tStart = start; tEnd = Math.Max(start + 0.3, end); nextStart = nStart;
            if (nCur == cur && nNext == next && nPrev == prev) return;
            if (nCur.Length > 0 && nCur == next)
            {
                // a próxima virou a atual: tudo sobe um degrau
                int rec = cur.Length == 0 ? iCur : iPrev;
                if (cur.Length > 0) iPrev = iCur;
                iCur = iNext; iNext = rec;
                Text(iNext, nNext); Place(iNext, H * 0.97, 0.5, 0, true);
                if (nPrev != (cur.Length > 0 ? cur : prev)) Text(iPrev, nPrev);
            }
            else if (nCur.Length == 0 && cur.Length > 0 && nPrev == cur && nNext == next)
            {
                // a linha acabou e vem um pedaço sem voz: a atual sobe
                int rec = iPrev; iPrev = iCur; iCur = rec;
                Text(iCur, ""); Place(iCur, YCur, 1, 0, true);
            }
            else
            {
                Text(iPrev, nPrev); Text(iCur, nCur); Text(iNext, nNext);
                Place(iPrev, YPrev, 0.6, 0, true); Place(iCur, YCur, 1, 0, true); Place(iNext, YNext, 0.62, 0, true);
            }
            prev = nPrev; cur = nCur; next = nNext;
            for (int i = 0; i < 3; i++) tb[i].Foreground = i == iCur ? (Brush)sweep : baseB;
            palsDe = null; pals.Clear(); glow.Opacity = 0;
            Place(iPrev, YPrev, 0.6, prev.Length > 0 ? 0.38 : 0, false);
            Place(iCur, YCur, 1, cur.Length > 0 ? 1 : 0, false);
            Place(iNext, YNext, 0.62, next.Length > 0 ? 0.72 : 0, false);
        }

        public void Update(double t, double dt, double lp, double beat, double drunk)
        {
            bool want = On && (cur.Length > 0 || next.Length > 0 || prev.Length > 0);
            vis += ((want ? 1 : 0) - vis) * (1 - Math.Exp(-dt * 8));
            if (vis < 0.003 && !want) { if (root.Visibility != Visibility.Collapsed) { root.Visibility = Visibility.Collapsed; root.Opacity = 0; } return; }
            if (root.Visibility != Visibility.Visible) root.Visibility = Visibility.Visible;
            root.Opacity = vis;
            double sm = 1 - Math.Exp(-dt * 11);
            for (int i = 0; i < 3; i++)
            {
                var b = tb[i];
                double top = Canvas.GetTop(b); if (double.IsNaN(top)) top = y[i];
                double h2 = b.DesiredSize.Height / 2;
                Canvas.SetTop(b, top + (y[i] - h2 - top) * sm);
                sk[i] += (s[i] - sk[i]) * sm;
                b.Opacity += (a[i] - b.Opacity) * sm;
                double pulse = i == iCur ? 1 + 0.022 * beat : 1;     // a linha atual pulsa de leve na batida
                sc[i].ScaleX = sc[i].ScaleY = sk[i] * pulse;
            }
            // bêbada: a linha balança um pouco (continua legível)
            var c = tb[iCur];
            double sway = drunk > 0.35 ? Math.Sin(t * 1.4) * (drunk - 0.35) * 22 : 0;
            Canvas.SetLeft(c, (W - c.DesiredSize.Width) / 2 + sway);
            // pinta a linha no tempo dela
            double p = cur.Length == 0 ? 0 : U.Clamp((lp - tStart) / (tEnd - tStart));
            double edge = Math.Min(0.015, p);
            g1.Offset = Math.Max(0, p - edge); g2.Offset = Math.Min(1, p + 0.002);
            AtualizaMic(t, dt, p, sm);
            // contagem antes da voz voltar
            double falta = nextStart - lp;
            bool contando = cur.Length == 0 && next.Length > 0 && falta > 0 && falta < 3.4;
            if (contando)
            {
                int n = (int)Math.Ceiling(Math.Min(3, falta));
                string sTxt = n >= 3 ? "●  ●  ●" : n == 2 ? "●  ●" : "●";
                if (dots.Text != sTxt) { dots.Text = sTxt; dots.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); }
                Canvas.SetLeft(dots, (W - dots.DesiredSize.Width) / 2); Canvas.SetTop(dots, YCur - dots.DesiredSize.Height / 2);
            }
            dotsA += ((contando ? 1 : 0) - dotsA) * sm; dots.Opacity = dotsA;
        }
        }

    public class Hud
        {
        readonly Border badge, toast, onPill;
        readonly TextBlock info, onText, toastText;
        readonly Ellipse dot; readonly ScaleTransform dotScale;
        readonly Rectangle meterFill;
        readonly TranslateTransform toastT; readonly RotateTransform toastR;
        readonly Queue<ToastItem> queue = new Queue<ToastItem>();
        readonly double W, Hgt;
        const double MeterW = 210;
        double toastStart, toastDur, badgePulse = -10;
        bool toastActive;
        int lastState = -1;
        public double Beat;
        static readonly SolidColorBrush Pink = new SolidColorBrush(U.Rgb(255, 45, 111));
        readonly Border np; readonly TextBlock npTitle, npArtist; TextBlock npLabel; readonly TranslateTransform npT;
        readonly ScaleTransform[] npBars; readonly SolidColorBrush npAccent;
        double npStart = -100, npDur = 6, npW;
        string npPending; string npPendingArtist; Color? npPendingColor;

        // aviso de música nova no canto superior direito (desliza da borda, fica uns segundos e volta)
        public void NowPlaying(string title, string artist, double secs)
        {
            npPending = title ?? ""; npPendingArtist = artist ?? ""; npDur = secs; npPendingColor = null;
        }
        // a cor da capa chega um pouco depois: pinta a faixa do cartão
        public void NowPlayingColor(Color c) { if (npPending != null) npPendingColor = c; else npAccent.Color = c; }

        void UpdateNowPlaying(double t)
        {
            if (npPending != null)
            {
                npTitle.Text = npPending; npArtist.Text = npPendingArtist; npLabel.Text = L.T("TOCANDO AGORA", "NOW PLAYING");
                npArtist.Visibility = npPendingArtist.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                npAccent.Color = npPendingColor.HasValue ? npPendingColor.Value : U.Rgb(255, 45, 111);
                npPending = null;
                np.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                npW = np.DesiredSize.Width;
                Canvas.SetLeft(np, W - npW);
                // se já estava na tela, só troca o texto sem entrar de novo
                double a0 = t - npStart;
                npStart = a0 > 0.45 && a0 < 0.45 + npDur ? t - 0.45 : t;
            }
            // a medida de antes do desenho às vezes sai menor (fonte trocada, emoji): confere com o tamanho real e encosta na borda
            if (np.ActualWidth > 0 && Math.Abs(np.ActualWidth - npW) > 0.5) { npW = np.ActualWidth; Canvas.SetLeft(np, W - npW); }
            double a = t - npStart;
            double x, op;
            if (a < 0) { np.Opacity = 0; return; }
            if (a < 0.45) { double e = a / 0.45; x = (npW + 30) * (1 - U.BackOut(e)); op = Math.Min(1, e * 2); }
            else if (a < 0.45 + npDur) { x = 0; op = 1; }
            else if (a < 0.85 + npDur) { double e = (a - 0.45 - npDur) / 0.4; x = (npW + 30) * e * e; op = 1 - e; }
            else { np.Opacity = 0; npT.X = npW + 30; return; }
            npT.X = x; np.Opacity = op;
            for (int i = 0; i < npBars.Length; i++)
                npBars[i].ScaleY = 0.25 + 0.75 * U.Clamp(0.35 * Beat + 0.5 * Math.Abs(Math.Sin(t * (5.3 + i * 1.7) + i * 1.1)) * (0.4 + 0.6 * Beat) + 0.15);
        }

        public Hud(Canvas c, double w, double h)
        {
            W = w; Hgt = h;
            var sp = new StackPanel();
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            dotScale = new ScaleTransform(1, 1);
            dot = new Ellipse { Width = 11, Height = 11, Fill = Brushes.Gray, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center,
                                RenderTransform = dotScale, RenderTransformOrigin = new Point(0.5, 0.5) };
            var title = new TextBlock { Text = "LYRIC SHOT", FontFamily = U.Fam("Impact"), FontSize = 17, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            onText = new TextBlock { Text = "ATIVO", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
            onPill = new Border { Background = Pink, CornerRadius = new CornerRadius(6), Padding = new Thickness(7, 1, 7, 1), Margin = new Thickness(9, 0, 0, 0), Child = onText, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(dot); row.Children.Add(title); row.Children.Add(onPill);
            info = new TextBlock { FontFamily = U.Fam("Segoe UI"), FontSize = 13, Foreground = new SolidColorBrush(Color.FromArgb(235, 255, 255, 255)), Margin = new Thickness(0, 5, 0, 6), LineHeight = 17 };
            var meter = new Grid { Width = MeterW, Height = 6, HorizontalAlignment = HorizontalAlignment.Left };
            meter.Children.Add(new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), RadiusX = 3, RadiusY = 3 });
            meterFill = new Rectangle { Fill = Pink, RadiusX = 3, RadiusY = 3, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            meter.Children.Add(meterFill);
            sp.Children.Add(row); sp.Children.Add(info); sp.Children.Add(meter);
            badge = new Border { Child = sp, Background = new SolidColorBrush(Color.FromArgb(200, 14, 9, 16)), BorderBrush = Pink, BorderThickness = new Thickness(4, 0, 0, 0),
                                 CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 9, 14, 10), IsHitTestVisible = false,
                                 Effect = new DropShadowEffect { ShadowDepth = 2, BlurRadius = 10, Opacity = 0.5 } };
            Canvas.SetLeft(badge, 18); Canvas.SetTop(badge, 18);
            c.Children.Add(badge);

            toastText = new TextBlock { FontFamily = U.Fam("Impact"), FontSize = 26, Foreground = Brushes.White, TextAlignment = TextAlignment.Center };
            toast = new Border { Child = toastText, Background = Pink, Padding = new Thickness(26, 6, 26, 8), CornerRadius = new CornerRadius(3), Opacity = 0, IsHitTestVisible = false,
                                 Effect = new DropShadowEffect { ShadowDepth = 4, BlurRadius = 12, Opacity = 0.55 } };
            var tg = new TransformGroup(); toastR = new RotateTransform(-2); toastT = new TranslateTransform(0, -120);
            tg.Children.Add(toastR); tg.Children.Add(toastT);
            toast.RenderTransform = tg; toast.RenderTransformOrigin = new Point(0.5, 0.5);
            c.Children.Add(toast);

            // cartãozinho "tocando agora" no canto superior direito
            npLabel = new TextBlock { Text = L.T("TOCANDO AGORA", "NOW PLAYING"), FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Pink, Margin = new Thickness(0, 0, 0, 2) };
            npTitle = new TextBlock { FontFamily = U.Fam("Impact"), FontSize = 24, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 380 };
            npArtist = new TextBlock { FontFamily = U.Fam("Segoe UI"), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                                       TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 380 };
            var npText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            npText.Children.Add(npLabel); npText.Children.Add(npTitle); npText.Children.Add(npArtist);
            // barrinhas de equalizador que pulam na batida
            var eq = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), Height = 34 };
            npBars = new ScaleTransform[4];
            for (int i = 0; i < 4; i++)
            {
                npBars[i] = new ScaleTransform(1, 0.4);
                eq.Children.Add(new Rectangle { Width = 5, Height = 34, RadiusX = 2, RadiusY = 2, Fill = Pink, Margin = new Thickness(i == 0 ? 0 : 3, 0, 0, 0),
                                                VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = npBars[i], RenderTransformOrigin = new Point(0.5, 1) });
            }
            var npRow = new StackPanel { Orientation = Orientation.Horizontal };
            npRow.Children.Add(eq); npRow.Children.Add(npText);
            npAccent = new SolidColorBrush(U.Rgb(255, 45, 111));
            np = new Border { Child = npRow, Background = new SolidColorBrush(Color.FromArgb(215, 14, 9, 16)), BorderBrush = npAccent, BorderThickness = new Thickness(0, 0, 5, 0),
                              CornerRadius = new CornerRadius(8, 0, 0, 8), Padding = new Thickness(16, 10, 18, 12), Opacity = 0, IsHitTestVisible = false,
                              Effect = new DropShadowEffect { ShadowDepth = 2, BlurRadius = 14, Opacity = 0.55 } };
            npT = new TranslateTransform(500, 0); np.RenderTransform = npT;
            Canvas.SetTop(np, 22);
            c.Children.Add(np);

            helpCanvas = c;
            helpScale = new ScaleTransform(1, 1);
            MakeHelp();
        }

        // ---------- painel de atalhos
        Border help; readonly ScaleTransform helpScale; Canvas helpCanvas; bool helpEn;
        // monta (ou remonta, se o idioma mudou) o quadro de atalhos
        void MakeHelp()
        {
            if (help != null) helpCanvas.Children.Remove(help);
            helpEn = L.En;
            help = BuildHelp();
            help.Opacity = 0; help.Visibility = Visibility.Collapsed;
            help.RenderTransform = helpScale; help.RenderTransformOrigin = new Point(0.5, 0.3);
            helpCanvas.Children.Add(help);
        }
        TextBlock helpMode, helpVibe, helpHidden;
        double helpStart = -10, helpHideAt = -10;
        bool helpOpen;
        static readonly SolidColorBrush PanelBg = new SolidColorBrush(Color.FromArgb(235, 16, 10, 18));
        static readonly SolidColorBrush Dim = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255));

        static Border Key(string k, double size)
        {
            return new Border
            {
                Background = Brushes.White, BorderBrush = new SolidColorBrush(U.Rgb(190, 20, 75)), BorderThickness = new Thickness(0, 0, 0, 4),
                CornerRadius = new CornerRadius(6), MinWidth = size * 1.6, Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = k, FontFamily = U.Fam("Impact"), FontSize = size, Foreground = new SolidColorBrush(U.Rgb(20, 10, 18)), HorizontalAlignment = HorizontalAlignment.Center }
            };
        }

        StackPanel Item(string key, string label, out TextBlock extra)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5) };
            sp.Children.Add(Key(key, 19));
            sp.Children.Add(new TextBlock { Text = label, FontFamily = U.Fam("Segoe UI"), FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });
            extra = new TextBlock { FontFamily = U.Fam("Segoe UI"), FontSize = 13, Foreground = Pink, Margin = new Thickness(8, 2, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(extra);
            return sp;
        }

        StackPanel Group(string title, params StackPanel[] items)
        {
            var g = new StackPanel { Margin = new Thickness(18, 0, 18, 0), MinWidth = 230 };
            g.Children.Add(new TextBlock { Text = title, FontFamily = U.Fam("Impact"), FontSize = 15, Foreground = Pink, Margin = new Thickness(0, 0, 0, 6) });
            g.Children.Add(new Rectangle { Height = 2, Fill = new SolidColorBrush(Color.FromArgb(90, 255, 45, 111)), Margin = new Thickness(0, 0, 0, 6) });
            foreach (var i in items) g.Children.Add(i);
            return g;
        }

        Border BuildHelp()
        {
            TextBlock none;
            var root = new StackPanel();
            root.Children.Add(new Border { Background = Pink, Padding = new Thickness(24, 4, 24, 6), HorizontalAlignment = HorizontalAlignment.Center,
                                           RenderTransform = new RotateTransform(-2), RenderTransformOrigin = new Point(0.5, 0.5), Margin = new Thickness(0, -30, 0, 10),
                                           Effect = new DropShadowEffect { ShadowDepth = 3, BlurRadius = 8, Opacity = 0.5 },
                                           Child = new TextBlock { Text = L.T("ATALHOS DO LYRIC SHOT", "LYRIC SHOT SHORTCUTS"), FontFamily = U.Fam("Impact"), FontSize = 30, Foreground = Brushes.White } });

            var hold = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 16) };
            hold.Children.Add(new TextBlock { Text = L.T("segure", "hold"), FontFamily = U.Fam("Segoe UI"), FontSize = 15, Foreground = Dim, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            hold.Children.Add(Key("Ctrl", 16));
            hold.Children.Add(new TextBlock { Text = "+", FontFamily = U.Fam("Impact"), FontSize = 18, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            hold.Children.Add(Key("Alt", 16));
            hold.Children.Add(new TextBlock { Text = L.T("e aperte a tecla:", "and press:"), FontFamily = U.Fam("Segoe UI"), FontSize = 15, Foreground = Dim, VerticalAlignment = VerticalAlignment.Center });
            root.Children.Add(hold);

            var cols = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            cols.Children.Add(Group(L.T("LETRA", "LYRICS"),
                Item("H", L.T("esconder / mostrar", "hide / show"), out helpHidden),
                Item("M", L.T("posição", "position"), out helpMode),
                Item("V", "vibe", out helpVibe),
                Item("K", L.T("karaokê", "karaoke"), out none),
                Item(", .", L.T("sincronia -/+", "sync -/+"), out none)));
            cols.Children.Add(Group(L.T("BEBIDA (sem o jogo)", "DRINKS (without the game)"),
                Item("B", L.T("tomar um shot", "take a shot"), out none),
                Item("N", L.T("menos bebedeira", "sober up a bit"), out none),
                Item("0", L.T("ficar sóbrio", "fully sober"), out none)));
            cols.Children.Add(Group(L.T("AJUSTES", "SETTINGS"),
                Item("P", L.T("painel: fontes e volume", "panel: fonts and volume"), out none),
                Item("C", L.T("calibrar o arco", "calibrate the arc"), out none),
                Item("A", L.T("painel (fontes, efeitos, volume)", "panel (fonts, effects, volume)"), out none),
                Item("Q", L.T("desligar o mod", "turn the mod off"), out none)));
            root.Children.Add(cols);

            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 0) };
            Action<string> txt = s => foot.Children.Add(new TextBlock { Text = s, FontFamily = U.Fam("Segoe UI"), FontSize = 13, Foreground = Dim, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            txt(L.T("calibrando:", "calibrating:"));
            foreach (var k in new[] { "I", "J", "K", "L" }) { var kb = Key(k, 13); kb.Margin = new Thickness(0, 0, 4, 0); foot.Children.Add(kb); }
            txt(L.T(" move o centro   ·  ", " move the center   ·  "));
            foreach (var k in new[] { "U", "O" }) { var kb = Key(k, 13); kb.Margin = new Thickness(0, 0, 4, 0); foot.Children.Add(kb); }
            txt(L.T(" tamanho   ·  ", " size   ·  "));
            foot.Children.Add(Key("C", 13));
            txt(L.T("salva     ·     fecha sozinho em alguns segundos", "saves     ·     closes by itself in a few seconds"));
            root.Children.Add(foot);

            return new Border { Child = root, Background = PanelBg, BorderBrush = Pink, BorderThickness = new Thickness(0, 4, 0, 4),
                                CornerRadius = new CornerRadius(10), Padding = new Thickness(26, 20, 26, 18), IsHitTestVisible = false,
                                Effect = new DropShadowEffect { ShadowDepth = 6, BlurRadius = 24, Opacity = 0.6 } };
        }

        public void ToggleHelp(double t, string modo, string vibe, bool hidden)
        {
            if (helpEn != L.En && !helpOpen) MakeHelp();
            helpMode.Text = "(" + modo + ")";
            helpVibe.Text = "(" + vibe + ")";
            helpHidden.Text = hidden ? L.T("(oculta)", "(hidden)") : "";
            if (helpOpen) { helpOpen = false; helpStart = t; return; }
            helpOpen = true; helpStart = t; helpHideAt = t + 9;
            help.Visibility = Visibility.Visible;
            help.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(help, (W - help.DesiredSize.Width) / 2);
            Canvas.SetTop(help, Hgt * 0.16);
        }

        void UpdateHelp(double t)
        {
            if (helpOpen && t > helpHideAt) { helpOpen = false; helpStart = t; }
            double a = t - helpStart;
            if (helpOpen)
            {
                double e = U.Clamp(a / 0.3), s = 0.85 + 0.15 * U.BackOut(e);
                helpScale.ScaleX = s; helpScale.ScaleY = s; help.Opacity = Math.Min(1, e * 1.5);
            }
            else if (help.Visibility == Visibility.Visible)
            {
                double e = U.Clamp(a / 0.22), s = 1 - 0.08 * e;
                helpScale.ScaleX = s; helpScale.ScaleY = s; help.Opacity = 1 - e;
                if (e >= 1) help.Visibility = Visibility.Collapsed;
            }
        }

        // ---------- selo e balões
        public void Toast(string text, double secs, bool big)
        {
            if (queue.Count > 4) return;
            queue.Enqueue(new ToastItem { Text = text, Secs = secs, Big = big });
        }

        // state: 2 = jogo conectado (verde), 1 = modo manual (amarelo), 0 = sem música (cinza)
        public void SetStatus(string text, int state, double meter, bool hidden)
        {
            if (info.Text != text) info.Text = text;
            if (state != lastState)
            {
                lastState = state; badgePulse = -10;
                dot.Fill = state == 2 ? new SolidColorBrush(U.Rgb(80, 230, 120)) : (state == 1 ? new SolidColorBrush(U.Rgb(255, 200, 60)) : Brushes.Gray);
            }
            meterFill.Width = MeterW * U.Clamp(meter);
            string on = hidden ? "OCULTO" : "ATIVO";
            if (onText.Text != on) { onText.Text = on; onPill.Background = hidden ? Brushes.DimGray : Pink; }
        }

        public void Pulse(double t) { badgePulse = t; }

        public void Update(double t)
        {
            if (!toastActive && queue.Count > 0)
            {
                var q = queue.Dequeue();
                toastText.Text = q.Text; toastText.FontSize = q.Big ? 36 : 24;
                toastDur = q.Secs; toastStart = t; toastActive = true;
                toast.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(toast, (W - toast.DesiredSize.Width) / 2); Canvas.SetTop(toast, 0);
            }
            if (toastActive)
            {
                double a = t - toastStart, y, op;
                if (a < 0.4) { double e = a / 0.4; y = -110 + 140 * U.BackOut(e); op = Math.Min(1, e * 2); }
                else if (a < 0.4 + toastDur) { y = 30; op = 1; }
                else if (a < 0.7 + toastDur) { double e = (a - 0.4 - toastDur) / 0.3; y = 30 - 140 * e * e; op = 1 - e; }
                else { toastActive = false; y = -120; op = 0; }
                toastT.Y = y; toast.Opacity = op; toastR.Angle = -2 + Math.Sin(t * 2) * 0.7;
            }
            UpdateHelp(t);
            UpdateNowPlaying(t);
            double s = 1 + 0.7 * Beat;
            dotScale.ScaleX = s; dotScale.ScaleY = s;
            dot.Opacity = 0.7 + 0.3 * Math.Sin(t * 4);
            double pa = t - badgePulse;
            badge.Opacity = pa < 0.6 ? 0.75 + 0.25 * Math.Abs(Math.Sin(pa * 15)) : 1;
        }
        }

    // ================================================================== janela
    public class Overlay
        {
        public Window Window; public Stage Stage; public Hud Hud; public AudioMeter Audio;
        public Mixer Mixer = new Mixer();
        public Sessao Sessao = new Sessao();
        public Cam3D Cam3 = new Cam3D();
        public double Drunk;
        readonly ScaleTransform kick;
        readonly DropShadowEffect shadow;

        // sombra preta normal, ou brilho colorido quando o estilo de fonte pede (neon, retrô...)
        public void ApplyLook()
        {
            var pr = Stage.Preset;
            if (pr != null && pr.HasGlow) { shadow.Color = pr.Glow; shadow.ShadowDepth = 0; shadow.BlurRadius = 16; }
            else { shadow.Color = Colors.Black; shadow.ShadowDepth = 2; shadow.BlurRadius = 7; }
            if (Kara != null)
            {
                // o karaokê usa a fonte e as cores escolhidas no painel
                Kara.Font = !string.IsNullOrEmpty(Stage.CustomFont) ? Stage.CustomFont : (pr != null ? pr.Font : "Segoe UI|Black");
                Kara.Upper = pr != null && pr.Upper;
                Kara.Base = pr != null ? pr.Base : Colors.White;
                Kara.Fill = pr != null ? pr.Hi : Color.FromRgb(255, 45, 111);
                Kara.ApplyLook();
            }
        }
        double last, lineStart, lineDur = 1, lpAt, lpSetAt; bool playing;

        public double Now { get { return U.Now; } }
        public int Vibe { get { return Audio.Vibe; } }
        public string VibeName { get { return AudioMeter.VibeNames[Audio.Vibe]; } }

        public Overlay()
        {
            double W = SystemParameters.PrimaryScreenWidth, H = SystemParameters.PrimaryScreenHeight;
            Window = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = !GpuMode, Background = Brushes.Transparent, Topmost = true,
                                  ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize, Focusable = false,
                                  Left = 0, Top = 0, Width = W, Height = H, Title = "Lyric Shot" };
            var root = new Grid();
            var layer = new Canvas { Width = W, Height = H };
            shadow = new DropShadowEffect { ShadowDepth = 2, BlurRadius = 7, Color = Colors.Black, Opacity = 1 };
            var shadowHost = new Border { Child = layer, Effect = shadow };
            kick = new ScaleTransform(1, 1, W / 2, H * 0.45);
            shadowHost.RenderTransform = kick;
            var blurHost = new Border { Child = shadowHost };
            var ghostBrush = new VisualBrush(shadowHost) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top,
                                                           ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, W, H),
                                                           ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, W, H) };
            var ghost = new Rectangle { Width = W, Height = H, Fill = ghostBrush, Opacity = 0, Visibility = Visibility.Collapsed,
                                        Effect = new BlurEffect { Radius = 3 }, IsHitTestVisible = false };
            var gt = new TranslateTransform(); ghost.RenderTransform = gt;
            var hud = new Canvas { Width = W, Height = H };
            black = new Rectangle { Width = W, Height = H, Fill = Brushes.Black, Opacity = 0, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            var karaHost = new Canvas { Width = W, Height = H, IsHitTestVisible = false };
            root.Children.Add(ghost); root.Children.Add(blurHost); root.Children.Add(karaHost); root.Children.Add(hud); root.Children.Add(black);
            Kara = new Karaoke(karaHost, W, H);
            Window.Content = root;

            Stage = new Stage(layer, hud, W, H) { Ghost = ghost, GhostT = gt, BlurHost = blurHost, Cam = Cam3 };
            Hud = new Hud(hud, W, H);
            Audio = new AudioMeter();

            Window.SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(Window).Handle;
                int ex = Native.GetWindowLong(hwnd, -20);
                // o WPF tira a marca "layered" dessa janela, e sem ela o clique do mouse não atravessa para o jogo:
                // este gancho roda depois do WPF e devolve as marcas a cada mudança de estilo
                Native.ManterClickThrough(hwnd);
                Native.SetWindowLong(hwnd, -20, ex | 0x20 | 0x80 | 0x80000 | 0x08000000);
                if (GpuMode)
                {
                    // janela desenhada direto pela placa de vídeo: o fundo transparente vem do DWM (o "vidro" do Windows)
                    // em vez da cópia de tela inteira a cada quadro, que segurava a letra em ~30 quadros por segundo
                    var src = HwndSource.FromHwnd(hwnd);
                    if (src != null && src.CompositionTarget != null) src.CompositionTarget.BackgroundColor = Colors.Transparent;
                    var m = new Native.MARGINS { L = -1, R = -1, T = -1, B = -1 };
                    Native.DwmExtendFrameIntoClientArea(hwnd, ref m);
                    Native.SetLayeredWindowAttributes(hwnd, 0, 255, 2);
                }
            };
            CompositionTarget.Rendering += OnFrame;
            Window.Closed += delegate { CompositionTarget.Rendering -= OnFrame; Audio.Stop(); Mic.Ligar(false); Mixer.Stop(); WriteBeat(0, true); };
        }

        // ---------- apagão: tela escura por um instante, a letra some por alguns segundos
        readonly Rectangle black;
        double bStart = -100, bHold;
        readonly Random brnd = new Random();
        public bool InBlackout { get { return Now - bStart < bHold + 0.8; } }
        public void Apagao()
        {
            double t = Now;
            if (InBlackout) return;
            bStart = t; bHold = 0.45 + brnd.NextDouble() * 0.7;
            Stage.ForgetFrom = t; Stage.ForgetUntil = t + bHold + 2.5 + brnd.NextDouble() * 3.5;
        }
        void UpdateBlackout(double t)
        {
            double a = t - bStart, op;
            if (a < 0 || a > bHold + 0.8) op = 0;
            else if (a < 0.12) op = a / 0.12;
            else if (a < 0.12 + bHold) op = 1 - 0.06 * Math.Sin(a * 30);     // um tremidinho, como piscar pesado
            else op = 1 - (a - 0.12 - bHold) / 0.68;
            op = U.Clamp(op) * 0.94;
            black.Opacity = op;
            black.Visibility = op > 0.001 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---------- ponte da batida para o jogo (o mod do UE4SS mexe na câmera)
        // efeito antigo (o jogo mexia no zoom no ritmo): foi tirado, fica sempre desligado e o mod do jogo não mexe na câmera
        public bool CamOn = false; public double CamForca = 0;
        public static readonly string BeatFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LyricShot_batida.txt");
        long beatSeq; double lastBeatWrite; bool camWasOn;
        void WriteBeat(double t, bool force)
        {
            bool on = CamOn && !force;
            if (!on && !camWasOn && !force) return;
            if (!force && t - lastBeatWrite < 0.012) return;
            lastBeatWrite = t; camWasOn = on;
            bool ativo = !force && Audio.Active(t);
            string s = string.Format(CultureInfo.InvariantCulture, "{0};{1:0.###};{2:0.###};{3};{4:0.###};{5:0.###};{6:0.###};{7:0.##};{8:0};{9};{10:0.###}\n",
                ++beatSeq, ativo ? Audio.BeatPulse(t) : 0, Audio.Phase(t), Audio.Vibe, ativo ? U.Clamp(Audio.Energy) : 0, ativo ? U.Clamp(Audio.Bass) : 0,
                Drunk, on ? CamForca : 0, Audio.Bpm, ativo ? 1 : 0, t);
            try { System.IO.File.WriteAllText(BeatFile, s); } catch { }
        }

        public Karaoke Kara;
        public readonly Mic Mic = new Mic(); public bool MicPref;     // o microfone só abre com a opção ligada E o karaokê na tela
        public void SetTiming(double start, double dur, double lp, bool isPlaying)
        {
            lineStart = start; lineDur = dur; lpAt = lp; lpSetAt = Now; playing = isPlaying;
        }

        // medidor de quadros (pra achar travadas): escreve em %TEMP%\LyricShot_fps.txt a cada 3 s
        public static bool GpuMode = true; public static string FpsFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LyricShot_fps.txt");
        int fpsN, fpsG25, fpsG50; double fpsMax, fpsT0 = -1, fpsWork, fpsWorkMax;
        void FpsStat(double t, double gap, double work)
        {
            if (fpsT0 < 0) fpsT0 = t;
            fpsN++; if (gap > 0.025) fpsG25++; if (gap > 0.05) fpsG50++; if (gap > fpsMax) fpsMax = gap;
            fpsWork += work; if (work > fpsWorkMax) fpsWorkMax = work;
            if (t - fpsT0 < 3) return;
            try
            {
                System.IO.File.WriteAllText(FpsFile, string.Format(CultureInfo.InvariantCulture,
                    "{0:HH:mm:ss} quadros/s {1:0.0} · pausas >25ms {2} · >50ms {3} · maior {4:0}ms · trabalho médio {5:0.0}ms maior {6:0}ms\n",
                    DateTime.Now, fpsN / (t - fpsT0), fpsG25, fpsG50, fpsMax * 1000, fpsWork / Math.Max(1, fpsN) * 1000, fpsWorkMax * 1000));
            }
            catch { }
            fpsN = fpsG25 = fpsG50 = 0; fpsMax = fpsWork = fpsWorkMax = 0; fpsT0 = t;
        }

        void OnFrame(object sender, EventArgs e)
        {
            double t0 = Now;
            OnFrame2();
            FpsStat(t0, t0 - lastF, Now - t0); lastF = t0;
        }
        double lastF;

        void OnFrame2()
        {
            double t = Now, dt = Math.Min(0.1, t - last); last = t;
            double lp = lpAt + (playing ? Math.Min(1.0, t - lpSetAt) : 0);
            double prog = lineDur > 0 ? U.Clamp((lp - lineStart) / lineDur) : 1;
            try
            {
                Audio.Classify(t);
                if (Stage.World3D) Cam3.Read(t);
                double beat = Audio.BeatPulse(t);
                Stage.Beat = beat; Stage.Phase = Audio.Phase(t); Stage.Energy = U.Clamp(Audio.Energy); Stage.Bass = U.Clamp(Audio.Bass); Stage.BeatCount = Audio.BeatCount;
                double k = Audio.Vibe == AudioMeter.PESADA ? 0.035 : (Audio.Vibe == AudioMeter.CALMA ? 0 : 0.015);
                kick.ScaleX = kick.ScaleY = 1 + k * beat;
                Hud.Beat = beat;
                Stage.Update(t, dt, prog, Drunk);
                Mic.Ligar(MicPref && Kara.On && playing);
                Kara.MicOn = Mic.Ligado && Mic.Erro.Length == 0; Kara.Voz = Mic.Voz;
                Kara.Update(t, dt, lp, beat, Drunk);
                Hud.Update(t);
                UpdateBlackout(t);
                WriteBeat(t, false);
                Sessao.Tick(dt, Drunk, Audio.Vibe, playing && Audio.Active(t));
            }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }
        }
}
