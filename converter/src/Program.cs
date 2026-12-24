// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Window and command line of the converter, and the writer for the data file (a RomFS image that the game mounts).
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Reflection; using System.Text; using System.Text.RegularExpressions; using System.Threading; using System.Threading.Tasks; using System.Windows.Forms; using Microsoft.Win32;

[assembly:AssemblyTitle("WB3DS Converter")] [assembly:AssemblyProduct("WB3DS")] [assembly:AssemblyCompany("WB3DS contributors")] [assembly:AssemblyCopyright("(C) 2026 WB3DS contributors, GPL-3.0-or-later")] [assembly:AssemblyVersion("0.5.0.0")]
public static class RomFs {
	static uint Hash(uint parent,string n,int count){ uint h=parent^123456789; foreach(char c in n){ h=(h>>5)|(h<<27); h^=c; } return h%(uint)count; }
	static int Slots(int n){ if(n<3) return 3; if(n<19) return n|1; while(n%2==0||n%3==0||n%5==0||n%7==0||n%11==0||n%13==0||n%17==0) n++; return n; }
	static byte[] Bytes(uint[] a){ var b=new byte[a.Length*4]; Buffer.BlockCopy(a,0,b,0,b.Length); return b; }
	/// one folder with all files
	public static void Write(string path,SortedDictionary<string,byte[]> F){
		int nh=Slots(F.Count); var dh=Enumerable.Repeat(0xffffffffu,3).ToArray(); var fh=Enumerable.Repeat(0xffffffffu,nh).ToArray(); dh[Hash(0,"",3)]=0; var dm=new MemoryStream(); var w=new BinaryWriter(dm); foreach(uint v in new uint[]{0,0xffffffff,0xffffffff,F.Count>0?0:0xffffffff,0xffffffff,0}) w.Write(v);
		var fm=new MemoryStream(); var fw=new BinaryWriter(fm); long data=0; int k=0; foreach(var f in F){ uint at=(uint)fm.Length; int nl=f.Key.Length*2,size=32+(nl+3&~3); uint h=Hash(0,f.Key,nh); fw.Write(0u); fw.Write(++k<F.Count?at+(uint)size:0xffffffff); fw.Write(data); fw.Write((long)f.Value.Length); fw.Write(fh[h]); fh[h]=at; fw.Write(nl); fw.Write(Encoding.Unicode.GetBytes(f.Key)); while(fm.Length%4!=0) fw.Write((byte)0); data=data+f.Value.Length+15&~15L; }
		using(var o=new BinaryWriter(File.Create(path))){ uint p=0x28; o.Write(0x28u); foreach(var b in new[]{12L,dm.Length,nh*4L,fm.Length}){ o.Write(p); o.Write((uint)b); p+=(uint)b; } uint d=p+15&~15u; o.Write(d); o.Write(Bytes(dh)); o.Write(dm.ToArray()); o.Write(Bytes(fh)); o.Write(fm.ToArray()); foreach(var f in F){ while(o.BaseStream.Length%16!=0) o.Write((byte)0); o.Write(f.Value); } } }
}

