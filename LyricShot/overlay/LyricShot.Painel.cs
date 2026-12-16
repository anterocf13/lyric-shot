// Painel do Lyric Shot: janela clicável com abas (Fontes, Letra, Volume, Atalhos) + mixer de volume por app.
// Compilado junto com LyricShot.Motor.cs (usa os "using" de lá: este arquivo não pode ter "using").
namespace LB
{
    // ================================================================== ajustes salvos
    public class Prefs
    {
        public double HeadX { get; set; }
        public double HeadY { get; set; }
        public double Raio { get; set; }
        public string Modo { get; set; }
        public string Vibe { get; set; }
        public string Preset { get; set; }
        public string Fonte { get; set; }
        public double Tamanho { get; set; }
        public bool MixOn { get; set; }
        public double VolJogo { get; set; }
        public double VolMusica { get; set; }
        public bool Abaixar { get; set; }
        public double NivelAbaixar { get; set; }
        public bool CamOn { get; set; }
        public double CamForca { get; set; }
        public bool CoresCapa { get; set; }
        public bool Apagao { get; set; }
        public bool ResumoAuto { get; set; }
        public bool AvisoMusica { get; set; }
        public bool Mundo3D { get; set; }
        public double VolBGM { get; set; }
        public double VolVoz { get; set; }
        public double VolSE { get; set; }
        public bool LetraLerda { get; set; }
        public bool Karaoke { get; set; }
        public double Distancia3D { get; set; }
        public Prefs()
        {
            HeadX = 0.5; HeadY = 0.40; Raio = 0.20; Modo = "Vivo"; Vibe = "Auto"; Preset = "auto"; Fonte = ""; Tamanho = 1.0;
            MixOn = false; VolJogo = 1.0; VolMusica = 1.0; Abaixar = false; NivelAbaixar = 0.35;
            CamOn = true; CamForca = 1.0; CoresCapa = true; Apagao = true; ResumoAuto = true; AvisoMusica = true; Mundo3D = true; Distancia3D = 320; VolBGM = 1; VolVoz = 1; VolSE = 1; LetraLerda = false;
        }
    }

    // ================================================================== estatísticas da noitada + cartão
    public class MusicaSessao
    {
        public string Titulo, Artista; public double Segundos, Pico; public int Shots;
        public Color Cor = Color.FromRgb(255, 45, 111);
    }

    public class Sessao
    {
        public DateTime Inicio = DateTime.Now;
        public int Shots, Vomitos, Apagoes;
        public double Pico, SegPukey, Segundos, SegMusica;
        public double[] VibeSeg = new double[4];
        public List<MusicaSessao> Musicas = new List<MusicaSessao>();
        MusicaSessao atual; double lastShot = -100;
        public static string Pasta { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Lyric Shot"); } }

        public void Musica(string titulo, string artista)
        {
            if (string.IsNullOrEmpty(titulo)) { atual = null; return; }
            artista = artista ?? "";
            foreach (var m in Musicas) if (m.Titulo == titulo && m.Artista == artista) { atual = m; return; }
            atual = new MusicaSessao { Titulo = titulo, Artista = artista }; Musicas.Add(atual);
        }
        public void Cor(Color c) { if (atual != null) atual.Cor = c; }
        public void Tick(double dt, double d, int vibe, bool tocando)
        {
            Segundos += dt; if (d > Pico) Pico = d; if (d >= 0.8) SegPukey += dt;
            if (tocando)
            {
                SegMusica += dt; if (vibe >= 0 && vibe < 4) VibeSeg[vibe] += dt;
                if (atual != null) { atual.Segundos += dt; if (d > atual.Pico) atual.Pico = d; }
            }
        }
        // devolve false se for o mesmo gole contado de novo
        public bool Shot() { double t = U.Now; if (t - lastShot < 1.2) return false; lastShot = t; Shots++; if (atual != null) atual.Shots++; return true; }
        public void Vomito() { Vomitos++; }
        public void Apagou() { Apagoes++; }
        public bool TemConteudo { get { return Segundos > 120 && (Shots > 0 || SegMusica > 60); } }

        public static string Nivel(double d)
        {
            if (d < 0.15) return "Sóbrio de raiz"; if (d < 0.35) return "Copo d'água"; if (d < 0.55) return "Alegrinho de leve";
            if (d < 0.8) return "Bêbado profissional"; return "Lenda do PUKEY";
        }
        public static string Tempo(double s)
        {
            int m = (int)(s / 60);
            return m >= 60 ? (m / 60) + "h" + (m % 60).ToString("00") : m + ":" + ((int)s % 60).ToString("00");
        }
        public static string Duracao(double s)
        {
            int m = (int)Math.Round(s / 60);
            return m >= 60 ? (m / 60) + "h" + (m % 60).ToString("00") : Math.Max(1, m) + " min";
        }
        public List<MusicaSessao> Top(int n)
        {
            var l = new List<MusicaSessao>();
            foreach (var m in Musicas) if (m.Segundos >= 20 || m.Shots > 0) l.Add(m);
            l.Sort((a, b) => b.Shots != a.Shots ? b.Shots.CompareTo(a.Shots) : b.Segundos.CompareTo(a.Segundos));
            if (l.Count > n) l.RemoveRange(n, l.Count - n);
            return l;
        }
        public string VibeDaNoite()
        {
            int best = -1; for (int i = 0; i < 4; i++) if (VibeSeg[i] > 5 && (best < 0 || VibeSeg[i] > VibeSeg[best])) best = i;
            return best < 0 ? "" : AudioMeter.VibeNames[best];
        }

        static TextBlock T(string s, string font, double size, Brush fg, FontWeight w)
        { return new TextBlock { Text = s, FontFamily = U.Fam(font), FontSize = size, Foreground = fg, FontWeight = w, TextTrimming = TextTrimming.CharacterEllipsis }; }

        // desenha o cartão 1080x1350 (formato de post) e salva PNG; devolve o caminho
        public string SalvarCartao()
        {
            var top = Top(5);
            Color acc = top.Count > 0 ? top[0].Cor : Color.FromRgb(255, 45, 111);
            var accB = new SolidColorBrush(acc);
            var pink = new SolidColorBrush(Color.FromRgb(255, 45, 111));
            var dim = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255));
            var white = Brushes.White;
            var root = new Grid { Width = 1080, Height = 1350, ClipToBounds = true,
                Background = new LinearGradientBrush(U.Lerp(acc, Colors.Black, 0.62), Color.FromRgb(16, 9, 18), new Point(0, 0), new Point(0.3, 1)) };
            root.Children.Add(new Ellipse { Width = 760, Height = 760, Fill = new SolidColorBrush(Color.FromArgb(40, acc.R, acc.G, acc.B)),
                                            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -260, -260, 0) });
            root.Children.Add(new Ellipse { Width = 520, Height = 520, Fill = new SolidColorBrush(Color.FromArgb(28, 255, 45, 111)),
                                            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(-200, 0, 0, -160) });
            var sp = new StackPanel { Margin = new Thickness(80, 70, 80, 0) };
            root.Children.Add(sp);

