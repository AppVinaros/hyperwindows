using HyperWindows;
using static HyperWindows.Distribucion;

// Reparto en L con todas las mezclas de terminales y aplicaciones rectangulares. No abre ni mueve ventanas.
var area = new Rectangle(1920, 0, 1920, 1032);
var esquinas = Enum.GetValues<Esquina>();
int fallos = 0;
void Ok(string t, bool b) { if (!b) { fallos++; Console.WriteLine("FALLO " + t); } }

(string Nombre, Rectangle Centro, bool SinHuecos)[] casos =
[
    ("centro habitual", CentroHabitual(area), true),
    ("central pequeña", new(1920 + 539, 317, 844, 438), true),
    ("descentrada", new(1920 + 600, 200, 900, 516), false),
    ("esquina", new(1920, 0, 960, 516), false),
    ("mitad izquierda", new(1920, 0, 960, 1032), false),
    ("pegada arriba", new(1920 + 400, 0, 1000, 500), false),
];
// Con el mínimo pequeño caben a cualquier lado de la central; con el grande (el de un navegador), a veces no.
foreach (var min in new Size[] { new(400, 200), new(500, 240) })
foreach (int sep in new[] { 0, 7, 8, 16 })
{
    Separacion = sep;
    foreach (var (nombre, c, centrada) in casos)
        for (int mezcla = 0; mezcla < 16; mezcla++)
        {
            bool sinHuecos = centrada && min.Width == 400;
            var hueco = Rectangle.Inflate(c, sep, sep);
            var piezas = esquinas.Select((e, i) => new Pieza(Region(e, area, c, Modo.EnL), (mezcla >> i & 1) == 1, min)).ToArray();
            var (s, lados) = Encajar(piezas, area, c, null);
            string t = $"{nombre}, mínimo {min.Width}, separación {sep}, rígidas {Convert.ToString(mezcla, 2).PadLeft(4, '0')}: {string.Join(" ", s)}";
            var ve = s.Select(r => Trozos(r, hueco).ToList()).ToList();
            double Superficie(int i) => ve[i].Sum(r => (double)r.Width * r.Height);

            Ok("dentro de la pantalla: " + t, s.All(area.Contains));
            for (int i = 0; i < 4; i++)
            {
                for (int j = i + 1; j < 4; j++)
                    Ok($"no se pisan {i} y {j}: " + t, !ve[i].Any(a => ve[j].Any(b => Rectangle.Inflate(a, sep / 2 * 2, sep / 2 * 2).IntersectsWith(b))));
                if (!piezas[i].Rigida) { Ok("la terminal no pierde sitio: " + t, s[i].Contains(piezas[i].Cuarto)); continue; }
                if (lados[i] >= 0) Ok("rectangular, sin tapar y con su mínimo: " + t, !s[i].IntersectsWith(hueco) && s[i].Width >= min.Width && s[i].Height >= min.Height);
                else Ok("en L solo si no cabe en ningún lado: " + t, MayorLibre(piezas[i].Cuarto, hueco, min) == null || !piezas[i].Cuarto.IntersectsWith(hueco));
            }
            if (mezcla == 0) Ok("solo terminales: como siempre: " + t, s.SequenceEqual(piezas.Select(p => p.Cuarto)));
            if (sinHuecos)
            {
                double anillo = (double)area.Width * area.Height - (double)hueco.Width * hueco.Height, usado = Enumerable.Range(0, 4).Sum(Superficie);
                Ok($"se usa toda la pantalla ({usado / anillo:P1}): " + t, usado / anillo > (sep > 8 ? 0.95 : 0.975));
            }
            // Mover un poco la central no cambia a nadie de lado.
            var c2 = c; c2.Offset(c.X == area.X ? 0 : 12, c.Y == area.Y ? 0 : 6);
            var l2 = Encajar([.. esquinas.Select((e, i) => piezas[i] with { Cuarto = Region(e, area, c2, Modo.EnL) })], area, c2, lados).Lados;
            if (sinHuecos) Ok($"estable al mover la central ({string.Join(",", lados)} -> {string.Join(",", l2)}): " + t, l2.SequenceEqual(lados));
            if (sep == 8 && sinHuecos && mezcla is 2 or 15) Console.WriteLine("      " + t);
        }
}
Console.WriteLine("fallos: " + fallos);
return fallos;
