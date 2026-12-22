using System.Runtime.InteropServices; using System.Diagnostics;
static class P {
 [StructLayout(LayoutKind.Sequential)] struct R{public int L,T,Rr,B;}
 [StructLayout(LayoutKind.Sequential)] struct LI{public uint n,t;}
 [DllImport("user32")] static extern bool GetLastInputInfo(ref LI l);
 [DllImport("user32")] static extern void mouse_event(uint f,int x,int y,int d,nint e);
 [DllImport("user32")] static extern nint SendMessageW(nint h,uint m,nint w,nint l);
 [DllImport("user32")] static extern void NotifyWinEvent(uint e,nint h,int o,int c);
 [DllImport("user32")] static extern bool IsWindowVisible(nint h);
 [DllImport("user32")] static extern bool GetWindowRect(nint h,out R r);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern nint FindWindowW(string? c,string t);
 [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h,int a,out R r,int n);
 [DllImport("user32")] static extern nint GetWindowLongPtrW(nint h,int i);
 [DllImport("user32")] static extern nint WindowFromPoint(Point p);
 static bool Fija(Form f)=>(GetWindowLongPtrW(f.Handle,-20)&8)!=0;
 [DllImport("user32")] static extern bool SetWindowPos(nint h,nint t,int x,int y,int w,int hh,uint f);
 static bool Arrastra(Point de,int dx,int dy,string foto){ Raton(new(de.X-40,de.Y-40)); Raton(de); Esp(400); var h=FindWindowW(null,"HyperWindows.Tirador"); bool v=h!=0&&IsWindowVisible(h); if(!v)return false;
   Foto(foto); mouse_event(2,0,0,0,0);Esp(60); for(int i=1;i<=10;i++){Cursor.Position=new(de.X+dx*i/10,de.Y+dy*i/10);mouse_event(1,0,0,0,0);Esp(30);} mouse_event(4,0,0,0,0); Esp(1100); return true; }
 // órdenes por la entrada estándar, para dirigir la prueba de la terminal desde fuera
 static void Term(string exe,Rectangle[] q){ Suelta(F[4]); Esp(1200); var cola=new System.Collections.Concurrent.ConcurrentQueue<string>(); new Thread(()=>{string? l;while((l=Console.ReadLine())!=null)cola.Enqueue(l);cola.Enqueue("fin");}){IsBackground=true}.Start();
   Console.WriteLine("LISTO"); while(true){ Esp(50); if(!cola.TryDequeue(out var l))continue; var p=l.Split(' '); if(p[0]=="fin")return; if(p[0]=="foto"){Foto(p[1]);} if(p[0]=="centro"){Pon(F[4],new(A.X+int.Parse(p[1]),A.Y+int.Parse(p[2]),int.Parse(p[3]),int.Parse(p[4])));Suelta(F[4]);Esp(1100);} Console.WriteLine("OK"); } }
 [DllImport("user32")] static extern int GetWindowRgn(nint h,nint r);
 [DllImport("user32")] static extern int GetWindowRgnBox(nint h,out R r);
 [DllImport("gdi32")] static extern nint CreateRectRgn(int a,int b,int c,int d);
 [DllImport("gdi32")] static extern bool PtInRegion(nint r,int x,int y);
 static bool Cortada(Form f)=>GetWindowRgnBox(f.Handle,out _)==3;
 static bool Tiene(Form f,int x,int y){var g=CreateRectRgn(0,0,0,0);return GetWindowRgn(f.Handle,g)!=0&&PtInRegion(g,x-f.Left,y-f.Top);}
 [DllImport("user32")] static extern bool PostMessageW(nint h,uint m,nint w,nint l);
 static long Visible(int i,Rectangle h){ var r=M(F[i]); var x=Rectangle.Intersect(r,h); return (long)r.Width*r.Height-(long)x.Width*x.Height; }
 static bool Limpias(){ for(int i=0;i<4;i++)for(int j=i+1;j<4;j++){var x=Rectangle.Intersect(M(F[i]),M(F[j])); if(x.Width>0&&x.Height>0)return false;} return true; }
 static void Esquinas(bool rect){ int n=0; foreach(var (nom,r) in new (string,Rectangle)[]{("centro",new(480,258,960,516)),("esquina arriba izq",new(0,0,960,516)),("esquina arriba der",new(960,0,960,516)),("esquina abajo der",new(800,400,1120,632)),("esquina abajo izq",new(0,404,1115,628)),("mitad izquierda",new(0,0,960,1032)),("pegada arriba",new(400,0,1000,500)),("centro otra vez",new(480,258,960,516))}){
   var c=new Rectangle(A.X+r.X,A.Y+r.Y,r.Width,r.Height); Pon(F[4],c); Suelta(F[4]); Esp(1100); var h=Rectangle.Inflate(M(F[4]),8,8); Ver(nom); var v=Enumerable.Range(0,4).Select(i=>Visible(i,h)).ToList(); Foto($"Q{(rect?"R":"")}{n++}.png");
   bool encima=Enumerable.Range(0,4).Any(i=>{var x=Rectangle.Intersect(M(F[i]),h);return x.Width>0&&x.Height>0;});
   Ok($"{nom}: la central no se mueve, nadie se queda sin sitio ({string.Join(" ",v.Select(x=>x/1000+"k"))})"+(rect?" y nada tapado":""),M(F[4])==c&&Limpias()&&v.Min()>60000&&Fija(F[4])&&(!rect||!encima)); if(!rect)Ok(nom+": las que toca la central están cortadas",Enumerable.Range(0,4).All(i=>GetWindowRgnBox(F[i].Handle,out _)!=0==M(F[i]).IntersectsWith(h)||!Rectangle.Inflate(M(F[i]),-12,-12).IntersectsWith(h))); } }
 static Rectangle Q(int i)=>Rectangle.FromLTRB(i is 1 or 2?A.X+964:A.X,i>=2?A.Y+520:A.Y,i is 1 or 2?A.Right:A.X+956,i>=2?A.Bottom:A.Y+512);
 static void ArrastraA(Form f,Point de,Point a,string? foto,byte tecla=0x10){ Raton(de); bool fin=false; var t=new Thread(()=>{ try{ mouse_event(2,0,0,0,0); Thread.Sleep(80); if(tecla!=0)keybd_event(tecla,0,0,0); for(int i=1;i<=14;i++){Cursor.Position=new(de.X+(a.X-de.X)*i/14,de.Y+(a.Y-de.Y)*i/14);mouse_event(1,0,0,0,0);Thread.Sleep(30);} Thread.Sleep(250); if(foto!=null)Foto(foto); } finally { mouse_event(4,0,0,0,0); Thread.Sleep(120); if(tecla!=0)keybd_event(tecla,0,2,0); fin=true; } }); t.Start(); while(!fin){Application.DoEvents();Thread.Sleep(5);} Esp(1400); }
 [DllImport("user32")] static extern void keybd_event(byte k,byte s,uint f,nint e);
 // una aplicación normal y tres que saben ponerse en L: no se tapa nada y el brazo que no usa la normal se lo queda una vecina
 static void Encaje(){ var c=new Rectangle(A.X+480,A.Y+258,960,516); var h=Rectangle.Inflate(c,8,8); double anillo=(double)A.Width*A.Height-(double)h.Width*h.Height;
   void Mira(string t){ Ver(t); var r=M(F[1]); Ok(t+": la normal es rectangular y no se tapa",!r.IntersectsWith(h)&&r.Width>=F[1].MinimumSize.Width-16); double u=Enumerable.Range(0,4).Sum(i=>(double)Visible(i,h))/anillo; Ok($"{t}: se usa toda la pantalla ({u:P1})",u>0.97&&u<=1); }
   Mira("una normal"); F[1].MinimumSize=new(516,200); Pon(F[4],new(c.X+2,c.Y,c.Width,c.Height)); Suelta(F[4]); Esp(1100); Pon(F[4],c); Suelta(F[4]); Esp(1100); Mira("con el mínimo de un navegador"); Ok("se queda con la franja de arriba y la de abajo sube",M(F[1])==new Rectangle(A.X+964,A.Y,956,250)&&M(F[2]).Top==A.Y+258);
   var antes=F.Select(M).ToList(); Esp(1500); Ok("en reposo no se mueve nada",F.Select(M).SequenceEqual(antes));
   F[4].WindowState=FormWindowState.Minimized; Esp(1100); Ok("al minimizar la central vuelven a sus esquinas",M(F[2]).Top==A.Y+A.Height/2&&M(F[1]).Height==A.Height/2); }
 // columnas elegidas y cada vez menos ventanas: la distribución se adapta y se puede estirar cualquiera
 static void Fondo(){ Suelta(F[4]); Esp(1000); Ver("columnas"); var h=FindWindowW(null,"HyperWindows.Fondo"); GetWindowRect(h,out var q); Ok("la plancha cubre la zona de trabajo",IsWindowVisible(h)&&Rectangle.FromLTRB(q.L,q.T,q.Rr,q.B)==A);
   Point[] rendijas=[new(M(F[4]).Left-4,A.Y+200),new(M(F[4]).Right+3,A.Y+700),new(A.X+200,M(F[0]).Bottom+3)]; Ok("el ratón atraviesa la separación",rendijas.All(p=>WindowFromPoint(p)!=h)); foreach(var p in rendijas) Console.WriteLine($"   {F.Find(f=>f.Handle==WindowFromPoint(p))?.Text??"otra"}: {SendMessageW(WindowFromPoint(p),0x84,0,(p.Y<<16)|(p.X&0xffff))}");
   Ok("la central se aparta lo justo para su borde",M(F[4]).Top==A.Y+2&&M(F[4]).Bottom==A.Bottom-2); }
 static void Menos(){ void Quita(int i){ F[i].Hide(); Esp(1200); } Suelta(F[4]); Esp(1000); bool Alto(int i)=>M(F[i]).Top==A.Y&&M(F[i]).Bottom==A.Bottom; bool Casi(int i)=>M(F[i]).Top==A.Y+2&&M(F[i]).Bottom==A.Bottom-2; // la central deja sitio a su borde
   F[0].MinimumSize=F[3].MinimumSize=new(480,103); Pon(F[4],new(A.X+437,A.Y,960,A.Height)); Suelta(F[4]); Esp(1100); Ver("con el mínimo de un terminal"); // Windows Terminal no baja de 466
  Ok("la central movida no tapa a las que no pueden encoger",M(F[4]).Left==M(F[0]).Right+8&&M(F[0]).Width==M(F[3]).Width&&M(F[0]).Width>437&&M(F[4]).Right==A.X+1397&&M(F[1]).Left==A.X+1405);
  F[0].MinimumSize=F[3].MinimumSize=Size.Empty; Pon(F[4],new(A.X+480,A.Y,960,A.Height)); Suelta(F[4]); Esp(1100);
  Quita(1); Ver("con tres"); Ok("con tres siguen las columnas y la que queda sola la ocupa entera",Alto(2)&&Casi(4)&&!Alto(0)&&M(F[2]).Right==A.Right);
   Quita(2); Ver("con dos"); Ok("con dos, una a cada lado",Alto(0)&&Alto(3)&&Casi(4)&&M(F[0]).Left==A.X&&M(F[3]).Right==A.Right);
   var c=M(F[4]); var r=M(F[0]); Pon(F[0],new(r.X,r.Y,r.Width+120,r.Height)); Suelta(F[0]); Esp(1100); Ver("estirada"); Ok("al estirar una, la de al lado se adapta",M(F[0]).Right==r.Right+120&&M(F[4]).Left==c.Left+120&&M(F[4]).Right==c.Right&&Alto(3));
   c=M(F[4]); var o3=M(F[3]); Pon(F[4],new(c.X,c.Y,c.Width-100,c.Height-200)); Suelta(F[4]); Esp(1100); Ver("central estirada"); Ok("al estirar la central se queda así y la de al lado se adapta",M(F[4])==new Rectangle(c.X,c.Y,c.Width-100,c.Height-200)&&M(F[3]).Left==o3.Left-100&&M(F[3]).Right==o3.Right&&M(F[0]).Right==r.Right+120);
   Quita(3); Ver("con una"); Ok("con una, al lado",Alto(0)&&Casi(4)&&M(F[0]).Left==A.X&&M(F[4]).Right==A.Right-2);
   r=M(F[0]); c=M(F[4]); Pon(F[0],new(r.X,r.Y,r.Width-90,r.Height)); Suelta(F[0]); Esp(1100); Ver("con una, estirada"); Ok("al estirarla, la central crece",M(F[0]).Right==r.Right-90&&M(F[4]).Left==c.Left-90&&M(F[4]).Right==A.Right-2); }
 static bool EnHueco(Form f,int i)=>M(f)==Q(i);
 static void PulsaTrozo(Form f,double fx,double fy){ var b=Boton(f); Raton(new(b.X-80,b.Y+80)); Raton(b); Esp(1300); if(!Panel(out var p)){Ok("panel",false);return;} Raton(new(p.X+(int)(p.Width*fx),p.Y+(int)(p.Height*fy))); Esp(150); Foto("H0.png"); Clic(); Esp(1300); }
 static void Huecos(){ var c=new Rectangle(A.X+480,A.Y+258,960,516); Point T(Form f)=>new(M(f).X+(f==F[2]?700:200),M(f).Y+14);
   Ok("de partida, cada una en su hueco",Enumerable.Range(0,4).All(i=>EnHueco(F[i],i)));
   ArrastraA(F[4],T(F[4]),new(A.X+200,A.Y+300),"H1.png"); Ver("central a la esquina 1"); Ok("central arrastrada a una esquina: se cambian el sitio",EnHueco(F[4],0)&&M(F[0])==c&&Cortada(F[4])&&Fija(F[0]));
   ArrastraA(F[4],new(M(F[4]).X+200,M(F[4]).Y+14),new(A.X+960,A.Y+500),"H2.png"); Ver("esquina al centro"); Ok("esquina arrastrada al centro: se cambian",EnHueco(F[0],0)&&M(F[4])==c&&Fija(F[4]));
   ArrastraA(F[0],new(M(F[0]).X+200,M(F[0]).Y+14),new(A.X+1700,A.Y+900),"H3.png"); Ok("de esquina a esquina",EnHueco(F[0],2)&&EnHueco(F[2],0)&&M(F[4])==c);
   ArrastraA(F[4],T(F[4]),new(T(F[4]).X+50,T(F[4]).Y-40),null,0); Ok("moverla un poco sigue siendo mover",M(F[4]).X==c.X+50&&M(F[4]).Y==c.Y-40); Pon(F[4],c); Suelta(F[4]); Esp(1100);
   ArrastraA(F[4],T(F[4]),new(A.X+250,A.Y+60),null,0); Ver("sin Mayús"); Ok("sin Mayús se deja donde quieras",M(F[4]).X<A.X+80&&M(F[4]).Size==c.Size&&Limpias()); Pon(F[4],c); Suelta(F[4]); Esp(1100);
   PulsaTrozo(F[4],0.80,0.07); Ver("panel: arriba derecha"); Ok("panel: pulsar el trozo de arriba a la derecha",EnHueco(F[4],1)&&M(F[1])==c);
   var n=new V{Text="PRUEBA-VA 6",StartPosition=FormStartPosition.Manual,Bounds=new(A.X+1000,A.Y+300,500,300),BackColor=Color.Purple}; n.Show(); n.Activate(); Esp(900); ArrastraA(n,new(n.Left+200,n.Top+14),new(A.X+150,A.Y+900),"H4.png",0x10); Ok("una de fuera con Mayús ocupa la esquina",EnHueco(n,3)); n.Close(); Esp(900); }
 static void EnL(Rectangle[] q,bool raton){ var c=new Rectangle(A.X+480,A.Y+258,960,516); var corte=new Point(A.X+600,A.Y+400);
   Ok("ya colocadas: se cortan solas al arrancar, sin tocar nada",Enumerable.Range(0,4).All(i=>Cortada(F[i]))&&Fija(F[4])); Ver("en L"); Ok("cada una en su esquina entera",Enumerable.Range(0,4).All(i=>M(F[i])==Rectangle.Intersect(q[i],Rectangle.FromLTRB(i is 1 or 2?q[i].X+4:q[i].X,i>=2?q[i].Y+4:q[i].Y,i is 1 or 2?q[i].Right:q[i].Right-4,i>=2?q[i].Bottom:q[i].Bottom-4)))&&M(F[4])==c); Ok("central fijada encima",Fija(F[4])); if(Environment.GetEnvironmentVariable("OCULTO")==null){ using var b=new Bitmap(1,1); using var g=Graphics.FromImage(b); bool bien=true; foreach(var p in new Point[]{new(c.Left-4,c.Top+100),new(c.Right+3,c.Top+300),new(c.Left+200,c.Top-4),new(c.Left+700,c.Bottom+3),new(A.X+200,A.Y+516),new(A.X+960,A.Y+100)}){g.CopyFromScreen(p,default,new(1,1));var k=b.GetPixel(0,0);Console.WriteLine("   rendija "+k);bien&=k.R<=34&&k.G<=34&&k.B<=34&&k.R>=20;} Ok("separaciones limpias",bien); Foto("F1.png"); Ok("la central se ve, no la tapa el fondo",WindowFromPoint(new(c.Left+400,c.Top+200))==F[4].Handle); }
   Ok("las cuatro tienen forma de L",Enumerable.Range(0,4).All(i=>Cortada(F[i]))); Ok("hueco exacto",!Tiene(F[0],c.Left+6,c.Top+6)&&Tiene(F[0],c.Left-12,c.Top+50)&&Tiene(F[0],c.Left+50,c.Top-12));
   NotifyWinEvent(0xA,F[4].Handle,0,0); Esp(50); var ms=new List<long>(); for(int i=1;i<=12;i++){ int x=480+i*10; Pon(F[4],new(A.X+x,A.Y+258,960,516)); var sw=Stopwatch.StartNew(); while(sw.ElapsedMilliseconds<1000&&!(Tiene(F[0],A.X+x-10,A.Y+400)&&!Tiene(F[0],A.X+x-6,A.Y+400))){Application.DoEvents();Thread.Sleep(0);} ms.Add(sw.ElapsedMilliseconds); } Ok("durante el arrastre el corte sigue a la central, ms: "+string.Join(" ",ms),ms.Max()<100); Pon(F[4],new(A.X+600,A.Y+200,960,516)); Suelta(F[4]); Esp(1000); Ver("movida"); Ok("las cuatro se adaptan al moverla",M(F[0])==Rectangle.FromLTRB(A.X,A.Y,A.X+1076,A.Y+454)&&M(F[2])==Rectangle.FromLTRB(A.X+1084,A.Y+462,A.Right,A.Bottom));
   Pon(F[4],c); Suelta(F[4]); Esp(1000);
   if(raton){ var c0=M(F[4]); bool t1=Arrastra(new(c0.Right,c0.Top+200),150,0,"T1.png"); var c1=M(F[4]); Ok($"barra derecha: {c0} -> {c1}",t1&&c1.Right==c0.Right+150&&c1.Left==c0.Left&&c1.Height==c0.Height); Ok("las demás se reajustan al soltar",M(F[0]).Right==(c1.Left+c1.Right)/2-4&&M(F[1]).Left==(c1.Left+c1.Right)/2+4);
     bool t2=Arrastra(new(c1.Left+300,c1.Top),0,-60,"T2.png"); var c2=M(F[4]); Ok($"barra de arriba: {c2}",t2&&c2.Top==c1.Top-60&&c2.Bottom==c1.Bottom); Arrastra(new(c2.Left,c2.Top+200),-3000,0,"T3.png"); Ok("no pasa del límite",M(F[4]).Left==A.X+320);
     Pon(F[4],c); Suelta(F[4]); Esp(1000);
     Raton(new(A.X+200,A.Y+200)); Clic(); Esp(600); Ok("clic en la esquina 1: la activa",Form.ActiveForm==F[0]); Ok("la central sigue cortando",WindowFromPoint(corte)==F[4].Handle); Foto("L1.png");
    var o=new V{Text="AJENA",StartPosition=FormStartPosition.Manual,Bounds=new(A.X+400,A.Y+200,1000,600),BackColor=Color.White}; o.Show(); o.Activate(); Esp(700); Ok("otra app queda por delante",!Fija(F[4])&&WindowFromPoint(corte)==o.Handle); Foto("F2.png"); o.Close(); F[0].Activate(); Esp(700); Ok("la central vuelve por delante del fondo",WindowFromPoint(new(c.Left+400,c.Top+200))==F[4].Handle); Ok("al volver al grupo corta de nuevo",Fija(F[4])&&WindowFromPoint(corte)==F[4].Handle);
    var b=Boton(F[4]); Raton(new(b.X-80,b.Y+80)); Raton(b); Esp(1300); bool v=Panel(out var p); Ok("panel sobre la central fijada",v); Foto("L2.png"); if(v){Raton(new(p.X+p.Width/2,p.Y+p.Height/6)); Clic(); Esp(1000); Ok("Soltar la desfija",!Fija(F[4])); Ok("y vuelven a ser rectangulares",F.All(f=>GetWindowRgnBox(f.Handle,out _)==0)); F[0].Activate(); Esp(500); F[4].Activate(); Esp(900); Ok("soltada a propósito: no se vuelve a coger sola",!Cortada(F[0])); F[4].Hide(); Esp(300); var n=new V{Text="PRUEBA-VA 6",StartPosition=FormStartPosition.Manual,Bounds=c,BackColor=Color.Purple}; F[0].Activate(); Esp(300); n.Show(); n.Activate(); Esp(1200); Ok("al abrir una ventana nueva en el centro se cortan solas",Enumerable.Range(0,4).All(i=>Cortada(F[i]))); n.Close(); Esp(900); Ok("al cerrarla vuelven",!Cortada(F[0])); F[4].Show(); Esp(300);} }
   else Console.WriteLine("SIN PROBAR: ratón en uso");
   Pon(F[4],c); Suelta(F[4]); Esp(1000); bool antes=Cortada(F[0]); foreach(var x in Process.GetProcessesByName("HyperWindows")) if(x.Id==pid) {x.Kill();x.WaitForExit();} bool restos=Cortada(F[0]); Pon(F[4],new(A.X+20,A.Y+20,600,400));
   var otra=Process.Start(exe,"--solo-titulo PRUEBA-VA EnL"); Esp(1500); Ok("tras un cierre brusco, al abrirlo se arreglan",antes&&restos&&F.All(f=>GetWindowRgnBox(f.Handle,out _)==0)&&!Fija(F[4])); Ok("y vuelven a sus esquinas, como al salir bien: "+string.Join(" ",F.Take(4).Select(f=>M(f).ToString())),F.Take(4).Select(M).OrderBy(r=>r.X).ThenBy(r=>r.Y).SequenceEqual(q.Take(4).OrderBy(r=>r.X).ThenBy(r=>r.Y))); otra.Kill(); }
 static int pid; static string exe="";
 class V:Form{ protected override bool ShowWithoutActivation=>true; }
 static Rectangle M(Form f){DwmGetWindowAttribute(f.Handle,9,out var r,16);return Rectangle.FromLTRB(r.L,r.T,r.Rr,r.B);}
 static void Pon(Form f,Rectangle v){ var w=f.Bounds; var m=M(f); f.Bounds=Rectangle.FromLTRB(v.Left-(m.Left-w.Left),v.Top-(m.Top-w.Top),v.Right+(w.Right-m.Right),v.Bottom+(w.Bottom-m.Bottom)); }
 static void Esp(int ms){var t=Environment.TickCount64; while(Environment.TickCount64-t<ms){Application.DoEvents();Thread.Sleep(10);}}
 static List<Form> F=[]; static Rectangle A; static int fallos;
 static void Ver(string t){ Console.WriteLine("== "+t); foreach(var f in F) Console.WriteLine($"   {f.Text}: {M(f)}"); }
 static void Ok(string t,bool b){ Console.WriteLine((b?"OK    ":"FALLO ")+t); if(!b)fallos++; }
 static bool Llena(){ var l=F.Select(M).ToList(); long s=l.Sum(r=>(long)r.Width*r.Height); bool sol=l.SelectMany((a,i)=>l.Skip(i+1).Select(b=>Rectangle.Intersect(a,b))).Any(x=>x.Width>0&&x.Height>0); return !sol && s<(long)A.Width*A.Height && s>(long)A.Width*A.Height*97/100 && !l.SelectMany((a,i)=>l.Skip(i+1).Select(b=>Rectangle.Intersect(Rectangle.Inflate(a,7,7),b))).Any(x=>x.Width>0&&x.Height>0); } // entre todas queda la separación, que es donde va el borde
 static void Suelta(Form f)=>NotifyWinEvent(0xB,f.Handle,0,0);
 static void Foto(string n){ if(Environment.GetEnvironmentVariable("OCULTO")!=null)return; using var b=new Bitmap(A.Width,A.Height); using var g=Graphics.FromImage(b); g.CopyFromScreen(A.Location,default,A.Size); b.Save(n); }
 static Point Boton(Form f){ for(int y=f.Top+6;y<f.Top+40;y+=4) for(int x=f.Right;x>f.Right-250;x--) if(SendMessageW(f.Handle,0x84,0,(y<<16)|(x&0xffff))==9) return new(x-16,y+8); throw new("sin botón"); }
 static void Raton(Point p){ Cursor.Position=p; for(int i=0;i<10;i++){mouse_event(1,i%2==0?1:-1,0,0,0);Esp(15);} }
 static bool Panel(out Rectangle r){ var h=FindWindowW(null,"HyperWindows.Panel"); GetWindowRect(h,out var q); r=Rectangle.FromLTRB(q.L,q.T,q.Rr,q.B); return h!=0&&IsWindowVisible(h); }
 static void Clic(){ mouse_event(2,0,0,0,0);Esp(40);mouse_event(4,0,0,0,0); }
 [STAThread] static int Main(string[] a){ if(Environment.GetEnvironmentVariable("OCULTO")==null&&Environment.GetEnvironmentVariable("RATON")!="1"){ Console.WriteLine("Esta prueba mueve el ratón. Usa pruebas/oculto.py o pon RATON=1 si el PC está libre."); return 1; } ApplicationConfiguration.Initialize();
  A=Screen.AllScreens.First(s=>!s.Primary).WorkingArea; int w=A.Width/2,h=A.Height/2;
  var q=new Rectangle[]{new(A.X,A.Y,w,h),new(A.X+w,A.Y,w,h),new(A.X+w,A.Y+h,w,h),new(A.X,A.Y+h,w,h)};
  Color[] col=[Color.SteelBlue,Color.SeaGreen,Color.IndianRed,Color.Goldenrod,Color.DimGray];
  var li=new LI{n=8}; var t0=Environment.TickCount64; do{Thread.Sleep(300);GetLastInputInfo(ref li);}while(a.Length<3&&(uint)Environment.TickCount-li.t<3000&&Environment.TickCount64-t0<90000);
  bool raton=Environment.GetEnvironmentVariable("OCULTO")==null&&(uint)Environment.TickCount-li.t>=3000; var cur=Cursor.Position;
  for(int i=0;i<5;i++){ var f=new V{Text="PRUEBA-VA "+(i+1)+(Environment.GetEnvironmentVariable("ESQ")=="3"&&(i is 0 or 2 or 3)?" [L]":""),StartPosition=FormStartPosition.Manual,BackColor=col[i]}; F.Add(f); f.Bounds=i<4?q[i]:new(A.X+500,A.Y+260,900,500); f.TopMost=true; f.Show(); f.TopMost=false; Esp(60); Pon(f,i<4?q[i]:new(A.X+480,A.Y+258,960,516)); }
  if(raton&&a.Length<3){ Raton(new(A.X+900,A.Y+500)); Clic(); Esp(300); }
  bool term=a.Length>2; Process? tp=null; if(term){ F[1].Hide(); var si=new ProcessStartInfo(a[2],$"--terminal -d \"{Environment.CurrentDirectory}\" --titulo \"PRUEBA-VA T\""){UseShellExecute=false}; si.Environment["WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS"]="--remote-debugging-port=9333"; tp=a[2]=="wt"?null:Process.Start(si)!; if(a[2]=="wt"){ var w2=new ProcessStartInfo("wt.exe",$"-w new -d \"{Environment.CurrentDirectory}\" --title \"PRUEBA-VA T\" --suppressApplicationTitle powershell -NoLogo -NoExit -Command "+a[3]){UseShellExecute=false}; foreach(var k in Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k=>k.StartsWith("CLAUDE")).ToList()) w2.Environment.Remove(k); Process.Start(w2); Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS","--remote-debugging-port=9333"); Esp(8000);} Esp(3500); var th=FindWindowW(null,"PRUEBA-VA T"); SetWindowPos(th,-1,q[1].X-7,q[1].Y,q[1].Width+14,q[1].Height+7,0x10); SetWindowPos(th,-2,0,0,0,0,0x13); F[4].TopMost=true;F[4].TopMost=false; Esp(500); }
  var app=Process.Start(a[0],"--solo-titulo PRUEBA-VA "+a[1]); Esp(1800);
  pid=app.Id; exe=a[0]; try{ if(term){ Term(a[2],q); if(tp!=null) tp.CloseMainWindow(); else PostMessageW(FindWindowW(null,"PRUEBA-VA T"),0x10,0,0); return 0; } if(Environment.GetEnvironmentVariable("ESQ")=="3"){ Encaje(); Cursor.Position=cur; return fallos; } if(a[1]=="EnLR"||a[1]=="EnL"&&a.Length==2&&Environment.GetEnvironmentVariable("ESQ")=="1"){ Esquinas(a[1]=="EnLR"); Cursor.Position=cur; return fallos; } if(a[1]=="EnL"&&Environment.GetEnvironmentVariable("ESQ")=="2"){ if(raton)Huecos(); else Console.WriteLine("SIN PROBAR"); Cursor.Position=cur; return fallos; } if(a[1]=="EnL"){ EnL(q,raton); Cursor.Position=cur; return fallos; }
   if(Environment.GetEnvironmentVariable("ESQ")=="5"){ Fondo(); Cursor.Position=cur; return fallos; }
   if(Environment.GetEnvironmentVariable("ESQ")=="4"){ Menos(); Cursor.Position=cur; return fallos; }
   Suelta(F[4]); Esp(1000); Ver("automático"); Ok("al soltar en el centro llena la pantalla sin solapes",Llena()); Foto("1.png");
   Pon(F[4],new(A.X+560,A.Y+200,700,600)); Suelta(F[4]); Esp(1000); Ok("sigue a la central al redimensionar",Llena()&&M(F[4]).Width==700);
   var r0=M(F[0]); Pon(F[0],new(r0.X+30,r0.Y+20,r0.Width,r0.Height)); Suelta(F[0]); Esp(1000); Ok("mover un poco una exterior la devuelve a su sitio",Llena()&&M(F[0])==r0);
   F[4].WindowState=FormWindowState.Minimized; Esp(1000); Ver("central minimizada"); Ok("al minimizar la central vuelven a las esquinas",M(F[0])==q[0]&&M(F[1])==q[1]&&M(F[2])==q[2]&&M(F[3])==q[3]);
   F[4].WindowState=FormWindowState.Normal; Esp(1200); Ok("al recuperarla se adapta otra vez",Llena());
   var m4=M(F[4]); Pon(F[4],new(A.X,A.Y+20,m4.Width,m4.Height)); Suelta(F[4]); Esp(1000); Ok("al sacarla del centro se sueltan",M(F[2])==q[2]&&M(F[3])==q[3]);
   Pon(F[4],new(A.X+480,A.Y+258,960,516)); Esp(300);
   if(!raton){Console.WriteLine("SIN PROBAR: panel (usuario usando el ratón)");}
   else{
    var b=Boton(F[4]); Raton(new(b.X-80,b.Y+80)); Raton(b); Esp(1300); bool v=Panel(out var p); Ok($"aparece el panel {p}",v); Foto("2.png");
    if(v){ Raton(new(p.X+p.Width/2,p.Y+p.Height*5/6)); Esp(500); Ok("sigue abierto al entrar",Panel(out _)); Foto("3.png"); Clic(); Esp(1200); Ver("columnas"); Ok("clic en Columnas llena la pantalla",Llena()&&M(F[4]).Height==A.Height); Foto("4.png"); Ok("se cierra",!Panel(out _));
     b=Boton(F[4]); Raton(new(b.X-80,b.Y+80)); Raton(b); Esp(1300); v=Panel(out p); Foto("5.png"); if(v){ Raton(new(p.X+p.Width/2,p.Y+p.Height*5/6)); Clic(); Esp(1200);} Ver("soltar"); Ok("Soltar devuelve todo",v&&M(F[2])==q[2]&&M(F[4]).Height==516); }
    Cursor.Position=cur; }
  } finally { if(!app.HasExited) app.Kill(); foreach(var f in F) f.Close(); }
  Console.WriteLine("fallos: "+fallos); return fallos; } }