public static class Program {
	public const int VERSION=1;      // must be the same as DATA_VERSION in the game
	public const string COPY="Finished game",NAME="WB3DS";
	public static bool De=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de";
	public static string T(string en,string de){ return De?de:en; }
	public static bool IsGame(string d){ return Directory.Exists(Path.Combine(d,"CommonRes"))&&File.Exists(Path.Combine(d,"Modules","Native","map.txt"))&&Directory.Exists(Path.Combine(d,"Textures")); }
	/// also accepts a folder inside of the game
	public static string Root(string d){ try{ for(var p=d.Length>0?new DirectoryInfo(d):null;p!=null;p=p.Parent) if(IsGame(p.FullName)) return p.FullName; }catch{} return d; }
	/// looks for the original in all Steam and GOG folders
	public static string Find(){
		var L=new List<string>(); foreach(var k in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath"}) try{ var s=Registry.GetValue(k.Split('|')[0],k.Split('|')[1],null) as string; if(s!=null) L.Add(s); }catch{}
		return Search(L); }
	public static string Search(List<string> L){
		foreach(var s in L.ToArray()) try{ foreach(Match m in Regex.Matches(File.ReadAllText(Path.Combine(s,"steamapps","libraryfolders.vdf")),"\"path\"\\s+\"([^\"]+)\"")) L.Add(m.Groups[1].Value.Replace(@"\\",@"\")); }catch{}
		var C=L.Select(s=>Path.Combine(s,"steamapps","common","MountBlade Warband")).ToList(); foreach(var r in new[]{@"C:\GOG Games",@"C:\Program Files (x86)\GOG Galaxy\Games",@"C:\Program Files (x86)",@"C:\Program Files"}) foreach(var n in new[]{"Mount and Blade - Warband","Mount & Blade Warband","Mount&Blade Warband"}) C.Add(Path.Combine(r,n));
		foreach(var c in C) try{ if(IsGame(c)) return c; }catch{} return ""; }
	/// SD card of a 3DS in this PC
	public static string Card(){ foreach(var d in DriveInfo.GetDrives()) try{ if(d.IsReady&&d.DriveType==DriveType.Removable&&Directory.Exists(Path.Combine(d.Name,"Nintendo 3DS"))) return d.Name; }catch{} return null; }
	/// where the finished files go: both next to each other in a folder, or to their places on an SD card
	public static string[] Files(string root,bool card){ return card?new[]{Path.Combine(root,"cias","WB3DS.cia"),Path.Combine(root,"3ds","wb3ds","wb3ds.3dsx")}:new[]{Path.Combine(root,"WB3DS.cia"),Path.Combine(root,"WB3DS.3dsx")}; }
	static byte[] Res(string n){ using(var i=Assembly.GetExecutingAssembly().GetManifestResourceStream(n)){ if(i==null) throw new Exception(T("This converter was built without the game.","Dieser Konverter wurde ohne das Spiel gebaut.")); var m=new MemoryStream(); i.CopyTo(m); return m.ToArray(); } }
	/// the empty games are inside of the converter; first everything is written under other names, so that a stop in between leaves no half files
	static void Finish(Conv c,string[] f){ string data=Path.Combine(Path.GetTempPath(),"wb3ds_"+System.Diagnostics.Process.GetCurrentProcess().Id+".tmp"); byte[] cia=Res("game.cia"),dsx=Res("game.3dsx"); foreach(var x in f) Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(x)));
		try{ RomFs.Write(data,c.Out); Pack.Cia(cia,data,f[0]+".tmp"); Pack.Dsx(dsx,data,f[1]+".tmp"); foreach(var x in f){ if(File.Exists(x)) File.Delete(x); File.Move(x+".tmp",x); } }finally{ foreach(var x in new[]{data,f[0]+".tmp",f[1]+".tmp"}) try{ if(File.Exists(x)) File.Delete(x); }catch{} } }
	/// the finished folder is next to the converter; on the desktop when that place would get lost (started inside of the zip) or is read-only
	public static string Place(){
		string dir=Path.GetDirectoryName(Application.ExecutablePath),tmp=Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\')+"\\"; bool ok=!(dir+"\\").StartsWith(tmp,StringComparison.OrdinalIgnoreCase);
		if(ok) try{ string t=Path.Combine(dir,"wb3ds_test.tmp"); File.WriteAllText(t,""); File.Delete(t); }catch{ ok=false; }
		return ok?Path.Combine(dir,COPY):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"WB3DS - "+COPY); }
	public static Conv Run(string game,string[] files,string only,Action<int,string> step){
		if(!IsGame(game)) throw new Exception(T("This is not the folder of Mount & Blade: Warband. It must contain CommonRes, Textures and Modules.","Das ist nicht der Ordner von Mount & Blade: Warband. Er muss CommonRes, Textures und Modules enthalten."));
		var po=new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Environment.ProcessorCount-(only==null&&step!=null?1:0))}; Func<string,bool> on=s=>only==null||only.Split(',').Contains(s);
		step(1,T("Reading the original files","Lese die Originaldateien")); var c=new Conv(new Data(game)); if(on("world")){ step(5,T("World map and names","Weltkarte und Namen")); c.World(); c.Figures(); }
		if(on("char")){ step(9,T("Characters","Figuren")); Parallel.ForEach(Tables.OUTFITS,po,o=>c.Outfit(o[0],o[1],o[2],o[3],o[4],o[5])); c.Woman(); c.Anims(Tables.CLIPS); var u=new HashSet<string>(); Parallel.ForEach(Tables.WEAPONS,po,x=>c.Weapon(x,u)); Parallel.ForEach(Tables.HORSES,po,x=>c.Horse(x)); foreach(var t in u) c.File_("w_"+t+".t3x",T3x.Make(c.D.Pic(t,512).Resize(512,512),T3x.ETC1,true)); }
		if(on("ui")){ step(16,T("Menus and letters","Menüs und Schrift")); c.Ui(); Parallel.ForEach(Tables.EVENTS,po,x=>c.Event(x)); }
		if(on("map")){ step(20,T("Battlefields","Schlachtfelder")); Maps(c,po); }
		if(on("items")||on("pics")){ step(30,T("Small pictures of all things","Kleine Bilder aller Dinge")); using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("own_icons.png")) c.Items(Img.FromStream(s)); }
		if(on("women")||on("pics")){ step(34,T("Portraits","Porträts")); int n=0; Parallel.For(0,192,po,i=>{ var a=c.WomanPic(i); c.Small("p_f"+i.ToString("000"),Ink.Draw(a,false)); step(34+Interlocked.Increment(ref n)*14/192,null); }); }
		if(on("places")||on("pics")){ step(48,T("Pictures of all 180 places (this takes the longest)","Bilder aller 180 Orte (das dauert am längsten)")); if(c.Clim==null) c.World(); int n=0; Parallel.For(0,180,po,i=>{ var a=c.PlacePic(i,c.Clim[i]); c.Small("p_l"+i.ToString("000"),Ink.Draw(a,true)); step(48+Interlocked.Increment(ref n)*37/180,null); }); }
		if(on("sound")){ step(86,T("Sounds and music","Klänge und Musik")); c.Sounds(); int n=0; Parallel.ForEach(Tables.MUSIC.Concat(new[]{new[]{"morgen",null,"24"}}),po,m=>{ c.Music(m[0],m[1],int.Parse(m[2])); step(87+Interlocked.Increment(ref n)*11/14,null); }); }
		if(files!=null){ step(98,T("Building WB3DS.cia and WB3DS.3dsx","Baue WB3DS.cia und WB3DS.3dsx")); c.File_("version.txt",Encoding.ASCII.GetBytes(VERSION.ToString())); Finish(c,files); }
		step(100,T("Done","Fertig")); return c; }
	static void Maps(Conv c,ParallelOptions po){
		double[] w={1,.98,.9},f1={.70,.76,.84,0}; var drop=new HashSet<string>("spr_cart rock spr_barrel spr_wheel grass spr_basket_a spr_sack spr_bench_tavern".Split(' ')); foreach(var a in new Action[]{
			()=>c.Map("plain","scn_village_1",240,"dry_grass","skybox_cloud_1",w,f1,false,null),()=>c.Map("desert","scn_village_94",220,"desert","skybox_clearday",new[]{1,.97,.88},new[]{.80,.77,.68,0},false,null),
			()=>c.Map("snow","scn_village_20",240,"snow","skybox_cloud_1",new[]{.93,.96,1},new[]{.76,.81,.88,0},false,null),()=>c.Map("arena","scn_town_1_arena",110,"ground_earth","skybox_sunset_1",new[]{1,.93,.82},new[]{.72,.62,.52,0},true,null),
			()=>c.Map("stadt","scn_town_6_center",150,"ground_village","skybox_cloud_1",new[]{1,.97,.9},f1,false,drop),()=>c.Map("burg","scn_castle_1_exterior",190,"dry_grass","skybox_cloud_1",w,f1,false,drop)}) a();
		foreach(var s in new[]{"skybox_cloud_1","skybox_clearday","skybox_sunset_1"}) c.Sky(s); foreach(var t in new[]{"ground_earth","stone","brick_wall","planks","planks_2","planks_3","stucco_5"}) if(!c.mtex.ContainsKey(t)) c.mtex[t]=false; Parallel.ForEach(c.mtex,po,t=>c.MapTex(t.Key,t.Value)); }
	[STAThread] public static int Main(string[] a){
		if(a.Length==0){ Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Win()); return 0; }
		// command line:  converter <folder of the original> [output folder] [parts for tests, e.g. world,char]
		try{ var t=DateTime.Now; Run(a[0],Files(a.Length>1?a[1]:COPY,false),a.Length>2?a[2]:null,(p,s)=>{ if(s!=null) Console.WriteLine("{0,3} %  {1,5:0.0} s  {2}",p,(DateTime.Now-t).TotalSeconds,s); }); return 0; }catch(Exception e){ Console.Error.WriteLine(e); return 1; } }
}

