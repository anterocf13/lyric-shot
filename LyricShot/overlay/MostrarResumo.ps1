# Mostra o cartão "Resumo da noitada" numa janelinha na frente de tudo (abre sozinho quando o jogo fecha).
param([Parameter(Mandatory = $true)][string]$Imagem, [int]$Fechar = 60, [string]$Idioma = 'pt')
$en = $Idioma -eq 'en'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
Add-Type -Namespace LBR -Name W -MemberDefinition @'
[DllImport("shell32.dll")] public static extern int SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string id);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr p);
[DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
[DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool f);
public static void Front(IntPtr h) {
    uint fg = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero), me = GetCurrentThreadId();
    AttachThreadInput(me, fg, true); SetForegroundWindow(h); AttachThreadInput(me, fg, false);
}
'@
if (-not (Test-Path $Imagem)) { exit }
# a barra de tarefas mostra "Lyric Shot" com o ícone do mod, e não o PowerShell
$null = [LBR.W]::SetCurrentProcessExplicitAppUserModelID('LyricShot.Mod')
$pink = [Windows.Media.SolidColorBrush][Windows.Media.Color]::FromRgb(255, 45, 111)
$bmp = New-Object Windows.Media.Imaging.BitmapImage
$bmp.BeginInit(); $bmp.CacheOption = 'OnLoad'; $bmp.UriSource = [uri]$Imagem; $bmp.EndInit()

$h = [math]::Min(820, [Windows.SystemParameters]::WorkArea.Height - 60)
$win = New-Object Windows.Window -Property @{
    Title = $(if ($en) { 'Lyric Shot · Night recap' } else { 'Lyric Shot · Resumo da noitada' }); WindowStyle = 'None'; ResizeMode = 'NoResize'; AllowsTransparency = $true
    Background = [Windows.Media.Brushes]::Transparent; Topmost = $true; ShowInTaskbar = $true; SizeToContent = 'WidthAndHeight'
    WindowStartupLocation = 'CenterScreen'
}
$ico = Join-Path $PSScriptRoot 'icone.png'
if (Test-Path $ico) { try { $win.Icon = [Windows.Media.Imaging.BitmapFrame]::Create([uri]$ico) } catch {} }
$card = New-Object Windows.Controls.Border -Property @{
    Background = [Windows.Media.SolidColorBrush][Windows.Media.Color]::FromRgb(20, 12, 22); CornerRadius = 14; Padding = 14
    BorderBrush = $pink; BorderThickness = 2
}
$sp = New-Object Windows.Controls.StackPanel
$top = New-Object Windows.Controls.DockPanel -Property @{ Margin = '2,0,2,10'; LastChildFill = $true }
$x = New-Object Windows.Controls.Button -Property @{ Content = '✕'; Width = 34; Height = 30; Foreground = [Windows.Media.Brushes]::White
    Background = [Windows.Media.Brushes]::Transparent; BorderThickness = 0; FontSize = 16; Cursor = 'Hand' }
[Windows.Controls.DockPanel]::SetDock($x, 'Right'); $null = $top.Children.Add($x)
$null = $top.Children.Add((New-Object Windows.Controls.TextBlock -Property @{ Text = $(if ($en) { 'Here''s how your night went! Saved in Pictures \ Lyric Shot' } else { 'Sua noitada ficou assim! Salvo em Imagens \ Lyric Shot' })
    Foreground = [Windows.Media.Brushes]::White; FontSize = 15; FontWeight = 'SemiBold'; VerticalAlignment = 'Center' }))
$null = $sp.Children.Add($top)
$null = $sp.Children.Add((New-Object Windows.Controls.Image -Property @{ Source = $bmp; Height = $h - 110; Stretch = 'Uniform' }))
$btns = New-Object Windows.Controls.StackPanel -Property @{ Orientation = 'Horizontal'; HorizontalAlignment = 'Right'; Margin = '0,12,0,0' }
function New-Btn($txt, $bg) { New-Object Windows.Controls.Button -Property @{ Content = $txt; Padding = '16,7,16,7'; Margin = '8,0,0,0'; FontSize = 14
    FontWeight = 'SemiBold'; Foreground = [Windows.Media.Brushes]::White; Background = $bg; BorderThickness = 0; Cursor = 'Hand' } }
$pasta = New-Btn $(if ($en) { 'Open folder' } else { 'Abrir pasta' }) ([Windows.Media.SolidColorBrush][Windows.Media.Color]::FromRgb(60, 44, 62))
$abrir = New-Btn $(if ($en) { 'Open image' } else { 'Abrir imagem' }) ([Windows.Media.SolidColorBrush][Windows.Media.Color]::FromRgb(60, 44, 62))
$ok = New-Btn $(if ($en) { 'Close' } else { 'Fechar' }) $pink
$null = $btns.Children.Add($pasta); $null = $btns.Children.Add($abrir); $null = $btns.Children.Add($ok)
$null = $sp.Children.Add($btns)
$card.Child = $sp; $win.Content = $card

$x.add_Click({ $win.Close() }); $ok.add_Click({ $win.Close() })
$pasta.add_Click({ Start-Process explorer.exe "/select,`"$Imagem`"" ; $win.Close() })
$abrir.add_Click({ Start-Process $Imagem; $win.Close() })
$win.add_MouseLeftButtonDown({ try { $win.DragMove() } catch {} })
$win.add_KeyDown({ if ($_.Key -eq 'Escape') { $win.Close() } })
$win.add_ContentRendered({
    [LBR.W]::Front((New-Object Windows.Interop.WindowInteropHelper($win)).Handle); $win.Activate()
    # o jogo/Steam às vezes roubam o foco ao fechar: chama de novo um pouco depois
    $t2 = New-Object Windows.Threading.DispatcherTimer; $t2.Interval = [TimeSpan]::FromSeconds(1.5)
    $t2.add_Tick({ $t2.Stop(); [LBR.W]::Front((New-Object Windows.Interop.WindowInteropHelper($win)).Handle); $win.Activate() }); $t2.Start()
})
if ($Fechar -gt 0) {
    $tf = New-Object Windows.Threading.DispatcherTimer; $tf.Interval = [TimeSpan]::FromSeconds($Fechar)
    $tf.add_Tick({ $tf.Stop(); $win.Close() }); $tf.Start()
}
$null = $win.ShowDialog()