            sp.Children.Add(new Border { Background = pink, Padding = new Thickness(26, 4, 26, 10), HorizontalAlignment = HorizontalAlignment.Left,
                RenderTransform = new RotateTransform(-3), Effect = new DropShadowEffect { ShadowDepth = 6, BlurRadius = 16, Opacity = 0.5 },
                Child = T("RESUMO DA NOITADA", "Impact", 74, white, FontWeights.Normal) });
            var pt = new CultureInfo("pt-BR");
            sp.Children.Add(new TextBlock { Text = Inicio.ToString("dddd, d 'de' MMMM 'de' yyyy", pt) + "  ·  " + Duracao(Segundos) + " de rolê",
                FontSize = 28, Foreground = dim, Margin = new Thickness(4, 26, 0, 0) });
            sp.Children.Add(T(Nivel(Pico), "Impact", 84, accB, FontWeights.Normal));
            ((TextBlock)sp.Children[sp.Children.Count - 1]).Margin = new Thickness(0, 18, 0, 0);
            ((TextBlock)sp.Children[sp.Children.Count - 1]).Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 24, Color = acc, Opacity = 0.8 };

            var grid = new UniformGrid { Columns = 2, Margin = new Thickness(-10, top.Count > 3 ? 16 : 26, -10, 0) };
            Action<string, string> tile = (big, label) =>
            {
                var t = new StackPanel();
                t.Children.Add(T(big, "Impact", 92, white, FontWeights.Normal));
                t.Children.Add(T(label, "Segoe UI", 24, dim, FontWeights.SemiBold));
                grid.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), CornerRadius = new CornerRadius(26),
                    Padding = new Thickness(34, 14, 24, 22), Margin = new Thickness(10), BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                    BorderThickness = new Thickness(1), Child = t });
            };
            tile(Shots.ToString(), Shots == 1 ? "SHOT" : "SHOTS");
            tile((int)Math.Round(Pico * 100) + "%", "PICO DE BEBEDEIRA");
            tile(Tempo(SegPukey), "NO NÍVEL PUKEY");
            tile(Vomitos + " · " + Apagoes, "VÔMITOS · APAGÕES");
            sp.Children.Add(grid);

            sp.Children.Add(new TextBlock { Text = "A TRILHA DO PORRE", FontFamily = U.Fam("Impact"), FontSize = 40, Foreground = pink, Margin = new Thickness(0, top.Count > 3 ? 22 : 34, 0, 6) });
            if (top.Count == 0)
                sp.Children.Add(T("nenhuma música tocou... bebeu no silêncio?", "Segoe UI", 28, dim, FontWeights.Normal));
            for (int i = 0; i < top.Count; i++)
            {
                var m = top[i];
                bool apertado = top.Count > 3;
                var row = new Grid { Margin = new Thickness(0, apertado ? 2 : 6, 0, apertado ? 2 : 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var num = T((i + 1).ToString(), "Impact", 46, new SolidColorBrush(m.Cor), FontWeights.Normal);
                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var tt = T(m.Titulo, "Segoe UI", apertado ? 27 : 30, white, FontWeights.Bold); tt.TextTrimming = TextTrimming.CharacterEllipsis; info.Children.Add(tt);
                info.Children.Add(T(m.Artista, "Segoe UI", apertado ? 19 : 22, dim, FontWeights.Normal));
                var shots = T(m.Shots == 0 ? "só no clima" : m.Shots + (m.Shots == 1 ? " shot" : " shots"), "Segoe UI", 26,
                              m.Shots > 0 ? (Brush)pink : dim, FontWeights.Bold);
                shots.VerticalAlignment = VerticalAlignment.Center; shots.Margin = new Thickness(16, 0, 0, 0);
                Grid.SetColumn(info, 1); Grid.SetColumn(shots, 2);
                row.Children.Add(num); row.Children.Add(info); row.Children.Add(shots);
                sp.Children.Add(row);
            }
            string vibe = VibeDaNoite();
            var foot = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(80, 0, 80, 54) };
            if (vibe.Length > 0) foot.Children.Add(T("vibe da noite: " + vibe, "Impact", 34, accB, FontWeights.Normal));
            foot.Children.Add(T("LYRIC SHOT  ·  mod para PUKEY GODDESS SHOT TRICK", "Segoe UI", 20, dim, FontWeights.SemiBold));
            root.Children.Add(foot);

            // se a trilha não couber em cima do rodapé, tira as últimas músicas até caber
            var inf = new Size(1080, double.PositiveInfinity);   // largura do cartão inteiro (as margens saem de dentro)
            foot.Measure(inf);
            double limite = 1350 - foot.DesiredSize.Height - 16;   // os DesiredSize já incluem as margens (do sp e do rodapé)
            sp.Measure(inf);
            while (sp.DesiredSize.Height > limite && sp.Children.Count > 0 && sp.Children[sp.Children.Count - 1] is Grid)
            {
                sp.Children.RemoveAt(sp.Children.Count - 1);
                sp.Measure(inf);
            }

            var size = new Size(1080, 1350);
            root.Measure(size); root.Arrange(new Rect(size)); root.UpdateLayout();
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(1080, 1350, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(root);
            System.IO.Directory.CreateDirectory(Pasta);
            string path = System.IO.Path.Combine(Pasta, "resumo_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".png");
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
            using (var fs = System.IO.File.Create(path)) enc.Save(fs);
            return path;
        }
    }

    // ================================================================== estilos de fonte prontos
    public class FontPreset
    {
        public string Id, Name, Font, Desc; public Color Base, Hi, Glow; public bool HasGlow, Rainbow, Upper, Italic;
        static FontPreset M(string id, string name, string font, string desc, Color b, Color h, Color glow, bool hasGlow, bool rainbow, bool upper, bool italic)
        {
            return new FontPreset { Id = id, Name = name, Font = font, Desc = desc, Base = b, Hi = h, Glow = glow, HasGlow = hasGlow, Rainbow = rainbow, Upper = upper, Italic = italic };
        }
        static Color C(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }
        public static readonly FontPreset[] All = {
            M("auto",     "Automática",  "Segoe UI|Black",     "muda com a vibe da música", C(255,255,255), C(255,45,111),  Colors.Black,     false, true,  false, false),
            M("limpa",    "Limpa",       "Segoe UI|Bold",      "simples e legível",         C(255,255,255), C(120,200,255), Colors.Black,     false, false, false, false),
            M("neon",     "Neon",        "Bahnschrift|Bold",   "brilho rosa",               C(255,232,250), C(255,79,216),  C(255,30,170),    true,  false, false, false),
            M("clipe",    "CLIPE",       "Impact",             "letra de videoclipe",       C(255,255,255), C(255,225,77),  Colors.Black,     false, false, true,  false),
            M("arcoiris", "Arco-íris",   "Comic Sans MS|Bold", "cada palavra uma cor",      C(255,255,255), C(255,45,111),  Colors.Black,     false, true,  false, false),
            M("karaoke",  "Karaokê",     "Arial|Black",        "acende azul ao cantar",     C(255,255,255), C(0,229,255),   C(0,110,255),     true,  false, false, false),
            M("pordosol", "Pôr do sol",  "Georgia|Bold",       "laranja quente",            C(255,220,160), C(255,94,120),  C(255,110,30),    true,  false, false, true),
            M("retro",    "RETRÔ",       "Consolas|Bold",      "terminal verde",            C(190,255,180), C(124,255,107), C(30,200,60),     true,  false, true,  false),
            M("elegante", "Elegante",    "Gabriola|Bold",      "dourado clássico",          C(255,246,220), C(255,205,90),  Colors.Black,     false, false, false, false),
            M("sonho",    "Sonho",       "Segoe Script|Bold",  "lilás flutuante",           C(238,228,255), C(190,150,255), C(140,90,255),    true,  false, false, false),
            M("gibi",     "GIBI",        "Comic Sans MS|Bold", "balão de quadrinho",        C(255,255,255), C(255,220,0),   Colors.Black,     false, false, true,  false),
            M("pichacao", "Pichação",    "Ink Free|Bold",      "rabiscado à mão",           C(225,255,205), C(140,255,60),  Colors.Black,     false, false, false, false),
            M("grito",    "GRITO",       "Impact",             "vermelho que pulsa",        C(255,230,230), C(255,40,40),   C(210,0,0),       true,  false, true,  false),
            M("maquina",  "Máquina",     "Courier New|Bold",   "máquina de escrever",       C(240,240,240), C(255,200,0),   Colors.Black,     false, false, false, false),
            // fontes do próprio PUKEY GODDESS SHOT TRICK (gratuitas; ficam na pasta overlay\fontes)
            M("taverna",  "Taverna",     "Amarante",           "fonte do jogo · gótica",    C(255,232,240), C(255,45,111),  C(140,0,55),      true,  false, false, false),
            M("pukey",    "PUKEY",       "Jupiteroid|Bold",    "fonte do jogo · redondinha",C(255,240,250), C(255,79,170),  C(255,30,140),    true,  false, true,  false),
            M("cartaz",   "Cartaz",      "Oswald|SemiBold",    "fonte do jogo · alta",      C(255,255,255), C(255,45,111),  Colors.Black,     false, false, true,  false),
        };
        public static FontPreset Find(string id)
        {
            foreach (var p in All) if (p.Id == id) return p;
            return All[0];
        }
    }

    // ================================================================== volume por aplicativo (igual ao Mixer do Windows)
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr ctl);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr vol);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int n);
        [PreserveSig] int GetSession(int i, out IAudioSessionControl2 s);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr ctx);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr ctx);
        [PreserveSig] int GetGroupingParam(out Guid g);
        [PreserveSig] int SetGroupingParam(IntPtr g, IntPtr ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int GetSessionIdentifier(out IntPtr s);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr s);
        [PreserveSig] int GetProcessId(out uint pid);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolume(out float level);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }

    public class Mixer
    {
        // o que o painel pede
        public bool Enabled, Duck; public double GameVol = 1, MusicVol = 1, DuckLevel = 0.35;
        // o que está acontecendo (lido pelo painel)
        public double GamePeak, MusicPeak, GameNow = -1, MusicNow = -1; public bool GameFound, Ducking;
        public string MusicApps = "", Error = "";

        static readonly string[] MusicProcs = { "spotify", "chrome", "msedge", "brave", "firefox", "opera", "vivaldi", "youtube music", "youtubemusic",
            "deezer", "amazon music", "tidal", "applemusic", "itunes", "foobar2000", "vlc", "aimp", "winamp", "wmplayer", "music.ui", "microsoft.media.player" };
        bool running; double duckK = 1, lastMusic = -100;
        Guid ctx = Guid.Empty;
        readonly Dictionary<uint, string> names = new Dictionary<uint, string>();

        Thread th;
        public void Start() { if (running) return; running = true; th = new Thread(Loop) { IsBackground = true, Name = "LB-mixer" }; th.Start(); }
        // espera o último ajuste (devolve o volume do jogo se estava abaixado)
        public void Stop() { running = false; if (th != null) th.Join(1500); }

        public static int Kind(string proc)
        {
            string p = (proc ?? "").ToLowerInvariant();
            if (p.Contains("pukey")) return 1;
            foreach (var m in MusicProcs) if (p == m) return 2;
            return 0;
        }
        static string Pretty(string p)
        {
            switch (p.ToLowerInvariant())
            {
                case "spotify": return "Spotify"; case "chrome": return "Chrome"; case "msedge": return "Edge"; case "brave": return "Brave";
                case "firefox": return "Firefox"; case "opera": return "Opera"; case "youtube music": case "youtubemusic": return "YouTube Music";
                default: return p.Length > 0 ? char.ToUpper(p[0]) + p.Substring(1) : p;
            }
        }
        string Name(uint pid)
        {
            string n;
            if (names.TryGetValue(pid, out n)) return n;
            try { n = Process.GetProcessById((int)pid).ProcessName; } catch { n = ""; }
            if (names.Count > 300) names.Clear();
            names[pid] = n; return n;
        }

        void Loop()
        {
            while (running)
            {
                try { Tick(false); Error = ""; } catch (Exception ex) { Error = ex.Message; }
                Thread.Sleep(150);
            }
            try { Tick(true); } catch { }      // ao fechar: tira o "abaixar" do jogo
        }

        void Tick(bool final)
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            IMMDevice dev = null; IAudioSessionManager2 mgr = null; IAudioSessionEnumerator se = null;
            try
            {
                if (en.GetDefaultAudioEndpoint(0, 1, out dev) < 0 || dev == null) return;
                Guid iid = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"); object o;
                Marshal.ThrowExceptionForHR(dev.Activate(ref iid, 23, IntPtr.Zero, out o));
                mgr = (IAudioSessionManager2)o;
                Marshal.ThrowExceptionForHR(mgr.GetSessionEnumerator(out se));
                int n; se.GetCount(out n);
                double now = U.Now, gp = 0, mp = 0, gNow = -1, mNow = -1; bool gf = false;
                var apps = new List<string>();
                double target = (Enabled && Duck && now - lastMusic < 1.5) ? DuckLevel : 1;
                duckK += (target - duckK) * (target < duckK ? 0.15 : 0.06);
                if (final) duckK = 1;
                for (int i = 0; i < n; i++)
                {
                    IAudioSessionControl2 c;
                    if (se.GetSession(i, out c) < 0 || c == null) continue;
                    try
                    {
                        uint pid; c.GetProcessId(out pid);
                        if (pid == 0) continue;
                        string name = Name(pid); int kind = Kind(name);
                        if (kind == 0) continue;
                        float peak = 0; try { ((IAudioMeterInformation)c).GetPeakValue(out peak); } catch { }
                        var vol = (ISimpleAudioVolume)c; float cur; vol.GetMasterVolume(out cur);
                        if (kind == 1)
                        {
                            gf = true; gp = Math.Max(gp, peak);
                            if (Enabled)
                            {
                                double want = GameVol * duckK;
                                if (Math.Abs(cur - want) > 0.006) { vol.SetMasterVolume((float)want, ref ctx); cur = (float)want; }
                            }
                            gNow = cur;
                        }
                        else
                        {
                            mp = Math.Max(mp, peak);
                            if (peak > 0.015) lastMusic = now;
                            string label = Pretty(name); if (!apps.Contains(label)) apps.Add(label);
                            if (Enabled && Math.Abs(cur - MusicVol) > 0.006) { vol.SetMasterVolume((float)MusicVol, ref ctx); cur = (float)MusicVol; }
                            mNow = Math.Max(mNow, cur);
                        }
                    }
                    finally { Marshal.ReleaseComObject(c); }
                }
                GamePeak = gp; MusicPeak = mp; GameFound = gf; GameNow = gNow; MusicNow = mNow;
                MusicApps = string.Join(", ", apps.ToArray()); Ducking = duckK < 0.97;
            }
            finally
            {
                if (se != null) Marshal.ReleaseComObject(se);
                if (mgr != null) Marshal.ReleaseComObject(mgr);
                if (dev != null) Marshal.ReleaseComObject(dev);
                Marshal.ReleaseComObject(en);
            }
        }
    }

    // ================================================================== a janela do painel
    public class Painel
    {
        public Window Win; public Prefs P; public event EventHandler Changed;
        readonly Overlay ov; readonly Mixer mix;
        readonly Dictionary<string, FrameworkElement> pages = new Dictionary<string, FrameworkElement>();
        readonly Dictionary<string, Border> tabs = new Dictionary<string, Border>();
        readonly List<Action> refreshers = new List<Action>();
        readonly Dictionary<string, Border> cards = new Dictionary<string, Border>();
        string page = "Fontes";
        TextBlock prevText; Run prevA, prevB; TextBlock prevInfo;
        ListBox fontList; TextBox search; List<string> allFonts;
        Rectangle gameBar, musicBar; TextBlock gameInfo, musicInfo, duckInfo;
        readonly DispatcherTimer meter;
        bool loading;

        static SolidColorBrush Br(byte a, byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromArgb(a, r, g, b)); x.Freeze(); return x; }
        static readonly SolidColorBrush Pink = Br(255, 255, 45, 111), Bg = Br(246, 18, 11, 20), Side = Br(255, 24, 15, 27),
            Card = Br(255, 34, 22, 38), CardHover = Br(255, 48, 30, 54), Dim = Br(170, 255, 255, 255), Line = Br(60, 255, 255, 255), White = Br(255, 255, 255, 255);

        public Painel(Overlay overlay, Prefs prefs)
        {
            ov = overlay; P = prefs; mix = overlay.Mixer;
            Win = new Window
            {
                Title = "Painel do Lyric Shot", Width = 920, Height = 680, WindowStyle = WindowStyle.None, AllowsTransparency = true,
                Background = Brushes.Transparent, Topmost = true, ShowInTaskbar = true, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, FontFamily = U.Fam("Segoe UI"), Foreground = White
            };
            var ic = U.Icon(); if (ic != null) Win.Icon = ic;
            Win.Closing += (s, e) => { e.Cancel = true; Hide(); };
            Win.KeyDown += (s, e) => { if (e.Key == Key.Escape) Hide(); };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(64) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(112) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ---- topo (arrastar)
            var head = new Grid { Background = Side };
            head.MouseLeftButtonDown += (s, e) => { try { Win.DragMove(); } catch { } };
            var title = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0) };
            title.Children.Add(new Border { Background = Pink, Padding = new Thickness(10, 1, 10, 3), RenderTransform = new RotateTransform(-3), Margin = new Thickness(0, 0, 14, 0),
                Child = new TextBlock { Text = "LYRIC SHOT", FontFamily = U.Fam("Impact"), FontSize = 22, Foreground = White } });
            title.Children.Add(new TextBlock { Text = "painel  ·  F8 no jogo ou Ctrl+Alt+A abre e fecha", FontSize = 13, Foreground = Dim, VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(title);
            var close = Btn("✕", Hide, 40); close.HorizontalAlignment = HorizontalAlignment.Right; close.Margin = new Thickness(0, 0, 14, 0); close.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(close);
            Grid.SetColumnSpan(head, 2); grid.Children.Add(head);

            // ---- abas
            var side = new StackPanel { Background = Side };
            var sideHost = new Border { Background = Side, Child = side, Padding = new Thickness(10, 10, 10, 0) };
            Grid.SetRow(sideHost, 1); grid.Children.Add(sideHost);
            var host = new Grid { Margin = new Thickness(22, 14, 18, 8) };
            Grid.SetRow(host, 1); Grid.SetColumn(host, 1); grid.Children.Add(host);

            AddPage(side, host, "Fontes", "Aa", BuildFonts());
            AddPage(side, host, "Letra", "≈", BuildLetra());
            AddPage(side, host, "Efeitos", "✦", BuildEfeitos());
            AddPage(side, host, "Volume", "♪", BuildVolume());
            AddPage(side, host, "Resumo", "★", BuildResumo());
            AddPage(side, host, "Atalhos", "⌨", BuildAtalhos());

            // ---- prévia + botões
            var foot = new Grid { Background = Side };
            foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var prevBox = new Border
            {
                Margin = new Thickness(18, 14, 14, 14), CornerRadius = new CornerRadius(10), ClipToBounds = true,
                Background = new LinearGradientBrush(Color.FromRgb(58, 28, 74), Color.FromRgb(20, 40, 70), 0)
            };
            var pg = new Grid();
            prevA = new Run(); prevB = new Run();
            prevText = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap };
            prevText.Inlines.Add(prevA); prevText.Inlines.Add(prevB);
            prevInfo = new TextBlock { Text = "PRÉVIA", FontSize = 10, Foreground = Dim, Margin = new Thickness(10, 6, 0, 0) };
            pg.Children.Add(prevText); pg.Children.Add(prevInfo);
            prevBox.Child = pg;
            foot.Children.Add(prevBox);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0) };
            btns.Children.Add(Btn("Restaurar aba", ResetPage, 130));
            var done = Btn("Pronto", Hide, 110); done.Background = Pink; done.Margin = new Thickness(10, 0, 0, 0);
            btns.Children.Add(done);
            Grid.SetColumn(btns, 1); foot.Children.Add(btns);
            Grid.SetRow(foot, 2); Grid.SetColumnSpan(foot, 2); grid.Children.Add(foot);

            Win.Content = new Border { Background = Bg, CornerRadius = new CornerRadius(14), BorderBrush = Pink, BorderThickness = new Thickness(0, 4, 0, 0), Child = grid, ClipToBounds = true,
                Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 0, Opacity = 0.7 }, Margin = new Thickness(16) };
            Win.Width += 32; Win.Height += 32;

            meter = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            meter.Tick += (s, e) => UpdateMeters();
            Select("Fontes");
            mix.Start();
            Apply(false);
        }

        // ---------- ações
        public bool IsOpen { get { return Win.IsVisible; } }
        public void Toggle() { if (Win.IsVisible) Hide(); else Show(); }
        public void Show()
        {
            Refresh();
            if (Win.Owner == null) { try { Win.Owner = ov.Window; } catch { } }   // janela "filha" fica sempre acima da letra
            Win.Show(); Win.Topmost = false; Win.Topmost = true; Win.Activate();
            Native.ForceForeground(new WindowInteropHelper(Win).Handle);
            meter.Start();
        }
        public void Hide() { meter.Stop(); Win.Hide(); }

        void Apply(bool fire)
        {
            var pr = FontPreset.Find(P.Preset);
            ov.Stage.Preset = pr.Id == "auto" ? null : pr;
            ov.Stage.CustomFont = string.IsNullOrEmpty(P.Fonte) ? null : P.Fonte;
            ov.Stage.SizeMul = P.Tamanho;
            ov.ApplyLook();
            mix.Enabled = P.MixOn; mix.GameVol = P.VolJogo; mix.MusicVol = P.VolMusica; mix.Duck = P.Abaixar; mix.DuckLevel = P.NivelAbaixar;
            WriteSom();
            ov.Stage.UseCover = P.CoresCapa; ov.Stage.World3D = P.Mundo3D; ov.Stage.WorldDist = P.Distancia3D;
            UpdatePreview();
            if (fire && Changed != null) Changed(this, EventArgs.Empty);
        }
        void Set(Action a) { if (loading) return; a(); Apply(true); Refresh(); }
        public void Refresh() { loading = true; try { foreach (var r in refreshers) r(); } finally { loading = false; } UpdatePreview(); }

        void ResetPage()
        {
            var d = new Prefs();
            Set(() =>
            {
                if (page == "Fontes") { P.Preset = d.Preset; P.Fonte = d.Fonte; }
                else if (page == "Letra") { P.Tamanho = d.Tamanho; P.Vibe = d.Vibe; P.Modo = d.Modo; P.LetraLerda = d.LetraLerda; P.Karaoke = d.Karaoke; }
                else if (page == "Volume") { P.MixOn = true; P.VolJogo = 1; P.VolMusica = 1; P.Abaixar = false; P.NivelAbaixar = d.NivelAbaixar; P.VolBGM = 1; P.VolVoz = 1; P.VolSE = 1; }
                else if (page == "Efeitos") { P.CamOn = d.CamOn; P.CamForca = d.CamForca; P.CoresCapa = d.CoresCapa; P.Apagao = d.Apagao; P.AvisoMusica = d.AvisoMusica; P.Mundo3D = d.Mundo3D; P.Distancia3D = d.Distancia3D; P.ResumoAuto = d.ResumoAuto; }
                else if (page == "Resumo") { P.ResumoAuto = d.ResumoAuto; }
            });
        }

        void UpdatePreview()
        {
            if (prevText == null) return;
            var pr = FontPreset.Find(P.Preset);
            string spec = !string.IsNullOrEmpty(P.Fonte) ? P.Fonte : pr.Font;
            string a = "a deusa levanta o copo ", b = "e sorri";
            if (pr.Upper) { a = a.ToUpper(); b = b.ToUpper(); }
            prevText.FontFamily = U.Fam(spec.Split('|')[0]); prevText.FontWeight = U.Weight(spec);
            prevText.FontStyle = pr.Italic ? FontStyles.Italic : FontStyles.Normal;
            prevText.FontSize = 34 * P.Tamanho;
            prevA.Text = a; prevB.Text = b;
            prevA.Foreground = pr.Rainbow ? (Brush)new LinearGradientBrush(new GradientStopCollection {
                    new GradientStop(Color.FromRgb(255, 80, 80), 0), new GradientStop(Color.FromRgb(255, 220, 60), 0.35),
                    new GradientStop(Color.FromRgb(80, 230, 120), 0.65), new GradientStop(Color.FromRgb(80, 170, 255), 1) }, 0)
                : new SolidColorBrush(pr.Hi);
            prevB.Foreground = new SolidColorBrush(pr.Base);
            prevText.Effect = pr.HasGlow ? new DropShadowEffect { Color = pr.Glow, ShadowDepth = 0, BlurRadius = 16, Opacity = 1 }
                                         : new DropShadowEffect { Color = Colors.Black, ShadowDepth = 2, BlurRadius = 6, Opacity = 1 };
            string fonte = !string.IsNullOrEmpty(P.Fonte) ? P.Fonte : (pr.Id == "auto" ? "muda com a vibe" : spec.Split('|')[0]);
            prevInfo.Text = "PRÉVIA  ·  " + pr.Name.ToUpper() + "  ·  fonte: " + fonte + "  ·  " + (int)Math.Round(P.Tamanho * 100) + "%";
        }

        // ---------- peças de interface
        Border Btn(string text, Action click, double w)
        {
            var b = new Border { Background = Card, CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 8, 14, 9), MinWidth = w, Cursor = Cursors.Hand,
                Child = new TextBlock { Text = text, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = White, HorizontalAlignment = HorizontalAlignment.Center } };
            Brush normal = null;
            b.MouseEnter += (s, e) => { normal = b.Background; if (b.Background != Pink) b.Background = CardHover; };
            b.MouseLeave += (s, e) => { if (normal != null && b.Background == CardHover) b.Background = normal; };
            b.MouseLeftButtonUp += (s, e) => click();
            return b;
        }

        static TextBlock H(string text) { return new TextBlock { Text = text, FontFamily = U.Fam("Impact"), FontSize = 16, Foreground = Pink, Margin = new Thickness(0, 14, 0, 8) }; }
        static TextBlock Note(string text) { return new TextBlock { Text = text, FontSize = 12.5, Foreground = Dim, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) }; }

        void AddPage(StackPanel side, Grid host, string name, string icon, FrameworkElement content)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = icon, Width = 28, FontSize = 17, Foreground = Pink, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = name, FontSize = 16, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var tab = new Border { Child = row, Padding = new Thickness(14, 10, 10, 10), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 4), Cursor = Cursors.Hand,
                                   BorderThickness = new Thickness(4, 0, 0, 0), BorderBrush = Brushes.Transparent, Background = Brushes.Transparent };
            tab.MouseLeftButtonUp += (s, e) => Select(name);
            tab.MouseEnter += (s, e) => { if (page != name) tab.Background = Card; };
            tab.MouseLeave += (s, e) => { if (page != name) tab.Background = Brushes.Transparent; };
            side.Children.Add(tab); tabs[name] = tab;
            content.Visibility = Visibility.Collapsed; host.Children.Add(content); pages[name] = content;
        }

        public void Select(string name)
        {
            if (!pages.ContainsKey(name)) return;
            page = name;
            foreach (var kv in tabs)
            {
                bool on = kv.Key == name;
                kv.Value.Background = on ? CardHover : Brushes.Transparent;
                kv.Value.BorderBrush = on ? Pink : Brushes.Transparent;
                pages[kv.Key].Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        // botões de escolha única (chips)
        WrapPanel Chips(string[] labels, string[] values, Func<string> get, Action<string> set)
        {
            var wp = new WrapPanel();
            var list = new List<Border>();
            for (int i = 0; i < labels.Length; i++)
            {
                string v = values[i];
                var b = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 6, 14, 7), Margin = new Thickness(0, 0, 8, 8), Cursor = Cursors.Hand,
                    BorderThickness = new Thickness(2), Child = new TextBlock { Text = labels[i], FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = White }, Tag = v };
                b.MouseLeftButtonUp += (s, e) => Set(() => set(v));
                wp.Children.Add(b); list.Add(b);
            }
            refreshers.Add(() =>
            {
                string cur = get();
                foreach (var b in list) { bool on = (string)b.Tag == cur; b.Background = on ? Pink : Card; b.BorderBrush = on ? Pink : Line; }
            });
            return wp;
        }

        Grid SliderRow(string label, double min, double max, Func<double> get, Action<double> set, Func<double, string> fmt)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            var l = new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            var sl = new Slider { Minimum = min, Maximum = max, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true, Foreground = Pink };
            var v = new TextBlock { FontSize = 14, Foreground = Pink, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            sl.ValueChanged += (s, e) => { v.Text = fmt(sl.Value); Set(() => set(sl.Value)); };
            refreshers.Add(() => { sl.Value = get(); v.Text = fmt(sl.Value); });
            Grid.SetColumn(sl, 1); Grid.SetColumn(v, 2);
            g.Children.Add(l); g.Children.Add(sl); g.Children.Add(v);
            return g;
        }

        // chave de liga/desliga (igual interruptor de luz) no lugar da caixinha de marcar.
        // Clica em qualquer lugar da linha: a bolinha desliza e o trilho fica rosa (ligado) ou cinza (desligado).
        static readonly Color SwOn = Color.FromRgb(255, 45, 111), SwOff = Color.FromRgb(74, 62, 78);
        FrameworkElement Check(string text, Func<bool> get, Action<bool> set)
        {
            var row = new Grid { Margin = new Thickness(0, 6, 0, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var lbl = new TextBlock { Text = text, FontSize = 14, Foreground = White, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            var state = new TextBlock { FontSize = 11, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Width = 70, TextAlignment = TextAlignment.Right };
            var trackBrush = new SolidColorBrush(SwOff);
            var track = new Border { Width = 52, Height = 28, CornerRadius = new CornerRadius(14), Background = trackBrush, VerticalAlignment = VerticalAlignment.Center };
            var knobT = new TranslateTransform(3, 0);
            track.Child = new Ellipse { Width = 22, Height = 22, Fill = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                                        RenderTransform = knobT, Effect = new DropShadowEffect { ShadowDepth = 1, BlurRadius = 5, Opacity = 0.45 } };
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(state); right.Children.Add(track);
            Grid.SetColumn(right, 1);
            row.Children.Add(lbl); row.Children.Add(right);
            bool on = false; int shown = -1;
            Action<bool> show = anim =>
            {
                if (shown == (on ? 1 : 0)) return;
                shown = on ? 1 : 0;
                state.Text = on ? "LIGADO" : "DESLIGADO";
                state.Foreground = on ? (Brush)Pink : Dim;
                double x = on ? 27 : 3; var c = on ? SwOn : SwOff;
                if (anim)
                {
                    var ease = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
                    knobT.BeginAnimation(TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(x, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
                    trackBrush.BeginAnimation(SolidColorBrush.ColorProperty, new System.Windows.Media.Animation.ColorAnimation(c, TimeSpan.FromMilliseconds(160)));
                }
                else
                {
                    knobT.BeginAnimation(TranslateTransform.XProperty, null); knobT.X = x;
                    trackBrush.BeginAnimation(SolidColorBrush.ColorProperty, null); trackBrush.Color = c;
                }
            };
            row.MouseLeftButtonUp += (s, e) => { on = !on; show(true); Set(() => set(on)); };
            refreshers.Add(() => { on = get(); show(false); });
            return row;
        }

        static ScrollViewer Scroll(UIElement c) { return new ScrollViewer { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 8, 0) }; }

        // ---------- aba FONTES
        FrameworkElement BuildFonts()
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Escolha o visual da letra", FontSize = 22, FontWeight = FontWeights.Bold });
            sp.Children.Add(Note("Cada botão já mostra o estilo. A letra na tela muda na hora (o movimento continua seguindo a vibe da música)."));
            sp.Children.Add(H("ESTILOS PRONTOS"));
            var wp = new WrapPanel();
            foreach (var pr in FontPreset.All)
            {
                var p = pr;
                var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                var name = new TextBlock
                {
                    Text = p.Name, FontFamily = U.Fam(p.Font.Split('|')[0]), FontWeight = U.Weight(p.Font), FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center,
                    FontStyle = p.Italic ? FontStyles.Italic : FontStyles.Normal,
                    Foreground = p.Rainbow ? (Brush)new LinearGradientBrush(new GradientStopCollection {
                        new GradientStop(Color.FromRgb(255, 80, 80), 0), new GradientStop(Color.FromRgb(255, 220, 60), 0.35),
                        new GradientStop(Color.FromRgb(80, 230, 120), 0.65), new GradientStop(Color.FromRgb(80, 170, 255), 1) }, 0) : new SolidColorBrush(p.Hi),
                    Effect = p.HasGlow ? new DropShadowEffect { Color = p.Glow, ShadowDepth = 0, BlurRadius = 14, Opacity = 1 } : null
                };
                stack.Children.Add(name);
                stack.Children.Add(new TextBlock { Text = p.Desc, FontSize = 11, Foreground = Dim, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
                var card = new Border { Width = 196, Height = 74, Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(10), Background = Card,
                    BorderThickness = new Thickness(2), BorderBrush = Line, Child = stack, Cursor = Cursors.Hand };
                card.MouseEnter += (s, e) => { if (P.Preset != p.Id) card.Background = CardHover; };
                card.MouseLeave += (s, e) => { if (P.Preset != p.Id) card.Background = Card; };
                card.MouseLeftButtonUp += (s, e) => Set(() => { P.Preset = p.Id; P.Fonte = ""; });
                cards[p.Id] = card; wp.Children.Add(card);
            }
            refreshers.Add(() =>
            {
                foreach (var kv in cards)
                {
                    bool on = kv.Key == P.Preset;
                    kv.Value.BorderBrush = on ? Pink : Line; kv.Value.Background = on ? CardHover : Card;
                }
            });
            sp.Children.Add(wp);

            sp.Children.Add(H("OU QUALQUER FONTE DO SEU PC"));
            sp.Children.Add(Note("Ela vale por cima do estilo escolhido (as cores e o brilho continuam do estilo)."));
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var clear = Btn("Usar a fonte do estilo", () => Set(() => P.Fonte = ""), 0);
            DockPanel.SetDock(clear, Dock.Right); clear.Margin = new Thickness(10, 0, 0, 0);
            row.Children.Add(clear);
            search = new TextBox { FontSize = 15, Padding = new Thickness(10, 6, 10, 6), Background = Card, Foreground = White, CaretBrush = White, BorderBrush = Line, BorderThickness = new Thickness(1) };
            var ph = new TextBlock { Text = "procurar fonte...", Foreground = Dim, FontSize = 15, Margin = new Thickness(13, 7, 0, 0), IsHitTestVisible = false };
            var sg = new Grid(); sg.Children.Add(search); sg.Children.Add(ph);
            row.Children.Add(sg);
            sp.Children.Add(row);

            allFonts = new List<string>();
            foreach (var f in Fonts.SystemFontFamilies) allFonts.Add(f.Source);
            foreach (var n in U.PrivateNames()) allFonts.Add(n);
            allFonts.Sort(StringComparer.OrdinalIgnoreCase);
            fontList = new ListBox { Height = 230, Background = Card, Foreground = White, BorderThickness = new Thickness(0), ItemsSource = allFonts };
            VirtualizingStackPanel.SetIsVirtualizing(fontList, true);
            ScrollViewer.SetCanContentScroll(fontList, true);
            var tf = new FrameworkElementFactory(typeof(TextBlock));
            tf.SetBinding(TextBlock.TextProperty, new Binding());
            tf.SetBinding(TextBlock.FontFamilyProperty, new Binding());
            tf.SetValue(TextBlock.FontSizeProperty, 20.0);
            tf.SetValue(TextBlock.MarginProperty, new Thickness(6, 2, 6, 2));
            fontList.ItemTemplate = new DataTemplate { VisualTree = tf };
            var view = CollectionViewSource.GetDefaultView(allFonts);
            search.TextChanged += (s, e) =>
            {
                string q = search.Text.Trim();
                ph.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                view.Filter = q.Length == 0 ? null : new Predicate<object>(o => ((string)o).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
            };
            fontList.SelectionChanged += (s, e) => { if (fontList.SelectedItem != null) Set(() => P.Fonte = (string)fontList.SelectedItem); };
            refreshers.Add(() => { if (string.IsNullOrEmpty(P.Fonte)) fontList.SelectedItem = null; else if ((string)fontList.SelectedItem != P.Fonte) fontList.SelectedItem = P.Fonte; });
            sp.Children.Add(fontList);
            return Scroll(sp);
        }

        // ---------- aba LETRA
        FrameworkElement BuildLetra()
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Como a letra aparece", FontSize = 22, FontWeight = FontWeights.Bold });
            sp.Children.Add(H("TAMANHO"));
            sp.Children.Add(SliderRow("Tamanho da letra", 0.6, 1.6, () => P.Tamanho, v => P.Tamanho = Math.Round(v, 2), v => (int)Math.Round(v * 100) + "%"));

            sp.Children.Add(H("VIBE  ·  como a letra dança"));
            sp.Children.Add(Chips(new[] { "Automática", "Calma", "Dançante", "Pesada", "Agitada" }, new[] { "Auto", "Calma", "Dancante", "Pesada", "Agitada" },
                () => P.Vibe, v => P.Vibe = v));
            sp.Children.Add(Note("Automática: o mod escuta a música e escolhe sozinho. Calma = flutua devagar · Dançante = pula no tempo · Pesada = batidão, cai com impacto e treme no grave · Agitada = rápida, desliza e vibra."));

            sp.Children.Add(H("MODO KARAOKÊ"));
            sp.Children.Add(Check("Modo karaokê: letra embaixo, pintando no ritmo, pra cantar junto", () => P.Karaoke, v => P.Karaoke = v));
            sp.Children.Add(Note("A linha que está sendo cantada fica grande e vai se pintando com a cor da fonte escolhida; a próxima aparece logo abaixo e, antes de a voz voltar, três bolinhas contam o tempo. A letra não embaralha, mesmo bêbada (só balança um pouco). Ctrl+Alt+K liga e desliga a qualquer hora."));

            sp.Children.Add(H("POSIÇÃO NA TELA"));
            sp.Children.Add(Note("\"Viva\" sorteia um jeito diferente a cada pedaço da música, conforme a vibe. Os outros deixam a letra sempre do mesmo jeito."));
            sp.Children.Add(Chips(new[] { "Viva (segue a vibe)", "Arco na cabeça", "Esquerda", "Direita", "Embaixo", "Espalhada",
                                          "Onda", "Escada", "Pilha", "Adesivos", "Manchete" },
                new[] { "Vivo", "Arco", "Esquerda", "Direita", "Baixo", "Espalhado", "Onda", "Escada", "Pilha", "Adesivos", "Manchete" }, () => P.Modo, v => P.Modo = v));
            sp.Children.Add(Note("Para encaixar o arco em volta da cabeça da personagem: Ctrl+Alt+C, depois I J K L movem, U O mudam o tamanho, C salva."));

            sp.Children.Add(H("SINCRONIA"));
            sp.Children.Add(Note("Letra adiantada ou atrasada? Ctrl+Alt+vírgula atrasa e Ctrl+Alt+ponto adianta (0,25 s por toque). O ajuste fica guardado só pra aquela música."));
            sp.Children.Add(Check("Letra lerda: bêbada, a letra atrasa um pouquinho de propósito", () => P.LetraLerda, v => P.LetraLerda = v));
            return Scroll(sp);
        }

        // ---------- aba VOLUME
        Grid AppRow(string label, out Rectangle bar, out TextBlock info, Func<double> get, Action<double> set)
        {
            var g = new Grid { Margin = new Thickness(0, 6, 0, 10) };
            g.RowDefinitions.Add(new RowDefinition()); g.RowDefinitions.Add(new RowDefinition());
            var top = SliderRow(label, 0, 1, get, v => { P.MixOn = true; set(Math.Round(v, 2)); }, v => (int)Math.Round(v * 100) + "%");
            g.Children.Add(top);
            var low = new Grid { Margin = new Thickness(130, 2, 70, 0) };
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var track = new Grid { Height = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            track.Children.Add(new Rectangle { Fill = Line, RadiusX = 3, RadiusY = 3 });
            bar = new Rectangle { Fill = new SolidColorBrush(Color.FromRgb(80, 230, 120)), RadiusX = 3, RadiusY = 3, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            track.Children.Add(bar);
            info = new TextBlock { FontSize = 12, Foreground = Dim };
            Grid.SetColumn(info, 1);
            low.Children.Add(track); low.Children.Add(info);
            Grid.SetRow(low, 1); g.Children.Add(low);
            return g;
        }

        FrameworkElement BuildVolume()
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Jogo x sua música", FontSize = 22, FontWeight = FontWeights.Bold });
            sp.Children.Add(Note("Deixe a trilha do jogo e a sua playlist (Spotify, YouTube Music no navegador...) na altura certa, sem sair do jogo."));
            sp.Children.Add(Check("Deixar o mod controlar o volume do jogo e da música", () => P.MixOn, v => P.MixOn = v));

            sp.Children.Add(H("PRIORIDADE RÁPIDA"));
            sp.Children.Add(Chips(new[] { "Jogo na frente", "Equilibrado", "Minha música na frente", "Só minha música" }, new[] { "jogo", "eq", "musica", "so" },
                () =>
                {
                    if (!P.MixOn) return "";
                    if (Near(P.VolJogo, 1) && Near(P.VolMusica, 0.45)) return "jogo";
                    if (Near(P.VolJogo, 0.75) && Near(P.VolMusica, 0.75)) return "eq";
                    if (Near(P.VolJogo, 0.3) && Near(P.VolMusica, 1)) return "musica";
                    if (Near(P.VolJogo, 0) && Near(P.VolMusica, 1)) return "so";
                    return "";
                },
                v =>
                {
                    P.MixOn = true;
                    if (v == "jogo") { P.VolJogo = 1; P.VolMusica = 0.45; }
                    else if (v == "eq") { P.VolJogo = 0.75; P.VolMusica = 0.75; }
                    else if (v == "musica") { P.VolJogo = 0.3; P.VolMusica = 1; }
                    else { P.VolJogo = 0; P.VolMusica = 1; }
                }));

            sp.Children.Add(H("AJUSTE FINO"));
            sp.Children.Add(AppRow("Jogo", out gameBar, out gameInfo, () => P.VolJogo, v => P.VolJogo = v));
            sp.Children.Add(AppRow("Sua música", out musicBar, out musicInfo, () => P.VolMusica, v => P.VolMusica = v));

            sp.Children.Add(H("DENTRO DO JOGO (CADA SOM SEPARADO)"));
            sp.Children.Add(Note("Aqui o mod mexe direto nos canais de som do jogo: dá pra baixar a trilha do jogo sem baixar a voz da personagem. Com a música do jogo mais baixa, a sua playlist manda no ritmo das letras."));
            sp.Children.Add(SliderRow("Música do jogo", 0, 1, () => P.VolBGM, v => P.VolBGM = Math.Round(v, 2), v => (int)Math.Round(v * 100) + "%"));
            sp.Children.Add(SliderRow("Voz da personagem", 0, 1, () => P.VolVoz, v => P.VolVoz = Math.Round(v, 2), v => (int)Math.Round(v * 100) + "%"));
            sp.Children.Add(SliderRow("Efeitos do jogo", 0, 1, () => P.VolSE, v => P.VolSE = Math.Round(v, 2), v => (int)Math.Round(v * 100) + "%"));
            sp.Children.Add(Chips(new[] { "Tudo normal", "Sem música do jogo", "Só a voz dela" }, new[] { "normal", "semmusica", "sovoz" },
                () => Near(P.VolBGM, 1) && Near(P.VolVoz, 1) && Near(P.VolSE, 1) ? "normal" : Near(P.VolBGM, 0) && Near(P.VolVoz, 1) && Near(P.VolSE, 1) ? "semmusica" : Near(P.VolBGM, 0) && Near(P.VolVoz, 1) && Near(P.VolSE, 0) ? "sovoz" : "",
                v => { if (v == "normal") { P.VolBGM = 1; P.VolVoz = 1; P.VolSE = 1; } else if (v == "semmusica") { P.VolBGM = 0; P.VolVoz = 1; P.VolSE = 1; } else { P.VolBGM = 0; P.VolVoz = 1; P.VolSE = 0; } }));
            somInfo = new TextBlock { FontSize = 12.5, Foreground = Pink, Margin = new Thickness(0, 2, 0, 6), TextWrapping = TextWrapping.Wrap };
            sp.Children.Add(somInfo);

            sp.Children.Add(H("AUTOMÁTICO"));
            sp.Children.Add(Check("Abaixar o jogo sozinho enquanto a minha música estiver tocando (volta quando ela pausa)", () => P.Abaixar, v => { P.Abaixar = v; if (v) P.MixOn = true; }));
            sp.Children.Add(SliderRow("Jogo abaixa para", 0, 1, () => P.NivelAbaixar, v => P.NivelAbaixar = Math.Round(v, 2), v => (int)Math.Round(v * 100) + "%"));
            duckInfo = new TextBlock { FontSize = 12.5, Foreground = Pink, Margin = new Thickness(0, 2, 0, 6) };
            sp.Children.Add(duckInfo);
            sp.Children.Add(Note("O \"Jogo\" lá de cima e o automático funcionam como o Mixer de Volume do Windows: mexem no jogo inteiro. Para baixar só a trilha ou só a voz, use os controles de \"Dentro do jogo\". Desligar a caixinha lá em cima devolve o controle para o Windows."));
            return Scroll(sp);
        }

        static bool Near(double a, double b) { return Math.Abs(a - b) < 0.011; }

        // volume de cada canal de som do jogo -> mod do UE4SS (%TEMP%\LyricShot_volume.txt: seq;musica;voz;efeitos)
        public static readonly string SomFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LyricShot_volume.txt");
        public static readonly string SomStatusFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LyricShot_som.txt");
        TextBlock somInfo; string somUltimo;
        void WriteSom()
        {
            string s = string.Format(CultureInfo.InvariantCulture, "{0:0.##};{1:0.##};{2:0.##}", P.VolBGM, P.VolVoz, P.VolSE);
            if (s == somUltimo) return;
            somUltimo = s;
            try { System.IO.File.WriteAllText(SomFile, DateTime.Now.Ticks + ";" + s + "\n"); } catch { }
        }

        // ---------- aba EFEITOS
        TextBlock world3dInfo; StackPanel swatches; TextBlock coverInfo;
        FrameworkElement BuildEfeitos()
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Efeitos", FontSize = 22, FontWeight = FontWeights.Bold });

            sp.Children.Add(H("LETRA NO MUNDO 3D"));
            sp.Children.Add(Check("A letra fica presa no cenário (virando a câmera, ela fica pra trás)", () => P.Mundo3D, v => P.Mundo3D = v));
            sp.Children.Add(SliderRow("Distância", 150, 700, () => P.Distancia3D, v => P.Distancia3D = Math.Round(v), v => (v / 100).ToString("0.0") + " m"));
            sp.Children.Add(Note("Igual ao mod de letras do Minecraft: cada linha nasce no ar, na frente de onde a câmera está olhando, e fica parada ali no mundo. Vire a câmera e ela sai da tela; chegue perto e ela cresce. Só funciona com o jogo aberto (precisa do mod LyricShot)."));
            world3dInfo = new TextBlock { FontSize = 12.5, Foreground = Pink, Margin = new Thickness(0, 0, 0, 4) };
            sp.Children.Add(world3dInfo);

            sp.Children.Add(H("CORES DA CAPA DO ÁLBUM"));
            sp.Children.Add(Check("A letra pega as cores da capa da música que está tocando", () => P.CoresCapa, v => P.CoresCapa = v));
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            swatches = new StackPanel { Orientation = Orientation.Horizontal };
            coverInfo = new TextBlock { FontSize = 12.5, Foreground = Dim, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            row.Children.Add(swatches); row.Children.Add(coverInfo);
            sp.Children.Add(row);
            sp.Children.Add(Note("Vale para o estilo de fonte \"Automática\". Os estilos prontos (Neon, Retrô...) mantêm as cores deles."));

            sp.Children.Add(H("AVISO DE MÚSICA NOVA"));
            sp.Children.Add(Check("Mostrar a música nova no canto superior direito", () => P.AvisoMusica, v => P.AvisoMusica = v));
            sp.Children.Add(Note("Quando a música troca, um cartãozinho com o nome e o artista desliza no canto da tela por alguns segundos."));

            sp.Children.Add(H("APAGÃO (TELA PISCANDO PRETO)"));
            sp.Children.Add(Check("Apagão: a tela pisca preto quando estiver muito bêbada ou vomitar", () => P.Apagao, v => P.Apagao = v));
            sp.Children.Add(Note("No nível PUKEY a tela escurece de repente por um instante e a letra some por alguns segundos, como se tivesse perdido o fio da meada. Também acontece quando ela vomita."));
            var test = Btn("Testar apagão agora", () => { Hide(); ov.Apagao(); }, 0);
            test.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(test);

            return Scroll(sp);
        }

        // ---------- aba RESUMO
        TextBlock resumoStats, resumoTop, resumoMsg;
        FrameworkElement BuildResumo()
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Resumo da noitada", FontSize = 22, FontWeight = FontWeights.Bold });
            sp.Children.Add(Note("Quando o jogo fecha, o mod monta um cartão com seus números da noite, pronto pra postar. Fica salvo em Imagens \\ Lyric Shot."));
            sp.Children.Add(Check("Gerar e salvar a imagem do resumo quando o jogo fechar", () => P.ResumoAuto, v => P.ResumoAuto = v));
            sp.Children.Add(Note("Desligado, nenhuma imagem é criada nem salva no seu PC (os números continuam aparecendo aqui embaixo)."));
            sp.Children.Add(H("ATÉ AGORA"));
            resumoStats = new TextBlock { FontSize = 15, LineHeight = 24, Foreground = White };
            sp.Children.Add(resumoStats);
            sp.Children.Add(H("A TRILHA DO PORRE"));
            resumoTop = new TextBlock { FontSize = 14, LineHeight = 22, Foreground = White, TextWrapping = TextWrapping.Wrap };
            sp.Children.Add(resumoTop);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var gen = Btn("Gerar cartão agora", () =>
            {
                try { string p = ov.Sessao.SalvarCartao(); resumoMsg.Text = "salvo: " + p; Process.Start(p); }
                catch (Exception ex) { resumoMsg.Text = "erro: " + ex.Message; }
            }, 0);
            gen.Background = Pink;
            btns.Children.Add(gen);
            var open = Btn("Abrir pasta", () => { System.IO.Directory.CreateDirectory(Sessao.Pasta); Process.Start(Sessao.Pasta); }, 0);
            open.Margin = new Thickness(10, 0, 0, 0);
            btns.Children.Add(open);
            sp.Children.Add(btns);
            resumoMsg = new TextBlock { FontSize = 12.5, Foreground = Dim, Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
            sp.Children.Add(resumoMsg);
            return Scroll(sp);
        }

        void UpdateExtras()
        {
            if (somInfo != null)
            {
                string ss = ""; try { if (System.IO.File.Exists(SomStatusFile) && (DateTime.Now - System.IO.File.GetLastWriteTime(SomStatusFile)).TotalSeconds < 30) ss = System.IO.File.ReadAllText(SomStatusFile).Trim(); } catch { }
                somInfo.Text = ss.Length > 0 ? "som do jogo: " + ss : "som do jogo: esperando o jogo abrir (precisa do mod LyricShot)";
            }
            if (world3dInfo != null)
            {
                var c3 = ov.Cam3;
                world3dInfo.Text = !P.Mundo3D ? "" : ov.Stage.WorldLive(ov.Now)
                    ? string.Format(CultureInfo.InvariantCulture, "ligado · câmera olhando pra {0:0}° · FOV {1:0}°{2}", c3.Yaw, c3.Fov, c3.Ortho ? " (2D)" : "")
                    : "esperando a câmera do jogo (abra o jogo; fora dele a letra fica no lugar de sempre)";
            }
            var cp = ov.Stage.CoverPal;
            if (swatches.Tag != cp)
            {
                swatches.Tag = cp; swatches.Children.Clear();
                if (cp != null) foreach (var c in cp) swatches.Children.Add(new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(0, 0, 6, 0), Background = new SolidColorBrush(c), BorderBrush = Line, BorderThickness = new Thickness(1) });
            }
            coverInfo.Text = cp != null ? "cores da música atual" : "(sem capa colorida na música atual)";

            var s = ov.Sessao;
            resumoStats.Text = string.Format("{0} de rolê  ·  {1} shots  ·  pico {2}% ({3})\n{4} no nível PUKEY  ·  {5} vômitos  ·  {6} apagões{7}",
                Sessao.Duracao(s.Segundos), s.Shots, (int)Math.Round(s.Pico * 100), Sessao.Nivel(s.Pico), Sessao.Tempo(s.SegPukey), s.Vomitos, s.Apagoes,
                s.VibeDaNoite().Length > 0 ? "\nvibe da noite: " + s.VibeDaNoite() : "");
            var top = s.Top(5);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < top.Count; i++) sb.AppendLine((i + 1) + ".  " + top[i].Titulo + " — " + top[i].Artista + "   (" + top[i].Shots + " shots, " + Sessao.Tempo(top[i].Segundos) + ")");
            resumoTop.Text = top.Count > 0 ? sb.ToString().TrimEnd() : "nenhuma música ainda";
        }

        void UpdateMeters()
        {
            try { UpdateExtras(); } catch { }
            if (gameBar == null) return;
            double w1 = ((FrameworkElement)gameBar.Parent).ActualWidth, w2 = ((FrameworkElement)musicBar.Parent).ActualWidth;
            gameBar.Width = Math.Max(0, w1 * U.Clamp(Math.Sqrt(mix.GamePeak)));
            musicBar.Width = Math.Max(0, w2 * U.Clamp(Math.Sqrt(mix.MusicPeak)));
            gameInfo.Text = mix.GameFound ? "PUKEY GODDESS  ·  " + (mix.GamePeak > 0.01 ? "tocando" : "em silêncio") + (mix.GameNow >= 0 ? "  ·  Windows: " + (int)Math.Round(mix.GameNow * 100) + "%" : "")
                                          : "jogo não está tocando som agora";
            musicInfo.Text = mix.MusicApps.Length > 0 ? mix.MusicApps + "  ·  " + (mix.MusicPeak > 0.01 ? "tocando" : "pausado") : "nenhum player de música aberto";
            duckInfo.Text = !P.Abaixar ? "" : (mix.Ducking ? "▼ jogo abaixado agora porque sua música está tocando" : "aguardando sua música tocar...");
            if (mix.Error.Length > 0) musicInfo.Text += "  (erro: " + mix.Error + ")";
        }

        // ---------- aba ATALHOS
        FrameworkElement BuildAtalhos()
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Atalhos", FontSize = 22, FontWeight = FontWeights.Bold });
            sp.Children.Add(Note("Todos os atalhos são Ctrl + Alt + a letra: segure Ctrl e Alt juntos e aperte a letra. Funcionam com o jogo em foco. Só o F8 é sozinho (dentro do jogo)."));
            // "" na tecla = atalho sozinho (sem Ctrl+Alt)
            string[,] k = {
                { "A", "abre / fecha este painel" }, { "F8", "abre / fecha este painel (só dentro do jogo, sem Ctrl+Alt)" }, { "P", "também abre / fecha o painel" },
                { "H", "esconde / mostra a letra" }, { "K", "modo karaokê (liga / desliga)" }, { "M", "troca a posição da letra" }, { "V", "troca a vibe" }, { ",", "letra mais cedo (sincronia -0,25 s)" }, { ".", "letra mais tarde (sincronia +0,25 s)" },
                { "C", "calibrar o arco (depois I J K L movem, U O tamanho, C salva)" }, { "B", "conta um shot (sem o jogo)" }, { "N", "menos bebedeira" }, { "0", "ficar sóbrio" }, { "Q", "desligar o mod" } };
            for (int i = 0; i < k.GetLength(0); i++)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
                var combo = new StackPanel { Orientation = Orientation.Horizontal, Width = 200, VerticalAlignment = VerticalAlignment.Center };
                if (k[i, 0] != "F8")
                {
                    combo.Children.Add(KeyCap("Ctrl", false)); combo.Children.Add(Plus());
                    combo.Children.Add(KeyCap("Alt", false)); combo.Children.Add(Plus());
                }
                combo.Children.Add(KeyCap(k[i, 0], true));
                row.Children.Add(combo);
                row.Children.Add(new TextBlock { Text = k[i, 1], FontSize = 15, VerticalAlignment = VerticalAlignment.Center });
                sp.Children.Add(row);
            }
            return Scroll(sp);
        }

        Border KeyCap(string txt, bool main)
        {
            return new Border {
                Background = main ? (Brush)White : new SolidColorBrush(Color.FromRgb(58, 44, 56)),
                BorderBrush = main ? new SolidColorBrush(Color.FromRgb(190, 20, 75)) : new SolidColorBrush(Color.FromRgb(24, 16, 22)),
                BorderThickness = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(6), MinWidth = main ? 40 : 0,
                Padding = new Thickness(8, 1, 8, 1),
                Child = new TextBlock { Text = txt, FontFamily = U.Fam("Impact"), FontSize = main ? 18 : 15,
                    Foreground = main ? new SolidColorBrush(Color.FromRgb(20, 10, 18)) : (Brush)White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        }
        TextBlock Plus() { return new TextBlock { Text = "+", FontSize = 16, Foreground = Dim, Margin = new Thickness(6, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }; }
    }
}