public class Win : Form {
	TextBox tb=new TextBox(),ot=new TextBox(); Button br=new Button(),bo=new Button(),go=new Button(); CheckBox sd=new CheckBox(); string card; ProgressBar pb=new ProgressBar(); Label st=new Label(),info=new Label(),l2=new Label(); static string T(string e,string d){ return Program.T(e,d); }
	public Win(){
		Text=Program.NAME+" Converter"; Font=new Font("Segoe UI",10); AutoScaleMode=AutoScaleMode.Dpi; ClientSize=new Size(620,424); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
		info.UseMnemonic=st.UseMnemonic=go.UseMnemonic=false; try{ Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath); }catch{} info.SetBounds(20,16,580,96); info.Text=T("This program makes "+Program.NAME+" for your 3DS from your own copy of Mount & Blade: Warband. Your copy is only read, never changed. It takes a few minutes and needs about 250 MB of space.\n\n1. Choose the folder of Mount & Blade: Warband.","Dieses Programm macht aus deiner eigenen Kopie von Mount & Blade: Warband "+Program.NAME+" für deinen 3DS. Deine Kopie wird nur gelesen und nie verändert. Das dauert ein paar Minuten und braucht etwa 250 MB Platz.\n\n1. Wähle den Ordner von Mount & Blade: Warband.");
		tb.SetBounds(20,118,460,28); tb.Text=Program.Find(); st.Text=tb.Text!=""?T("Found your copy. Just press Convert.","Deine Kopie wurde gefunden. Drücke einfach auf Umwandeln."):T("Your copy was not found by itself. In Steam: right-click the game > Manage > Browse local files shows the folder.","Deine Kopie wurde nicht von selbst gefunden. In Steam: Rechtsklick auf das Spiel > Verwalten > Lokale Dateien durchsuchen zeigt den Ordner."); br.SetBounds(490,116,110,30); br.Text=T("Browse ...","Suchen ..."); br.Click+=(s,e)=>{ using(var f=new FolderBrowserDialog{SelectedPath=tb.Text}) if(f.ShowDialog(this)==DialogResult.OK) tb.Text=f.SelectedPath; };
		l2.SetBounds(20,158,580,22); l2.Text=T("2. Choose where to save the finished game.","2. Wähle, wo das fertige Spiel gespeichert wird."); ot.SetBounds(20,182,460,28); ot.Text=Program.Place(); bo.SetBounds(490,180,110,30); bo.Text=br.Text;
		bo.Click+=(s,e)=>{ using(var f=new FolderBrowserDialog{SelectedPath=Directory.Exists(ot.Text)?ot.Text:Path.GetDirectoryName(Application.ExecutablePath),Description=T("Folder for WB3DS.cia and WB3DS.3dsx","Ordner für WB3DS.cia und WB3DS.3dsx")}) if(f.ShowDialog(this)==DialogResult.OK) ot.Text=f.SelectedPath; };
		sd.SetBounds(22,216,578,26); sd.CheckedChanged+=(s,e)=>{ ot.Enabled=bo.Enabled=!sd.Checked; }; Activated+=(s,e)=>{ if(go.Enabled) FindCard(); }; FindCard();
		go.SetBounds(20,250,580,42); go.Text=T("3. Convert","3. Umwandeln"); go.Click+=(s,e)=>Start(); pb.SetBounds(20,306,580,22); st.SetBounds(20,336,580,80); Controls.AddRange(new Control[]{info,tb,br,l2,ot,bo,sd,go,pb,st}); }
	/// putting it straight onto the SD card is only offered while one is in the PC, and never chosen by itself
	void FindCard(){ card=Program.Card(); sd.Enabled=card!=null; if(card==null) sd.Checked=false; sd.Text=card!=null?T("Or put it straight onto the SD card of my 3DS (drive ","Oder gleich auf die SD-Karte meines 3DS legen (Laufwerk ")+card+")":T("Or straight onto the SD card of my 3DS (no card in the PC)","Oder gleich auf die SD-Karte meines 3DS (keine Karte im PC)"); }
	void Start(){
		string game=Program.Root(tb.Text.Trim().Trim('"')); if(!Program.IsGame(game)){ MessageBox.Show(this,T("This is not the folder of Mount & Blade: Warband. It must contain CommonRes, Textures and Modules.","Das ist nicht der Ordner von Mount & Blade: Warband. Er muss CommonRes, Textures und Modules enthalten."),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning); return; }
		bool onCard=sd.Checked&&this.card!=null; string root; try{ root=onCard?this.card:Path.GetFullPath(ot.Text.Trim().Trim('"')); if(this.card!=null&&root.TrimEnd('\\')==this.card.TrimEnd('\\')) onCard=true; string t=Path.Combine(root,"wb3ds_test.tmp"); Directory.CreateDirectory(root); File.WriteAllText(t,""); File.Delete(t); }
		catch(Exception){ MessageBox.Show(this,T("The finished game cannot be saved in this folder. Please choose another one:\n","In diesem Ordner kann das fertige Spiel nicht gespeichert werden. Bitte wähle einen anderen:\n")+(onCard?this.card:ot.Text),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning); return; }
		try{ var di=new DriveInfo(Path.GetPathRoot(root)); if(di.AvailableFreeSpace<150L<<20){ MessageBox.Show(this,T("There is not enough free space in the chosen place. About 150 MB are needed.","Am gewählten Ort ist nicht genug Platz frei. Es werden etwa 150 MB gebraucht."),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning); return; } }catch{}
		string card=onCard?this.card:null;
		go.Enabled=br.Enabled=tb.Enabled=ot.Enabled=bo.Enabled=sd.Enabled=false; Log.Out=s=>{}; string last=""; var th=new Thread(()=>{ string err=null; try{ Program.Run(game,Program.Files(root,card!=null),null,(p,s)=>{ if(s!=null) last=s; BeginInvoke(new Action(()=>{ pb.Value=Math.Max(pb.Value,Math.Min(100,p)); st.Text=last; })); });  }catch(Exception e){ var x=e is AggregateException?e.InnerException:e; err=x.Message; try{ File.WriteAllText(Path.Combine(root,"converter_error.txt"),e+"\r\n\r\n"+string.Join("\r\n",Log.All)); }catch{} }
			BeginInvoke(new Action(()=>{ go.Enabled=br.Enabled=tb.Enabled=true; ot.Enabled=bo.Enabled=!sd.Checked; FindCard(); if(err!=null){ pb.Value=0; st.Text=T("It did not work: ","Das hat nicht geklappt: ")+err+T("\nDetails are in converter_error.txt. Please add that file to your report.","\nGenaueres steht in converter_error.txt. Bitte hänge die Datei an deine Meldung an."); return; }
				string own=T("The files contain your converted Warband data. They are only for yourself, please never share them.","Die Dateien enthalten deine umgewandelten Warband-Daten. Sie sind nur für dich, bitte gib sie niemals weiter.");
				string fbi=T("HOME Menu: open FBI, go to SD > cias > WB3DS.cia and install it. After that you can delete the .cia from the SD card.","HOME-Menü: öffne FBI, gehe zu SD > cias > WB3DS.cia und installiere sie. Danach kannst du die .cia von der SD-Karte löschen.");
				st.Text=card!=null?T("Done! WB3DS is on the SD card.","Fertig! WB3DS ist auf der SD-Karte."):T("Done! The finished game is in:\n","Fertig! Das fertige Spiel liegt in:\n")+root; if(card==null) try{ System.Diagnostics.Process.Start("explorer.exe","\""+root+"\""); }catch{}
				MessageBox.Show(this,(card!=null?T("Done! WB3DS is on the SD card. Choose one way to start it:\n\n- ","Fertig! WB3DS ist auf der SD-Karte. Wähle eine Art zu starten:\n\n- ")+fbi+T("\n\n- Homebrew Launcher: choose WB3DS. Nothing to install.","\n\n- Homebrew Launcher: wähle WB3DS. Nichts zu installieren."):
					T("Done! You only need ONE of these two files, each is the complete game:\n\n- WB3DS.cia for the HOME Menu: copy it to the folder \"cias\" on the SD card of your 3DS. Then open FBI, go to SD > cias > WB3DS.cia and install it.\n\n- WB3DS.3dsx for the Homebrew Launcher: copy it to the folder \"3ds\" on the SD card and start it there.","Fertig! Du brauchst nur EINE der zwei Dateien, jede ist das ganze Spiel:\n\n- WB3DS.cia für das HOME-Menü: kopiere sie in den Ordner \"cias\" auf der SD-Karte deines 3DS. Öffne dann FBI, gehe zu SD > cias > WB3DS.cia und installiere sie.\n\n- WB3DS.3dsx für den Homebrew Launcher: kopiere sie in den Ordner \"3ds\" auf der SD-Karte und starte sie dort."))+"\n\n"+own,Text,MessageBoxButtons.OK,MessageBoxIcon.Information); })); }); th.IsBackground=true; th.Start(); }
}
