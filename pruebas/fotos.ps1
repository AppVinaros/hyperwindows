# Recorre el tutorial y los ajustes y guarda una imagen de cada pantalla, sin tocar las ventanas del usuario.
param([string]$Exe, [string]$Destino)
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Drawing; using System.Runtime.InteropServices;
public static class F {
 [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Ri,B; }
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r);
 [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr d, uint f);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowW(string c, string t);
 [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, int m, IntPtr w, IntPtr l);
 public static IntPtr Busca(string t) { return FindWindowW(null, t); }
 public static void Recado(int m) { PostMessageW(Busca("HyperWindows.Atajos"), m, IntPtr.Zero, IntPtr.Zero); }
 public static void Foto(IntPtr h, string f) { SetProcessDPIAware(); R r; GetWindowRect(h, out r); using (var b = new Bitmap(r.Ri-r.L, r.B-r.T)) { using (var g = Graphics.FromImage(b)) { var d = g.GetHdc(); PrintWindow(h, d, 2); g.ReleaseHdc(d); } b.Save(f); } }
}
'@
$AE = [Windows.Automation.AutomationElement]
$T = [Windows.Automation.ControlType]
function Uno($raiz, $nombre, $tipo) {
  $a = New-Object Windows.Automation.PropertyCondition($AE::NameProperty, $nombre)
  $b = New-Object Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $tipo)
  $raiz.FindFirst('Descendants', (New-Object Windows.Automation.AndCondition($a, $b)))
}
function Elegir($e) { $e.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select() }
function Pulsar($e) { $e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }

$p = Start-Process $Exe '--solo-titulo NADA-VA EnL' -PassThru
Start-Sleep 3
[F]::Recado(0x8001); Start-Sleep 2
$h = [F]::Busca('Bienvenida a HyperWindows')
if ($h -eq 0) { 'NO SALE EL TUTORIAL' } else {
  $w = $AE::FromHandle($h)
  foreach ($i in 1..6) {
    foreach ($k in 1..3) { Start-Sleep -Milliseconds 950; [F]::Foto($h, "$Destino\t$i$k.png") }
    if ($i -in 2, 3, 5) {
      $e = New-Object Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $T::Button)
      $b = @($w.FindAll('Descendants', $e) | Where-Object { $_.Current.Name -like 'Paso *' })
      foreach ($k in 1..$b.Count) { Pulsar $b[$k - 1]; Start-Sleep -Milliseconds 1700; [F]::Foto($h, "$Destino\p$i$k.png") }
    }
    if ($i -eq 4) { Elegir (Uno $w 'Molinete' $T::RadioButton); Start-Sleep 1; [F]::Foto($h, "$Destino\t43.png") }
    $n = 'Siguiente'; if ($i -eq 6) { $n = 'Empezar' }
    Pulsar (Uno $w $n $T::Button)
  }
}
Start-Sleep 1
"tutorial cerrado: $([F]::Busca('Bienvenida a HyperWindows') -eq 0)"
[F]::Recado(0x8001); Start-Sleep 2
$h = [F]::Busca('HyperWindows')
$w = $AE::FromHandle($h)
$i = 0
foreach ($s in 'Inicio', 'Distribución', 'Bordes', 'Aplicaciones', 'Atajos', 'Acerca de') {
  Elegir (Uno $w $s $T::ListItem); Start-Sleep -Milliseconds 500
  [F]::Foto($h, "$Destino\a$i.png"); $i++
}
"sigue vivo: $(-not $p.HasExited)"
[F]::Recado(0x8002)
"sale bien: $($p.WaitForExit(8000))"
