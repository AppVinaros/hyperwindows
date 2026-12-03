using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

// Ventanas de Chrome dobladas y una corriente cortada. Se lanza SOLO con pruebas/oculto.py: no usa el ratón ni se ve nada.
// Doblar.exe HyperWindows.exe carpeta-de-trabajo
static class P
{
    [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Ri, B; }
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h, int a, out R r, int n);
    [DllImport("user32")] static extern bool GetWindowRect(nint h, out R r);
    [DllImport("user32")] static extern int GetWindowRgnBox(nint h, out R r);
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint t, int x, int y, int w, int hh, uint f);
    [DllImport("user32")] static extern bool IsWindow(nint h);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern bool ScreenToClient(nint h, ref Point p);
    [DllImport("user32")] static extern bool PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, StringBuilder s, int n);
    delegate bool EP(nint h, nint l);
    [DllImport("user32")] static extern bool EnumWindows(EP p, nint l);

    const string Pre = "PRUEBA-VA";
    static int fallos;
    static string Tit(nint h) { var s = new StringBuilder(300); GetWindowTextW(h, s, 300); return s.ToString(); }
    static void Esp(int ms) { var t = Environment.TickCount64; while (Environment.TickCount64 - t < ms) { Application.DoEvents(); Thread.Sleep(5); } }
    static Rectangle M(nint h) { if (DwmGetWindowAttribute(h, 9, out var r, 16) != 0) GetWindowRect(h, out r); return Rectangle.FromLTRB(r.L, r.T, r.Ri, r.B); }
    static void Ok(string t, bool b) { Console.WriteLine((b ? "OK    " : "FALLO ") + t); if (!b) fallos++; }
    static void Pon(nint h, Rectangle r)
    {
        GetWindowRect(h, out var v); var m = M(h);
        SetWindowPos(h, 0, r.X - (m.X - v.L), r.Y - (m.Y - v.T), r.Width + (m.X - v.L) + (v.Ri - m.Right), r.Height + (m.Y - v.T) + (v.B - m.Bottom), 0x10);
    }
    static List<nint> Todas(string t) { var l = new List<nint>(); EnumWindows((h, _) => { if (IsWindowVisible(h) && Tit(h).StartsWith(t)) l.Add(h); return true; }, 0); return l; }
    static List<nint> Capas() => Todas("HyperWindows.Doblez");
    static nint Par(int x, int y) => (nint)((y << 16) | (x & 0xFFFF));
    static void Clic(nint capa, int x, int y)
    {
        var p = new Point(x, y); ScreenToClient(capa, ref p);
        PostMessageW(capa, 0x200, 0, Par(p.X, p.Y)); PostMessageW(capa, 0x201, 1, Par(p.X, p.Y)); Esp(50); PostMessageW(capa, 0x202, 0, Par(p.X, p.Y)); Esp(200);
    }

    [STAThread]
    static int Main(string[] a)
    {
        ApplicationConfiguration.Initialize();
        if (Environment.GetEnvironmentVariable("OCULTO") == null) { Console.WriteLine("Solo con pruebas/oculto.py."); return 1; }
        var A = Screen.PrimaryScreen!.WorkingArea;
        var dir = Directory.CreateDirectory(a[1]).FullName.Replace('\\', '/');
        Process? app = null; var h = new nint[4]; Form? normal = null, centro = null;
        try
        {
            for (int i = 0; i < 3; i++)
            {
                File.WriteAllText($"{dir}/m{i}.html", $$"""
                    <!doctype html><meta charset=utf-8><title>{{Pre}} {{i}}</title><body style="font:16px Segoe UI;margin:24px"><h1>Pedidos de ejemplo</h1><script>
                    const pon=t=>document.title='{{Pre}} {{i}} '+t;
                    for(let k=1;k<60;k++)document.write(`<p>Pedido ${k}: cliente de ejemplo número ${k}, entrega prevista el martes por la mañana, importe ${k*37} €. <button onclick="pon('CLIC '+${k})">Borrar</button></p>`);
                    addEventListener('wheel',e=>pon('RUEDA '+e.deltaY));
                    </script>
                    """);
                Process.Start(new ProcessStartInfo(@"C:\Program Files\Google\Chrome\Application\chrome.exe", $"--user-data-dir=\"{dir}/perfil\" --no-first-run --no-default-browser-check --disable-features=CalculateNativeWinOcclusion --new-window \"file:///{dir}/m{i}.html\"") { UseShellExecute = false, RedirectStandardError = true });
                for (int k = 0; k < 75 && h[i] == 0; k++) { Esp(200); h[i] = Todas($"{Pre} {i}").FirstOrDefault(); }
                if (h[i] == 0) { Ok("se abre Chrome", false); return fallos; }
            }
            int w = A.Width / 2, al = A.Height / 2;
            Rectangle[] q = [new(A.X, A.Y, w, al), new(A.X + w, A.Y, w, al), new(A.X + w, A.Y + al, w, al), new(A.X, A.Y + al, w, al)];
            normal = new Form { Text = Pre + " 3", StartPosition = FormStartPosition.Manual, Bounds = q[3] }; normal.Show(); h[3] = normal.Handle;
            for (int i = 0; i < 4; i++) Pon(h[i], q[i]);
            var c = new Rectangle(A.X + w / 2, A.Y + al / 2, w, al);
            centro = new Form { Text = Pre + " 5", StartPosition = FormStartPosition.Manual, Bounds = c }; centro.Show(); Pon(centro.Handle, c); centro.Activate(); Esp(800);
            app = Process.Start(a[0], $"--solo-titulo {Pre} EnLD"); Esp(4000);
            for (int i = 0; i < 4; i++) Console.WriteLine($"   {i}: {M(h[i])}");
            Ok("todas ocupan su esquina entera", Enumerable.Range(0, 4).All(i => M(h[i]).Width > w - 12 && M(h[i]).Height > al - 12));
            Ok($"las tres de Chrome se doblan: {Capas().Count} capas", Capas().Count == 3);
            Ok("la normal se corta en L", GetWindowRgnBox(h[3], out _) == 3);

            var capa = Capas().First(x => M(x).X == A.X && M(x).Y < A.Y + al - 20); var r = M(capa);
            for (int y = r.Top + 10; y < r.Bottom - 8 && !Tit(h[0]).Contains("CLIC"); y += 12)
                for (int x = r.Left + r.Width * 55 / 100; x < r.Right - 14 && !Tit(h[0]).Contains("CLIC"); x += 12) Clic(capa, x, y);
            Ok("clic en un botón que estaría tapado: " + Tit(h[0]), Tit(h[0]).Contains("CLIC"));
            PostMessageW(capa, 0x20A, unchecked((nint)(-240 << 16)), Par(r.X + 200, r.Y + 100)); Esp(1000);
            Ok("la rueda llega a la página: " + Tit(h[0]), Tit(h[0]).Contains("RUEDA"));

            SetWindowPos(centro.Handle, 0, c.X + 40, c.Y + 20, 0, 0, 0x15); Esp(900);
            Ok("la capa sigue a la central", M(capa).Right > r.Right + 10);
            SetWindowPos(centro.Handle, 0, c.X, c.Y, 0, 0, 0x15); Esp(900);
            // Abajo a la derecha, el aspa de cerrar queda en la franja.
            var baja = Capas().First(x => M(x).X > A.X + w && M(x).Y > A.Y + al - 20); var b = M(baja);
            Clic(baja, b.Right - 11, b.Top + 14); Esp(1500);
            Ok("el aspa doblada cierra la ventana", !IsWindow(h[2]) || !IsWindowVisible(h[2]));
            Ok("y su capa desaparece", Capas().Count == 2);
        }
        finally
        {
            if (app is { HasExited: false }) { app.Kill(); app.WaitForExit(); }
            for (int i = 0; i < 3; i++) if (h[i] != 0) PostMessageW(h[i], 0x10, 0, 0);
            normal?.Close(); centro?.Close(); Esp(1500);
            Console.WriteLine("fallos: " + fallos);
        }
        return fallos;
    }
}
