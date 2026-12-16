using System;using System.Collections.Generic;using System.IO;using System.Linq;using TaskbarCal;
class Proves{static int bad=0;
static void N(string name,string now,bool exp){if(ClockHook.IsClockName(name,DateTime.Parse(now))!=exp){bad++;Console.WriteLine("FAIL rellotge "+name);}else Console.WriteLine("ok rellotge "+name);}
static void T(string n,bool got,bool exp){if(got!=exp){bad++;Console.WriteLine("FAIL "+n);}else Console.WriteLine("ok "+n);}
static string W(string body){return "BEGIN:VCALENDAR\r\nX-WR-CALNAME:prova\r\n"+body.Replace("\n","\r\n")+"\r\nEND:VCALENDAR\r\n";}
static void C(string n,string body,string from,string to,string exp){
 var o=Calendar.Parse(W(body)).Between(DateTime.Parse(from),DateTime.Parse(to)).OrderBy(x=>x.Start).Select(x=>x.AllDay?x.Start.ToString("MMdd")+"+"+(x.End-x.Start).Days:x.Start.ToString("MMdd HHmm"));
 var g=string.Join(",",o.ToArray()); if(g!=exp){bad++;Console.WriteLine("FAIL "+n+"\n got "+g+"\n exp "+exp);}else Console.WriteLine("ok "+n);}
static string E(string s){return "BEGIN:VEVENT\nUID:a\nSUMMARY:X\n"+s+"\nEND:VEVENT";}
// La versio d'App.cs (AssemblyVersion) ha de ser la mateixa al manifest, a app.rc, a app.res i a la primera del CHANGELOG
static void Versio(){
 string v=App.Version,root=AppDomain.CurrentDomain.BaseDirectory,dots=v+".0",commas=dots.Replace('.',',');
 var asm=typeof(App).Assembly.GetName().Version;
 T("versio: "+v+" (tres numeros, i el quart a 0)",System.Text.RegularExpressions.Regex.IsMatch(v,@"^\d+\.\d+\.\d+$")&&asm.Revision==0,true);
 Func<string,string> read=f=>{string p=Path.Combine(root,f);return File.Exists(p)?File.ReadAllText(p):"";};
 string man=read(@"src\app.manifest"),rc=read(@"src\app.rc"),log=read("CHANGELOG.md");
 T("versio: el manifest",man.Contains("<assemblyIdentity version=\""+dots+"\" name=\"TaskbarCal\"")&&man.Contains("level=\"asInvoker\""),true);
 T("versio: app.rc",rc.Contains("FILEVERSION "+commas)&&rc.Contains("PRODUCTVERSION "+commas)&&rc.Contains("\"FileVersion\", \""+v+"\"")&&rc.Contains("\"ProductVersion\", \""+v+"\""),true);
 var first=System.Text.RegularExpressions.Regex.Match(log,@"^## \[(\d+\.\d+\.\d+)\]",System.Text.RegularExpressions.RegexOptions.Multiline);
 T("versio: la primera del CHANGELOG",first.Success&&first.Groups[1].Value==v,true);
 // app.res: la que porta l'exe compilat (VS_FIXEDFILEINFO, els textos en UTF-16 i el manifest)
 string res=Path.Combine(root,@"src\app.res"); byte[] b=File.Exists(res)?File.ReadAllBytes(res):new byte[0];
 int at=-1; for(int i=0;i+4<=b.Length;i+=2) if(BitConverter.ToUInt32(b,i)==0xFEEF04BD){at=i;break;}
 Func<int,string> ver=o=>(BitConverter.ToUInt32(b,o)>>16)+"."+(BitConverter.ToUInt32(b,o)&0xFFFF)+"."+(BitConverter.ToUInt32(b,o+4)>>16)+"."+(BitConverter.ToUInt32(b,o+4)&0xFFFF);
 T("versio: app.res (numeros)",at>=0&&ver(at+8)==dots&&ver(at+16)==dots,true);
 string wide=System.Text.Encoding.Unicode.GetString(b,0,b.Length&~1),ascii=System.Text.Encoding.ASCII.GetString(b);
 Func<string,string,bool> pair=(k,val)=>System.Text.RegularExpressions.Regex.IsMatch(wide,k+"\0+"+System.Text.RegularExpressions.Regex.Escape(val)+"\0");
 T("versio: app.res (textos)",pair("FileVersion",v)&&pair("ProductVersion",v)&&pair("ProductName","TaskbarCal"),true);
 T("versio: app.res (manifest)",ascii.Contains("<assemblyIdentity version=\""+dots+"\" name=\"TaskbarCal\"")&&ascii.Contains("level=\"asInvoker\""),true);
}
static void Main(){
 string M="TZID=Europe/Madrid:";
 C("utc moodle",E("DTSTART:20261215T184000Z\nDTEND:20261215T184000Z"),"2026-12-15","2026-12-16","1215 1940");
 C("moodle mitjanit",E("DTSTART:20261216T230000Z\nDTEND:20261216T230000Z"),"2026-12-17","2026-12-18","1217 0000");
 C("setmanal canvi hora",E("DTSTART;"+M+"20261019T090000\nDTEND;"+M+"20261019T100000\nRRULE:FREQ=WEEKLY;COUNT=3"),"2026-10-01","2026-12-01","1019 0900,1026 0900,1102 0900");
 C("setmanal dl/dc until utc",E("DTSTART;"+M+"20261202T170000\nRRULE:FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20261214T160000Z"),"2026-12-01","2027-01-01","1202 1700,1207 1700,1209 1700,1214 1700");
 C("quinzenal",E("DTSTART;"+M+"20261201T100000\nRRULE:FREQ=WEEKLY;INTERVAL=2;BYDAY=TU"),"2026-12-10","2027-01-01","1215 1000,1229 1000");
 C("exdate",E("DTSTART;"+M+"20261201T100000\nRRULE:FREQ=DAILY;COUNT=4\nEXDATE;"+M+"20261202T100000"),"2026-12-01","2027-01-01","1201 1000,1203 1000,1204 1000");
 C("moguda i cancel.lada",E("DTSTART;"+M+"20261201T100000\nRRULE:FREQ=DAILY;COUNT=4")+"\n"+E("DTSTART;"+M+"20261202T180000\nRECURRENCE-ID;"+M+"20261202T100000")+"\n"+E("DTSTART;"+M+"20261203T100000\nRECURRENCE-ID:20261203T090000Z\nSTATUS:CANCELLED"),"2026-12-01","2027-01-01","1201 1000,1202 1800,1204 1000");
 C("tot el dia 3 dies",E("DTSTART;VALUE=DATE:20261224\nDTEND;VALUE=DATE:20261227"),"2026-12-26","2026-12-27","1224+3");
 C("tot el dia acabat",E("DTSTART;VALUE=DATE:20261224\nDTEND;VALUE=DATE:20261225"),"2026-12-25","2026-12-27","");
 C("aniversari anual",E("DTSTART;VALUE=DATE:20070315\nRRULE:FREQ=YEARLY"),"2026-01-01","2028-01-01","0315+1,0315+1");
 C("29 febrer",E("DTSTART;VALUE=DATE:20240229\nRRULE:FREQ=YEARLY"),"2025-01-01","2029-01-01","0229+1");
 C("dia 31",E("DTSTART;VALUE=DATE:20260131\nRRULE:FREQ=MONTHLY;COUNT=4"),"2026-01-01","2027-01-01","0131+1,0331+1,0531+1,0731+1");
 C("ultim divendres",E("DTSTART;"+M+"20261030T080000\nRRULE:FREQ=MONTHLY;BYDAY=-1FR"),"2026-10-01","2027-01-01","1030 0800,1127 0800,1225 0800");
 C("segon dimarts",E("DTSTART;"+M+"20261013T080000\nRRULE:FREQ=MONTHLY;BYDAY=2TU"),"2026-10-01","2027-01-01","1013 0800,1110 0800,1208 0800");
 C("ultim dia laborable",E("DTSTART;"+M+"20261030T080000\nRRULE:FREQ=MONTHLY;BYDAY=MO,TU,WE,TH,FR;BYSETPOS=-1"),"2026-10-01","2027-01-01","1030 0800,1130 0800,1231 0800");
 C("ultim dia mes",E("DTSTART;VALUE=DATE:20261031\nRRULE:FREQ=MONTHLY;BYMONTHDAY=-1"),"2026-10-01","2027-01-01","1031+1,1130+1,1231+1");
 C("tokio",E("DTSTART;TZID=Asia/Tokyo:20270405T090000\nDURATION:PT2H"),"2027-04-01","2027-04-10","0405 0200");
 C("creua mitjanit",E("DTSTART;"+M+"20261231T230000\nDTEND;"+M+"20270101T020000"),"2027-01-01","2027-01-02","1231 2300");
 C("alarma i plec",E("DTSTART:20261215T100000Z\nDESCRIPTION:una lin\n ia plegada\\, si\nBEGIN:VALARM\nTRIGGER:-PT10M\nDURATION:PT5M\nEND:VALARM"),"2026-12-15","2026-12-16","1215 1100");
 C("diari antic",E("DTSTART;"+M+"20100101T080000\nRRULE:FREQ=DAILY"),"2026-12-15","2026-12-17","1215 0800,1216 0800");
 C("linia trencada",E("DTSTART:20261215T100000Z\nEXDATE:xx"),"2026-12-15","2026-12-16","1215 1100");
 try{Calendar.Parse("<html>login</html>");bad++;Console.WriteLine("FAIL html");}catch(FormatException){Console.WriteLine("ok html");}
 N("Reloj 18:05:13 \u200e15/\u200e12/\u200e2026","2026-12-15 18:05",true);N("Clock 6:05 PM 12/15/2026","2026-12-15 18:05",true);N("12:30 a. m.","2026-12-15 00:30",true);
 N("Rellotge 9.04","2026-12-15 09:05",true);N("Batería: 87 %, quedan 2:30","2026-12-15 18:05",false);N("Red IRTA Acceso a Internet","2026-12-15 18:05",false);N("Mostrar iconos ocultos","2026-12-15 18:05",false);N(null,"2026-12-15 18:05",false);
 // Versio installada (carpeta fixa) o de prova (qualsevol altra)
 string L=@"C:\Users\usuari\AppData\Local",F=L+@"\Programs\TaskbarCal\";
 T("installada",Install.IsInstalled(F+"TaskbarCal.exe",L),true);
 T("installada majuscules",Install.IsInstalled(@"c:\users\USUARI\appdata\local\PROGRAMS\taskbarcal\TASKBARCAL.EXE",L),true);
 T("installada amb ..",Install.IsInstalled(F+@"vell\..\TaskbarCal.exe",L),true);
 T("installada amb /",Install.IsInstalled((F+"TaskbarCal.exe").Replace('\\','/'),L),true);
 T("prova temporal",Install.IsInstalled(L+@"\Temp\TaskbarCal\TaskbarCal.exe",L),false);
 T("prova escriptori",Install.IsInstalled(@"C:\Users\usuari\Desktop\TaskbarCal\TaskbarCal.exe",L),false);
 T("prova carpeta de dades",Install.IsInstalled(L+@"\TaskbarCal\TaskbarCal.exe",L),false);
 T("prova carpeta semblant",Install.IsInstalled(L+@"\Programs\TaskbarCal2\TaskbarCal.exe",L),false);
 T("prova subcarpeta",Install.IsInstalled(F+@"vell\TaskbarCal.exe",L),false);
 T("prova un altre nom",Install.IsInstalled(F+"TaskbarCal (2).exe",L),false);
 T("prova un altre usuari",Install.IsInstalled(F+"TaskbarCal.exe",@"C:\Users\altre\AppData\Local"),false);
 T("prova sense cami",Install.IsInstalled(null,L)||Install.IsInstalled("",L),false);
 T("dades installada",Install.DataFolder(L,false)==L+@"\TaskbarCal"&&Install.RegKey(false)==@"Software\TaskbarCal",true);
 T("dades prova",Install.DataFolder(L,true)==L+@"\TaskbarCal-prova"&&Install.RegKey(true)==@"Software\TaskbarCal-prova",true);
 T("l'exe antic no es la versio installada",Install.IsInstalled(L+@"\Programs\G2WCalendar\CalendariBarra.exe",L),false);
 T("dades antigues",Install.OldDataFolder(L)==L+@"\CalendariBarra"&&Install.OldRegKey==@"Software\CalendariBarra",true);
 T("inici automatic",Install.RunKey==@"Software\Microsoft\Windows\CurrentVersion\Run"&&Install.RunName=="TaskbarCal"&&Install.OldRunName=="CalendariBarra"&&Install.RunValue(F+"TaskbarCal.exe")=="\""+F+"TaskbarCal.exe\" --segon-pla",true);
 T("proves.exe es de prova",Install.Test&&Install.Tag==" (prova)"&&Store.Folder==Install.DataFolder(Install.Local,true),true);
 T("prova sense inici automatic",App.AutoStart,false);
 // A partir d'aqui, res no s'escriu a la carpeta real de la versio de prova
 string realTest=Store.Folder; Store.Folder=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-dades-"+Guid.NewGuid().ToString("N"));
 T("les proves no fan servir la carpeta real",!string.Equals(Store.Folder,realTest,StringComparison.OrdinalIgnoreCase),true);
 int longest=0; for(DateTime d=new DateTime(2026,1,1);d.Year==2026;d=d.AddDays(1)) longest=Math.Max(longest,("TaskbarCal · "+Cat.Up(Cat.Day(d))+" (prova)").Length);
 T("el text de la icona hi cap ("+longest+" de 63)",longest<=63,true);
 T("user-agent amb el nom nou i la versio",G.UserAgent=="TaskbarCal/"+App.Version,true);
 Versio();
 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N")),bona=Path.Combine(tmp,"bona"),prova=Path.Combine(tmp,"prova");
 try{
  Directory.CreateDirectory(bona);
  File.WriteAllText(Path.Combine(bona,"google.url"),"g");File.WriteAllText(Path.Combine(bona,"google.cau"),"c");File.WriteAllText(Path.Combine(bona,"moodle.url.tmp"),"t");
  T("copia el primer cop",Install.CopyLinks(bona,prova),true);
  T("copia els enllacos",File.Exists(Path.Combine(prova,"google.url"))&&File.ReadAllText(Path.Combine(prova,"google.url"))=="g",true);
  T("no copia res mes",Directory.GetFiles(prova).Length==1,true);
  T("no toca la bona",Directory.GetFiles(bona).Length==3&&File.ReadAllText(Path.Combine(bona,"google.url"))=="g",true);
  File.WriteAllText(Path.Combine(bona,"google.url"),"nou");File.WriteAllText(Path.Combine(prova,"google.url"),"meu");
  T("el segon cop no copia",Install.CopyLinks(bona,prova),false);
  T("conserva els de prova",File.ReadAllText(Path.Combine(prova,"google.url"))=="meu",true);
  T("sense versio bona",Install.CopyLinks(Path.Combine(tmp,"no-hi-es"),Path.Combine(tmp,"buida"))&&Directory.GetFiles(Path.Combine(tmp,"buida")).Length==0,true);
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}
 Migracio();
 Google();
 Downloads();
 DllPaths();
 try{if(Directory.Exists(Store.Folder))Directory.Delete(Store.Folder,true);}catch(Exception){}
 Console.WriteLine(bad==0?"TOT OK":"ERRORS "+bad);}

// ---- Pas des de la versio antiga (CalendariBarra): carpetes temporals, registre fals i dades inventades ----
class FakeReg:Reg{
 public readonly Dictionary<string,Dictionary<string,KeyValuePair<object,Microsoft.Win32.RegistryValueKind>>> K=new Dictionary<string,Dictionary<string,KeyValuePair<object,Microsoft.Win32.RegistryValueKind>>>(StringComparer.OrdinalIgnoreCase);
 public bool FailSet;
 Dictionary<string,KeyValuePair<object,Microsoft.Win32.RegistryValueKind>> Key(string k,bool make){Dictionary<string,KeyValuePair<object,Microsoft.Win32.RegistryValueKind>> d;if(!K.TryGetValue(k,out d)&&make){d=new Dictionary<string,KeyValuePair<object,Microsoft.Win32.RegistryValueKind>>(StringComparer.OrdinalIgnoreCase);K[k]=d;}return d;}
 public override string[] Names(string k){var d=Key(k,false);return d==null?null:d.Keys.ToArray();}
 public override object Get(string k,string n){var d=Key(k,false);KeyValuePair<object,Microsoft.Win32.RegistryValueKind> v;return d!=null&&d.TryGetValue(n,out v)?v.Key:null;}
 public override Microsoft.Win32.RegistryValueKind Kind(string k,string n){var d=Key(k,false);KeyValuePair<object,Microsoft.Win32.RegistryValueKind> v;return d!=null&&d.TryGetValue(n,out v)?v.Value:Microsoft.Win32.RegistryValueKind.Unknown;}
 public override void Set(string k,string n,object v,Microsoft.Win32.RegistryValueKind kind){if(FailSet)throw new UnauthorizedAccessException();Key(k,true)[n]=new KeyValuePair<object,Microsoft.Win32.RegistryValueKind>(v,kind);}
 public override void Delete(string k,string n){var d=Key(k,false);if(d!=null)d.Remove(n);}
}
static readonly string[] OldData={"google.url","https://exemple.invalid/google.ics","moodle.url","https://moodle.exemple.invalid/calendar/export.ics","google.cau","BEGIN:VCALENDAR (copia inventada)","gclient.dat","{\"installed\":{\"client_id\":\"inventat\"}}","gtoken.dat","{\"refresh_token\":\"1//inventat\"}","gcal.cau","{\"inventat\":1}"};
static string OldExe(string local){return Path.Combine(local,@"Programs\G2WCalendar\CalendariBarra.exe");}
/// Una carpeta temporal que fa de %LOCALAPPDATA%, amb dades de la versio antiga, i un registre fals amb la seva configuracio
static FakeReg OldInstall(string local,bool autostart){
 string old=Install.OldDataFolder(local);
 for(int i=0;i<OldData.Length;i+=2)Vault.Write(old,OldData[i],OldData[i+1]);
 var r=new FakeReg();
 r.Set(Install.OldRegKey,"ClicRellotge",0,Microsoft.Win32.RegistryValueKind.DWord);
 r.Set(Install.RunKey,"UnaAltraApp","\"C:\\x.exe\"",Microsoft.Win32.RegistryValueKind.String);
 if(autostart)r.Set(Install.RunKey,Install.OldRunName,Install.RunValue(OldExe(local)),Microsoft.Win32.RegistryValueKind.String);
 return r;}
static Dictionary<string,byte[]> Snapshot(string dir){var d=new Dictionary<string,byte[]>();if(Directory.Exists(dir))foreach(string f in Directory.GetFiles(dir))d[Path.GetFileName(f)]=File.ReadAllBytes(f);return d;}
static bool SameFiles(Dictionary<string,byte[]> a,Dictionary<string,byte[]> b){return a.Count==b.Count&&a.All(x=>b.ContainsKey(x.Key)&&b[x.Key].SequenceEqual(x.Value));}
static bool AllCopied(string local){string to=Install.DataFolder(local,false);for(int i=0;i<OldData.Length;i+=2)if(Vault.Read(to,OldData[i])!=OldData[i+1])return false;return File.Exists(Path.Combine(to,Migration.Marker));}
static string NewExe(string local){return Install.ExePath(local);}

static void Migracio(){
 string root=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 int n=0; Func<string> Local=()=>Path.Combine(root,"local"+(n++));
 T("la llista de fitxers inclou els de Google",Migration.Files.Contains(GoogleAccount.ClientFile)&&Migration.Files.Contains(GoogleAccount.TokenFile)&&Migration.Files.Contains(GoogleCal.CacheFile),true);
 try{
  // Completa
  string L=Local(); var r=OldInstall(L,true); var before=Snapshot(Install.OldDataFolder(L));
  T("migracio: copia",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied,true);
  T("migracio: enllacos, copies, client i permis es llegeixen",AllCopied(L),true);
  T("migracio: no copia cap altre fitxer",Directory.GetFiles(Install.DataFolder(L,false)).Length==OldData.Length/2+1,true);
  T("migracio: configuracio copiada",Equals(r.Get(Install.RegKey(false),"ClicRellotge"),0)&&r.Kind(Install.RegKey(false),"ClicRellotge")==Microsoft.Win32.RegistryValueKind.DWord,true);
  T("migracio: les dades antigues no es toquen",SameFiles(before,Snapshot(Install.OldDataFolder(L)))&&Equals(r.Get(Install.OldRegKey,"ClicRellotge"),0),true);
  T("migracio: no queda la carpeta de treball",!Directory.Exists(Install.DataFolder(L,false)+".migracio"),true);
  T("migracio: el segon cop no fa res",Migration.Run(L,r,NewExe(L))==Migration.Result.Done,true);
  foreach(string f in Directory.GetFiles(Install.DataFolder(L,false),"*.url"))File.Delete(f);
  T("migracio: si despres s'esborren els enllacos, no tornen",Migration.Run(L,r,NewExe(L))==Migration.Result.Done&&Directory.GetFiles(Install.DataFolder(L,false),"*.url").Length==0,true);

  // Inici automatic activat: el nou s'activa i nomes es treu l'antic
  T("inici automatic: el nou apunta a TaskbarCal",Equals(r.Get(Install.RunKey,Install.RunName),Install.RunValue(NewExe(L))),true);
  T("inici automatic: l'antic ja no hi es",r.Get(Install.RunKey,Install.OldRunName)==null,true);
  T("inici automatic: els altres programes no es toquen",Equals(r.Get(Install.RunKey,"UnaAltraApp"),"\"C:\\x.exe\""),true);
  // Desactivat: no s'activa
  L=Local(); r=OldInstall(L,false);
  T("inici automatic desactivat: migra igualment",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&AllCopied(L),true);
  T("inici automatic desactivat: es queda desactivat",r.Get(Install.RunKey,Install.RunName)==null&&r.Get(Install.RunKey,Install.OldRunName)==null&&r.Names(Install.RunKey).Length==1,true);
  // Si no es pot desar el nou, l'antic es queda
  L=Local(); r=OldInstall(L,true); r.FailSet=true;
  T("registre de nomes lectura: falla sense deixar res a mitges",Migration.Run(L,r,NewExe(L))==Migration.Result.Failed&&!Directory.Exists(Install.DataFolder(L,false)),true);
  T("inici automatic: si no es pot activar el nou, l'antic es queda",r.Get(Install.RunKey,Install.OldRunName)!=null&&r.Get(Install.RunKey,Install.RunName)==null,true);

  // Sense dades antigues
  L=Local(); r=new FakeReg();
  T("sense dades antigues: no fa res",Migration.Run(L,r,NewExe(L))==Migration.Result.Nothing&&!Directory.Exists(Install.DataFolder(L,false))&&r.K.Count==0,true);
  // Nomes la configuracio antiga, sense carpeta
  L=Local(); r=new FakeReg(); r.Set(Install.OldRegKey,"ClicRellotge",0,Microsoft.Win32.RegistryValueKind.DWord);
  T("nomes configuracio antiga: la copia",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&Equals(r.Get(Install.RegKey(false),"ClicRellotge"),0),true);

  // Dades noves que ja existeixen: no es trepitgen
  L=Local(); r=OldInstall(L,true); Vault.Write(Install.DataFolder(L,false),"google.url","https://exemple.invalid/meu.ics");
  r.Set(Install.RegKey(false),"ClicRellotge",1,Microsoft.Win32.RegistryValueKind.DWord);
  T("dades noves: no copia res",Migration.Run(L,r,NewExe(L))==Migration.Result.Kept,true);
  T("dades noves: conserva les seves",Vault.Read(Install.DataFolder(L,false),"google.url")=="https://exemple.invalid/meu.ics"&&Vault.Read(Install.DataFolder(L,false),"gtoken.dat")==null&&Equals(r.Get(Install.RegKey(false),"ClicRellotge"),1),true);
  T("dades noves: el segon cop tampoc",Migration.Run(L,r,NewExe(L))==Migration.Result.Done,true);
  T("dades noves: l'inici automatic tambe passa al nou",Equals(r.Get(Install.RunKey,Install.RunName),Install.RunValue(NewExe(L)))&&r.Get(Install.RunKey,Install.OldRunName)==null,true);
  // Carpeta nova buida i un valor de configuracio nou que ja hi era
  L=Local(); r=OldInstall(L,false); Directory.CreateDirectory(Install.DataFolder(L,false)); r.Set(Install.RegKey(false),"ClicRellotge",1,Microsoft.Win32.RegistryValueKind.DWord);
  T("carpeta nova buida: copia",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&AllCopied(L),true);
  T("carpeta nova buida: el valor nou no es trepitja",Equals(r.Get(Install.RegKey(false),"ClicRellotge"),1),true);

  // Interrompuda a mig fer: la carpeta nova queda igual i es pot repetir
  foreach(string at in new[]{"copiat gtoken.dat","registre","abans d'acabar"}){
   L=Local(); r=OldInstall(L,true); before=Snapshot(Install.OldDataFolder(L)); string step=at;
   Migration.Step=(s,w)=>{if(s==step)throw new IOException("tallat");};
   var res=Migration.Run(L,r,NewExe(L)); Migration.Step=null;
   T("interrompuda ("+at+"): falla sense deixar res a mitges",res==Migration.Result.Failed&&!Directory.Exists(Install.DataFolder(L,false))&&!Directory.Exists(Install.DataFolder(L,false)+".migracio"),true);
   T("interrompuda ("+at+"): les dades antigues no es toquen",SameFiles(before,Snapshot(Install.OldDataFolder(L))),true);
   T("interrompuda ("+at+"): es pot repetir",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&AllCopied(L),true);
  }
  // Tallada de cop (l'ordinador s'apaga): queda la carpeta de treball a mitges
  L=Local(); r=OldInstall(L,false); string work=Install.DataFolder(L,false)+".migracio";
  Directory.CreateDirectory(work); File.WriteAllText(Path.Combine(work,"google.url"),"a mitges"); File.WriteAllText(Path.Combine(work,"brossa.tmp"),"x");
  T("tallada de cop: es torna a fer sencera",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&AllCopied(L)&&!File.Exists(Path.Combine(Install.DataFolder(L,false),"brossa.tmp"))&&!Directory.Exists(work),true);
  // La copia no es pot llegir: no es dona per bona
  L=Local(); r=OldInstall(L,false);
  Migration.Step=(s,w)=>{if(s=="copiat gtoken.dat")File.WriteAllBytes(Path.Combine(w,"gtoken.dat"),new byte[]{1,2,3});};
  var bad1=Migration.Run(L,r,NewExe(L)); Migration.Step=null;
  T("copia illegible: no es dona per bona",bad1==Migration.Result.Failed&&!Directory.Exists(Install.DataFolder(L,false)),true);
  T("copia illegible: el cop seguent va be",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&AllCopied(L),true);
  // Un fitxer antic illegible: es deixa, i la resta es copia
  L=Local(); r=OldInstall(L,false); File.WriteAllBytes(Path.Combine(Install.OldDataFolder(L),"extra.url"),new byte[]{9,9,9,9});
  T("fitxer antic illegible: la resta es copia",Migration.Run(L,r,NewExe(L))==Migration.Result.Copied&&AllCopied(L),true);
  T("fitxer antic illegible: no es copia",!File.Exists(Path.Combine(Install.DataFolder(L,false),"extra.url"))&&File.Exists(Path.Combine(Install.OldDataFolder(L),"extra.url")),true);

  // Versio de prova: mai no migra ni toca les dades bones ni l'inici automatic
  L=Local(); r=OldInstall(L,true); before=Snapshot(Install.OldDataFolder(L));
  Install.Prepare(true,L,r,Path.Combine(L,@"Escriptori\TaskbarCal.exe"));
  T("prova: no migra",!Directory.Exists(Install.DataFolder(L,false))&&r.Names(Install.RegKey(false))==null,true);
  T("prova: no toca l'inici automatic",r.Get(Install.RunKey,Install.OldRunName)!=null&&r.Get(Install.RunKey,Install.RunName)==null,true);
  T("prova: sense versio nova, copia els enllacos de l'antiga",Vault.Read(Install.DataFolder(L,true),"google.url")==OldData[1]&&Vault.Read(Install.DataFolder(L,true),"gtoken.dat")==null&&Equals(r.Get(Install.RegKey(true),"ClicRellotge"),0),true);
  T("prova: les dades antigues no es toquen",SameFiles(before,Snapshot(Install.OldDataFolder(L)))&&Equals(r.Get(Install.OldRegKey,"ClicRellotge"),0),true);
  L=Local(); r=OldInstall(L,false); Vault.Write(Install.DataFolder(L,false),"moodle.url","https://exemple.invalid/nou.ics"); r.Set(Install.RegKey(false),"ClicRellotge",1,Microsoft.Win32.RegistryValueKind.DWord);
  var newBefore=Snapshot(Install.DataFolder(L,false));
  Install.Prepare(true,L,r,Path.Combine(L,@"Escriptori\TaskbarCal.exe"));
  T("prova: amb versio nova, copia els seus enllacos",Vault.Read(Install.DataFolder(L,true),"moodle.url")=="https://exemple.invalid/nou.ics"&&Vault.Read(Install.DataFolder(L,true),"google.url")==null&&Equals(r.Get(Install.RegKey(true),"ClicRellotge"),1),true);
  T("prova: la versio nova no es toca",SameFiles(newBefore,Snapshot(Install.DataFolder(L,false)))&&!File.Exists(Path.Combine(Install.DataFolder(L,false),Migration.Marker)),true);
  // La versio installada si que migra amb Prepare
  L=Local(); r=OldInstall(L,true);
  Install.Prepare(false,L,r,NewExe(L));
  T("installada: Prepare migra",AllCopied(L)&&r.Get(Install.RunKey,Install.OldRunName)==null,true);

  // Nomes es tanquen els processos que son realment aquesta app
  T("producte: TaskbarCal i l'antiga",App.IsOurs("TaskbarCal")&&App.IsOurs("Calendari a la barra"),true);
  T("producte: un altre programa no",App.IsOurs(null)||App.IsOurs("")||App.IsOurs("Calendari")||App.IsOurs("taskbarcal"),false);
 }finally{Migration.Step=null;try{Directory.Delete(root,true);}catch(Exception){}}
}

// ---- Descarrega dels iCal: un servidor fals a 127.0.0.1 (l'unic http que es permet) ----
class Srv{
 readonly System.Net.Sockets.TcpListener l; public readonly int Port; readonly Func<string,byte[]> handle; public int Hits;
 public Srv(Func<string,byte[]> h){handle=h;l=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);l.Start();Port=((System.Net.IPEndPoint)l.LocalEndpoint).Port;new System.Threading.Thread(Run){IsBackground=true}.Start();}
 public string Url(string path){return "http://127.0.0.1:"+Port+path;}
 void Run(){
  while(true){
   System.Net.Sockets.TcpClient c;
   try{c=l.AcceptTcpClient();}catch(Exception){return;}
   using(c){try{
    var s=c.GetStream(); var head=new List<byte>(); var one=new byte[1];
    while(head.Count<16384&&s.Read(one,0,1)==1){head.Add(one[0]);int n=head.Count;if(n>=4&&head[n-4]=='\r'&&head[n-3]=='\n'&&head[n-2]=='\r'&&head[n-1]=='\n')break;}
    string line=System.Text.Encoding.ASCII.GetString(head.ToArray()).Split('\n')[0];
    System.Threading.Interlocked.Increment(ref Hits);
    byte[] r=handle(line.Split(' ')[1]); s.Write(r,0,r.Length); s.Flush(); c.Client.Shutdown(System.Net.Sockets.SocketShutdown.Send);
   }catch(Exception){}}
  }}
 public void Stop(){try{l.Stop();}catch(Exception){}}
}
static byte[] Resp(int code,string headers,byte[] body){
 var h=System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 "+code+" X\r\nContent-Length: "+body.Length+"\r\nConnection: close\r\n"+headers+"\r\n");
 var all=new byte[h.Length+body.Length];Buffer.BlockCopy(h,0,all,0,h.Length);Buffer.BlockCopy(body,0,all,h.Length,body.Length);return all;}
static byte[] Go(string where){return Resp(302,"Location: "+where+"\r\n",new byte[0]);}
static readonly byte[] Ics=System.Text.Encoding.UTF8.GetBytes(W(E("DTSTART:20261215T100000Z")));
static string Fails(string url){try{Store.Download(url);return null;}catch(IOException ex){return ex.Message;}catch(FormatException ex){return ex.Message;}catch(Exception ex){return "INESPERAT "+ex.GetType().Name;}}
static void Downloads(){
 const string Secret="secret-NoEsPotVeure0123";
 var big=new byte[Store.MaxBytes+1]; for(int i=0;i<big.Length;i++)big[i]=(byte)'A';
 byte[] gz; using(var ms=new MemoryStream()){using(var z=new System.IO.Compression.GZipStream(ms,System.IO.Compression.CompressionMode.Compress,true))z.Write(big,0,big.Length);gz=ms.ToArray();}
 Srv srv=null;
 srv=new Srv(path=>{
  if(path.StartsWith("/ok"))return Resp(200,"Content-Type: text/calendar\r\n",Ics);
  if(path.StartsWith("/https"))return Go("https://127.0.0.1:1/"+Secret);
  if(path.StartsWith("/http"))return Go("http://example.invalid/"+Secret+".ics");
  if(path.StartsWith("/fitxer"))return Go("file:///C:/Windows/win.ini");
  if(path.StartsWith("/cadena"))return Go(path.Substring(7)=="4"?"/ok":"/cadena"+(int.Parse(path.Substring(7))+1));
  if(path.StartsWith("/bucle"))return Go("/bucle");
  if(path.StartsWith("/gran"))return Resp(200,"",big);
  if(path.StartsWith("/gzip"))return Resp(200,"Content-Encoding: gzip\r\n",gz);
  if(path.StartsWith("/sense"))return Resp(302,"",new byte[0]);
  if(path.StartsWith("/404"))return Resp(404,"",new byte[0]);
  return Resp(500,"",System.Text.Encoding.UTF8.GetBytes(Secret));});
 try{
  T("baixa un calendari",Store.Download(srv.Url("/ok/"+Secret+".ics")).Contains("BEGIN:VCALENDAR"),true);
  string m=Fails(srv.Url("/http/"+Secret+".ics"));
  T("redireccio a http no se segueix",m=="El servidor ha redirigit l'enllaç a una adreça que no és https",true);
  T("redireccio a un fitxer no se segueix",Fails(srv.Url("/fitxer"))=="El servidor ha redirigit l'enllaç a una adreça que no és https",true);
  int before=srv.Hits; T("5 redireccions se segueixen",Store.Download(srv.Url("/cadena0")).Contains("BEGIN:VCALENDAR")&&srv.Hits-before==6,true);
  before=srv.Hits; m=Fails(srv.Url("/bucle"));
  T("massa redireccions",m=="El servidor ha redirigit l'enllaç massa vegades"&&srv.Hits-before==Store.MaxRedirects+1,true);
  T("resposta massa gran",Fails(srv.Url("/gran"))==Store.TooBig,true);
  T("massa gran un cop descomprimida",gz.Length<Store.MaxBytes/100&&Fails(srv.Url("/gzip"))==Store.TooBig,true);
  T("redireccio sense adreca",Fails(srv.Url("/sense"))=="El servidor ha redirigit l'enllaç a una adreça que no és vàlida",true);
  // Cap missatge d'error porta l'enllac (ni l'adreca, ni el port, ni el tros secret)
  var msgs=new List<string>{Fails(srv.Url("/error/"+Secret+".ics")),Fails(srv.Url("/404/"+Secret+".ics")),Fails(srv.Url("/http/"+Secret)),Fails(srv.Url("/https/"+Secret)),Fails(srv.Url("/bucle/"+Secret)),Fails(srv.Url("/gran/"+Secret)),
   Fails("ftp://127.0.0.1/"+Secret),Fails("http://example.invalid/"+Secret+".ics"),Fails("https://calendar.google.com/"+Secret)};
  srv.Stop();
  msgs.Add(Fails(srv.Url("/"+Secret+".ics"))); // el port ja és tancat
  T("cap error porta l'enllac",msgs.All(x=>x!=null&&!x.Contains(Secret)&&!x.Contains("127.0.0.1")&&!x.Contains(srv.Port.ToString())&&!x.Contains("example")&&!x.Contains("cadena")&&!x.Contains("bucle")&&!x.StartsWith("INESPERAT")),true);
  T("error del servidor",msgs[0]=="El servidor ha respost amb un error (500)"&&msgs[1]=="L'enllaç ja no és vàlid",true);
  T("sense connexio",msgs[msgs.Count-1]==G.Offline,true);
  string err; T("fetch no porta l'enllac",Store.Fetch("prova-inexistent",srv.Url("/"+Secret),out err)==null&&err==G.Offline,true);
 }finally{srv.Stop();}
 // Respostes de Google: tambe tenen limit
 Throws<UserIOException>("resposta de Google massa gran",()=>Store.ReadLimited(new MemoryStream(new byte[GoogleHttp.MaxBytes+1]),GoogleHttp.MaxBytes,GoogleHttp.TooBig));
 T("resposta de Google al limit",Store.ReadLimited(new MemoryStream(new byte[GoogleHttp.MaxBytes]),GoogleHttp.MaxBytes,GoogleHttp.TooBig).Length==GoogleHttp.MaxBytes,true);
 T("treu la marca bom",Store.ReadLimited(new MemoryStream(new byte[]{0xEF,0xBB,0xBF,(byte)'B'}),10,"x")=="B",true);
}

// ---- Les DLL de Windows nomes es carreguen de System32 ----
static void DllPaths(){
 var asm=typeof(Store).Assembly;
 var a=(System.Runtime.InteropServices.DefaultDllImportSearchPathsAttribute)Attribute.GetCustomAttribute(asm,typeof(System.Runtime.InteropServices.DefaultDllImportSearchPathsAttribute));
 T("dll nomes de system32",a!=null&&a.Paths==System.Runtime.InteropServices.DllImportSearchPath.System32,true);
 var flags=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
 int n=0; var failed=new List<string>();
 foreach(Type t in asm.GetTypes())foreach(var mi in t.GetMethods(flags)){
  if((mi.Attributes&System.Reflection.MethodAttributes.PinvokeImpl)==0)continue;
  n++; try{System.Runtime.InteropServices.Marshal.Prelink(mi);}catch(Exception ex){failed.Add(t.Name+"."+mi.Name+" "+ex.GetType().Name);}}
 foreach(string f in failed)Console.WriteLine("   no es carrega: "+f);
 T("totes les dll es carreguen de system32 ("+n+")",n>20&&failed.Count==0,true);
}

// ---- Google: sense connectar-se a Google, amb dades inventades ----
static readonly string FakeId="123456789012-abcdefghijklmnop0123456789abcdef.apps.googleusercontent.com";
static string ClientJson(string type,string id,string secret){return "{\""+type+"\":{\"client_id\":\""+id+"\",\"project_id\":\"prova\",\"auth_uri\":\"https://accounts.google.com/o/oauth2/auth\",\"token_uri\":\"https://oauth2.googleapis.com/token\",\"client_secret\":\""+secret+"\",\"redirect_uris\":[\"http://localhost\"]}}";}
static void Throws<X>(string n,Action a) where X:Exception{try{a();bad++;Console.WriteLine("FAIL "+n+" (no ha fallat)");}catch(X){Console.WriteLine("ok "+n);}catch(Exception ex){bad++;Console.WriteLine("FAIL "+n+" ("+ex.GetType().Name+")");}}
static HttpReply R(int st,string body){return new HttpReply{Status=st,Body=body};}
static Dictionary<string,object> Item(string json){return Json.Obj(json);}
static string Show(Occ o){return o.AllDay?o.Start.ToString("MMdd")+"+"+(o.End-o.Start).Days:o.Start.ToString("MMdd HHmm")+"-"+o.End.ToString("MMdd HHmm");}

static void Google(){
 // PKCE: l'exemple de l'apendix B de l'RFC 7636
 T("pkce rfc 7636",Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk")=="E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM",true);
 string v=Pkce.Verifier();
 T("pkce verifier 43 caracters url",v.Length==43&&v.All(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_')&&v!=Pkce.Verifier(),true);
 string au=GoogleLogin.AuthUri(FakeId,"http://127.0.0.1:50123/","CHAL","ESTAT");
 T("adreca d'autoritzacio",au.StartsWith("https://accounts.google.com/o/oauth2/v2/auth?")&&au.Contains("code_challenge=CHAL")&&au.Contains("code_challenge_method=S256")&&au.Contains("state=ESTAT")
   &&au.Contains("scope="+Uri.EscapeDataString(G.Scope))&&au.Contains("redirect_uri="+Uri.EscapeDataString("http://127.0.0.1:50123/"))&&au.Contains("access_type=offline"),true);
 T("nomes un permis",G.Scope=="https://www.googleapis.com/auth/calendar.events.owned"&&!au.Contains("include_granted_scopes"),true);
 T("adreces fixes i https",G.Allowed(G.TokenUrl)&&G.Allowed(G.RevokeUrl)&&G.Allowed(G.EventsUrl)&&!G.Allowed("http://oauth2.googleapis.com/token")&&!G.Allowed("https://example.com/token")&&!G.Allowed("https://oauth2.googleapis.com:8443/token"),true);
 Throws<InvalidOperationException>("no envia res fora de google",()=>GoogleHttp.Send("GET","https://example.com/",null,"x"));

 // Resposta del navegador a 127.0.0.1
 string code;
 T("resposta bona",GoogleLogin.Parse("GET /?state=ESTAT&code=4%2F0Abc-def&scope="+Uri.EscapeDataString(G.Scope)+" HTTP/1.1","ESTAT",out code)==Reply.Code&&code=="4/0Abc-def",true);
 T("state incorrecte",GoogleLogin.Parse("GET /?state=ALTRE&code=abc HTTP/1.1","ESTAT",out code)==Reply.BadState&&code==null,true);
 T("state que falta",GoogleLogin.Parse("GET /?code=abc HTTP/1.1","ESTAT",out code)==Reply.BadState,true);
 T("state mes llarg",GoogleLogin.Parse("GET /?state=ESTATX&code=abc HTTP/1.1","ESTAT",out code)==Reply.BadState,true);
 T("permis denegat",GoogleLogin.Parse("GET /?error=access_denied&state=ESTAT HTTP/1.1","ESTAT",out code)==Reply.Denied,true);
 T("denegat amb state incorrecte",GoogleLogin.Parse("GET /?error=access_denied&state=X HTTP/1.1","ESTAT",out code)==Reply.BadState,true);
 T("altre error",GoogleLogin.Parse("GET /?error=server_error&state=ESTAT HTTP/1.1","ESTAT",out code)==Reply.Failed,true);
 T("sense codi",GoogleLogin.Parse("GET /?state=ESTAT&code= HTTP/1.1","ESTAT",out code)==Reply.Failed,true);
 T("favicon s'ignora",GoogleLogin.Parse("GET /favicon.ico HTTP/1.1","ESTAT",out code)==Reply.Ignore,true);
 T("POST s'ignora",GoogleLogin.Parse("POST /?state=ESTAT&code=a HTTP/1.1","ESTAT",out code)==Reply.Ignore,true);
 T("linia buida s'ignora",GoogleLogin.Parse("","ESTAT",out code)==Reply.Ignore&&GoogleLogin.Parse(null,"ESTAT",out code)==Reply.Ignore,true);

 // JSON del client
 GoogleClient gc=GoogleClient.Parse(ClientJson("installed",FakeId,"GOCSPX-inventat_0123456789"));
 T("client bo",gc.Id==FakeId&&gc.Secret=="GOCSPX-inventat_0123456789",true);
 T("client desat sense res mes",!gc.Save().Contains("project_id")&&!gc.Save().Contains("redirect")&&GoogleClient.Parse(gc.Save()).Id==FakeId,true);
 Throws<FormatException>("client no json",()=>GoogleClient.Parse("no és json {"));
 Throws<FormatException>("client buit",()=>GoogleClient.Parse(""));
 Throws<FormatException>("client llista",()=>GoogleClient.Parse("[1,2]"));
 Throws<FormatException>("client web",()=>GoogleClient.Parse(ClientJson("web",FakeId,"GOCSPX-inventat_0123456789")));
 Throws<FormatException>("client sense installed",()=>GoogleClient.Parse("{\"type\":\"service_account\",\"client_id\":\"1\"}"));
 Throws<FormatException>("client id estrany",()=>GoogleClient.Parse(ClientJson("installed","123-abc.example.com","GOCSPX-inventat_0123456789")));
 Throws<FormatException>("client sense secret",()=>GoogleClient.Parse(ClientJson("installed",FakeId,"")));
 Throws<FormatException>("client secret estrany",()=>GoogleClient.Parse(ClientJson("installed",FakeId,"abc def<script>")));
 try{GoogleClient.Parse(ClientJson("web",FakeId,"GOCSPX-secretdeprova1"));}catch(FormatException ex){T("l'error no copia el secret",!ex.Message.Contains("secretdeprova")&&!ex.Message.Contains(FakeId),true);}

 // Intercanvi del codi
 string err; bool badClient; DateTime now=new DateTime(2026,12,15,10,0,0,DateTimeKind.Utc);
 TokenSet ts=GoogleLogin.Tokens(R(200,"{\"access_token\":\"ya29.inventat\",\"expires_in\":3599,\"refresh_token\":\"1//inventat\",\"scope\":\""+G.Scope+"\",\"token_type\":\"Bearer\"}"),now,out err,out badClient);
 T("tokens bons",ts!=null&&ts.Refresh=="1//inventat"&&ts.ExpiresUtc==now.AddSeconds(3599)&&err==null,true);
 ts=GoogleLogin.Tokens(R(200,"{\"access_token\":\"ya29.inventat\",\"expires_in\":3599,\"refresh_token\":\"1//inventat\",\"scope\":\"https://www.googleapis.com/auth/calendar.readonly\"}"),now,out err,out badClient);
 T("permis no concedit",ts==null&&err!=null&&!err.Contains("inventat"),true);
 ts=GoogleLogin.Tokens(R(200,"{\"access_token\":\"ya29.inventat\",\"expires_in\":3599,\"scope\":\""+G.Scope+"\"}"),now,out err,out badClient);
 T("sense refresh token",ts==null&&err!=null,true);
 ts=GoogleLogin.Tokens(R(401,"{\"error\":\"invalid_client\",\"error_description\":\"The OAuth client was not found.\"}"),now,out err,out badClient);
 T("client rebutjat",ts==null&&badClient&&err!=null,true);
 ts=GoogleLogin.Tokens(R(400,"{\"error\":\"invalid_grant\"}"),now,out err,out badClient);
 T("codi rebutjat",ts==null&&!badClient&&err!=null,true);
 T("scope entre altres",TokenSet.HasScope("openid "+G.Scope)&&!TokenSet.HasScope(G.Scope+".readonly")&&!TokenSet.HasScope(null),true);

 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 try{
  // La sal de DPAPI no pot canviar: les dades que ja hi ha xifrades amb el nom antic s'han de poder continuar llegint
  var salt=System.Text.Encoding.UTF8.GetBytes("CalendariBarra/1");
  Directory.CreateDirectory(tmp);
  File.WriteAllBytes(Path.Combine(tmp,"antic.url"),System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes("https://exemple.invalid/a.ics"),salt,System.Security.Cryptography.DataProtectionScope.CurrentUser));
  T("sal: llegeix el que es va xifrar amb CalendariBarra/1",Vault.Read(tmp,"antic.url")=="https://exemple.invalid/a.ics",true);
  Vault.Write(tmp,"nou.url","dada inventada");
  T("sal: el que es xifra ara es llegeix amb CalendariBarra/1",System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(tmp,"nou.url")),salt,System.Security.Cryptography.DataProtectionScope.CurrentUser))=="dada inventada",true);
  Vault.Delete(tmp,"antic.url"); Vault.Delete(tmp,"nou.url");
  // Token caducat: es renova sol; si el permís s'ha revocat, cal tornar a connectar
  var acc=new GoogleAccount(tmp); acc.SaveClient(gc);
  acc.Accept(new TokenSet{Access="vell",Refresh="1//r",Scope=G.Scope,ExpiresUtc=DateTime.UtcNow.AddMinutes(-5)});
  int refreshes=0; var sent=new List<string>();
  HttpSend ok=(m,u,f,b)=>{ if(u==G.TokenUrl){refreshes++;sent.Add(f);return R(200,"{\"access_token\":\"nou"+refreshes+"\",\"expires_in\":3600,\"scope\":\""+G.Scope+"\"}");} return R(200,"{}"); };
  T("token caducat es renova",acc.AccessToken(ok,false)=="nou1"&&refreshes==1,true);
  T("renovacio amb refresh token",sent[0].Contains("grant_type=refresh_token")&&sent[0].Contains("refresh_token=1%2F%2Fr")&&sent[0].Contains("client_id="),true);
  T("token vigent no es renova",acc.AccessToken(ok,false)=="nou1"&&refreshes==1,true);
  T("refresh token xifrat al disc",!File.ReadAllText(Path.Combine(tmp,"gtoken.dat")).Contains("1//r")&&!File.ReadAllText(Path.Combine(tmp,"gclient.dat")).Contains("GOCSPX"),true);
  var acc2=new GoogleAccount(tmp); acc2.Load();
  T("es torna a llegir",acc2.Connected&&acc2.Client!=null&&acc2.Client.Id==FakeId,true);
  T("l'access token no es desa",acc2.AccessToken(ok,false)=="nou2"&&refreshes==2,true);
  // 401 de l'API: renova un cop i torna a provar
  int calls=0;
  HttpSend api401=(m,u,f,b)=>{ if(u==G.TokenUrl)return R(200,"{\"access_token\":\"renovat\",\"expires_in\":3600}"); calls++; return b=="renovat"?R(200,"{\"items\":[]}"):R(401,"{}"); };
  T("401 renova i repeteix",acc.Get(api401,G.EventsUrl).Status==200&&calls==2,true);
  // Revocat
  HttpSend revoked=(m,u,f,b)=>u==G.TokenUrl?R(400,"{\"error\":\"invalid_grant\",\"error_description\":\"Token has been expired or revoked.\"}"):R(200,"{}");
  Throws<GoogleAuthException>("permis revocat",()=>acc.AccessToken(revoked,true));
  T("cal tornar a connectar",acc.NeedsReconnect&&acc.Connected,true);
  Throws<GoogleAuthException>("no torna a provar",()=>acc.AccessToken(ok,false));
  try{acc.AccessToken(revoked,true);}catch(Exception ex){T("missatge sense token",ex.Message==G.Reconnect,true);}
  // Sense internet: no és el mateix que sense permís
  var acc3=new GoogleAccount(tmp); acc3.Load();
  HttpSend offline=(m,u,f,b)=>{throw new IOException(G.Offline);};
  Throws<IOException>("sense internet",()=>acc3.AccessToken(offline,true));
  T("sense internet no demana reconnectar",!acc3.NeedsReconnect,true);
  HttpSend down=(m,u,f,b)=>R(503,"");
  Throws<IOException>("google caigut",()=>acc3.AccessToken(down,true));
  T("google caigut no demana reconnectar",!acc3.NeedsReconnect,true);
  HttpSend scope403=(m,u,f,b)=>u==G.TokenUrl?R(200,"{\"access_token\":\"a\",\"expires_in\":3600}"):R(403,"{\"error\":{\"errors\":[{\"reason\":\"insufficientPermissions\"}]}}");
  Throws<GoogleAuthException>("sense el permis necessari",()=>acc3.Get(scope403,G.EventsUrl));
  // Desconnectar
  string tok=acc2.Forget();
  T("desconnectar esborra el token",tok=="1//r"&&!acc2.Connected&&!File.Exists(Path.Combine(tmp,"gtoken.dat"))&&File.Exists(Path.Combine(tmp,"gclient.dat")),true);
  var revokes=new List<string>();
  HttpSend rv=(m,u,f,b)=>{revokes.Add(m+" "+u+" "+f);return R(200,"");};
  T("revocar",GoogleAccount.Revoke(rv,"1//r")&&revokes.Count==1&&revokes[0]=="POST "+G.RevokeUrl+" token=1%2F%2Fr",true);
  T("revocar ja revocat",GoogleAccount.Revoke((m,u,f,b)=>R(400,"{\"error\":\"invalid_token\"}"),"x"),true);
  T("revocar sense internet",GoogleAccount.Revoke(offline,"x"),false);

  // Diverses pagines
  var acc4=new GoogleAccount(tmp); acc4.SaveClient(gc); acc4.Accept(new TokenSet{Access="a",Refresh="1//r",ExpiresUtc=DateTime.UtcNow.AddHours(1)});
  var urls=new List<string>();
  HttpSend pages=(m,u,f,b)=>{ urls.Add(u);
    if(!u.Contains("pageToken=")) return R(200,"{\"summary\":\"usuari@example.com\",\"nextPageToken\":\"P2\",\"items\":[{\"id\":\"e1\",\"start\":{\"date\":\"2026-12-15\"},\"end\":{\"date\":\"2026-12-16\"}},{\"id\":\"e2\",\"start\":{\"date\":\"2026-12-16\"},\"end\":{\"date\":\"2026-12-17\"}}]}");
    if(u.Contains("pageToken=P2")) return R(200,"{\"summary\":\"usuari@example.com\",\"nextPageToken\":\"P3\",\"items\":[{\"id\":\"e3\",\"start\":{\"date\":\"2026-12-17\"},\"end\":{\"date\":\"2026-12-18\"}}]}");
    return R(200,"{\"summary\":\"usuari@example.com\",\"items\":[{\"id\":\"e4\",\"start\":{\"date\":\"2026-12-18\"},\"end\":{\"date\":\"2026-12-19\"}}]}"); };
  string summary; DateTime wa=new DateTime(2025,12,14,23,0,0,DateTimeKind.Utc),wb=new DateTime(2028,12,14,23,0,0,DateTimeKind.Utc);
  var items=GoogleCal.Download(pages,acc4,wa,wb,out summary);
  T("totes les pagines",items.Count==4&&urls.Count==3&&summary=="usuari@example.com",true);
  T("peticio events.list",urls[0].StartsWith(G.EventsUrl+"?")&&urls[0].Contains("singleEvents=true")&&urls[0].Contains("timeMin=2025-12-14T23%3A00%3A00Z")&&urls[0].Contains("timeMax=2028-12-14T23%3A00%3A00Z")&&urls.All(x=>x.Contains("/calendars/primary/events")),true);
  T("pagina seguent",urls[1].Contains("pageToken=P2")&&urls[2].Contains("pageToken=P3"),true);
  HttpSend loop=(m,u,f,b)=>R(200,"{\"nextPageToken\":\"SEMPRE\",\"items\":[]}");
  Throws<IOException>("pagina repetida",()=>GoogleCal.Download(loop,acc4,wa,wb,out summary));
  Throws<IOException>("resposta no json",()=>GoogleCal.Download((m,u,f,b)=>R(200,"<html>"),acc4,wa,wb,out summary));
  var methods=new List<string>(); GoogleCal.Download((m,u,f,b)=>{methods.Add(m);return pages(m,u,f,b);},acc4,wa,wb,out summary);
  T("nomes llegeix",methods.All(x=>x=="GET"),true);
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}

 // Conversio de tots els tipus d'esdeveniment (hora de Madrid)
 var cal=new GoogleCal();
 var list=new List<Dictionary<string,object>>{
  Item("{\"id\":\"hora\",\"etag\":\"\\\"111\\\"\",\"status\":\"confirmed\",\"summary\":\"Classe\",\"location\":\"Aula 3\",\"htmlLink\":\"https://www.google.com/calendar/event?eid=abc\",\"start\":{\"dateTime\":\"2026-12-15T10:00:00+01:00\",\"timeZone\":\"Europe/Madrid\"},\"end\":{\"dateTime\":\"2026-12-15T11:30:00+01:00\"}}"),
  Item("{\"id\":\"utc\",\"summary\":\"UTC\",\"start\":{\"dateTime\":\"2026-12-15T17:00:00Z\"},\"end\":{\"dateTime\":\"2026-12-15T18:00:00Z\"}}"),
  Item("{\"id\":\"tokio\",\"summary\":\"Tokio\",\"start\":{\"dateTime\":\"2026-12-16T09:00:00+09:00\",\"timeZone\":\"Asia/Tokyo\"},\"end\":{\"dateTime\":\"2026-12-16T10:00:00+09:00\"}}"),
  Item("{\"id\":\"sensezona\",\"summary\":\"Nova York\",\"start\":{\"dateTime\":\"2026-12-16T09:00:00\",\"timeZone\":\"America/New_York\"},\"end\":{\"dateTime\":\"2026-12-16T10:00:00\",\"timeZone\":\"America/New_York\"}}"),
  Item("{\"id\":\"totdia\",\"summary\":\"Festa\",\"start\":{\"date\":\"2026-12-17\"},\"end\":{\"date\":\"2026-12-18\"}}"),
  Item("{\"id\":\"diversos\",\"summary\":\"Viatge\",\"start\":{\"date\":\"2026-12-24\"},\"end\":{\"date\":\"2026-12-27\"}}"),
  Item("{\"id\":\"nit\",\"summary\":\"Nit\",\"start\":{\"dateTime\":\"2026-12-31T23:00:00+01:00\"},\"end\":{\"dateTime\":\"2027-01-01T02:00:00+01:00\"}}"),
  Item("{\"id\":\"sensetitol\",\"start\":{\"dateTime\":\"2026-12-18T08:00:00+01:00\"},\"end\":{\"dateTime\":\"2026-12-18T09:00:00+01:00\"}}"),
  Item("{\"id\":\"rep_20261219T090000Z\",\"etag\":\"\\\"222\\\"\",\"recurringEventId\":\"rep\",\"summary\":\"Setmanal\",\"start\":{\"dateTime\":\"2026-12-19T10:00:00+01:00\"},\"end\":{\"dateTime\":\"2026-12-19T11:00:00+01:00\"}}"),
  Item("{\"id\":\"cancel\",\"status\":\"cancelled\",\"summary\":\"Anul.lat\",\"start\":{\"dateTime\":\"2026-12-20T10:00:00+01:00\"},\"end\":{\"dateTime\":\"2026-12-20T11:00:00+01:00\"}}"),
  Item("{\"id\":\"cancelsense\",\"status\":\"cancelled\",\"recurringEventId\":\"rep\"}"),
  Item("{\"id\":\"lloc\",\"eventType\":\"workingLocation\",\"summary\":\"Oficina\",\"start\":{\"date\":\"2026-12-21\"},\"end\":{\"date\":\"2026-12-22\"}}"),
  Item("{\"id\":\"fora\",\"eventType\":\"outOfOffice\",\"summary\":\"Fora\",\"start\":{\"dateTime\":\"2026-12-22T09:00:00+01:00\"},\"end\":{\"dateTime\":\"2026-12-22T17:00:00+01:00\"}}"),
  Item("{\"id\":\"senseFinal\",\"summary\":\"Recordatori\",\"start\":{\"dateTime\":\"2026-12-23T12:00:00+01:00\"}}"),
  Item("{\"id\":\"senseInici\",\"summary\":\"Trencat\"}"),
  Item("{\"id\":\"datamala\",\"summary\":\"Mala\",\"start\":{\"dateTime\":\"dema\"}}"),
  Item("{\"summary\":\"Sense id\",\"start\":{\"date\":\"2026-12-15\"}}")};
 cal.Merge(new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc),new DateTime(2027,2,1,0,0,0,DateTimeKind.Utc),list);
 var occ=cal.Between(new DateTime(2026,12,1),new DateTime(2027,2,1)).OrderBy(o=>o.Start).ThenBy(o=>o.Title).ToList();
 Func<string,Occ> F=t=>occ.FirstOrDefault(o=>o.Title==t);
 T("amb hora",F("Classe")!=null&&Show(F("Classe"))=="1215 1000-1215 1130"&&F("Classe").Sub=="Aula 3"&&!F("Classe").AllDay,true);
 T("conserva id, etag i enllac",F("Classe").Id=="hora"&&F("Classe").Etag=="\"111\""&&F("Classe").Link=="https://www.google.com/calendar/event?eid=abc"&&F("Classe").RecurringId==null,true);
 T("conserva recurringEventId",F("Setmanal")!=null&&F("Setmanal").Id=="rep_20261219T090000Z"&&F("Setmanal").RecurringId=="rep"&&F("Setmanal").Etag=="\"222\"",true);
 T("utc a hora local",Show(F("UTC"))=="1215 1800-1215 1900",true);
 T("zona de tokio",Show(F("Tokio"))=="1216 0100-1216 0200",true);
 T("zona sense desplacament",Show(F("Nova York"))=="1216 1500-1216 1600",true);
 T("tot el dia",Show(F("Festa"))=="1217+1"&&F("Festa").AllDay,true);
 T("diversos dies",Show(F("Viatge"))=="1224+3",true);
 T("creua mitjanit",Show(F("Nit"))=="1231 2300-0101 0200",true);
 T("sense titol",occ.Any(o=>o.Title=="(sense títol)"&&o.Id=="sensetitol"),true);
 T("cancel.lat no surt",!occ.Any(o=>o.Id=="cancel"||o.Id=="cancelsense")&&!cal.Events.ContainsKey("cancel"),true);
 T("workingLocation descartat",!occ.Any(o=>o.Id=="lloc")&&!cal.Events.ContainsKey("lloc"),true);
 T("fora de l'oficina surt",F("Fora")!=null,true);
 T("sense final",Show(F("Recordatori"))=="1223 1200-1223 1200",true);
 T("sense dates es descarta",!cal.Events.ContainsKey("senseInici")&&!cal.Events.ContainsKey("datamala"),true);
 T("total",occ.Count==11,true);
 T("dia del mig d'un de diversos dies",cal.Between(new DateTime(2026,12,25),new DateTime(2026,12,26)).Any(o=>o.Title=="Viatge"),true);
 T("tot el dia acabat",!cal.Between(new DateTime(2026,12,18),new DateTime(2026,12,19)).Any(o=>o.Title=="Festa"),true);

 // Posar al dia un interval: el que ja no hi és desapareix, el de fora es queda
 cal.Merge(new DateTime(2027,3,1,0,0,0,DateTimeKind.Utc),new DateTime(2027,4,1,0,0,0,DateTimeKind.Utc),new List<Dictionary<string,object>>{Item("{\"id\":\"marc\",\"summary\":\"Marc\",\"start\":{\"date\":\"2027-03-10\"},\"end\":{\"date\":\"2027-03-11\"}}")});
 cal.Merge(new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc),new DateTime(2027,2,1,0,0,0,DateTimeKind.Utc),new List<Dictionary<string,object>>{
  Item("{\"id\":\"hora\",\"summary\":\"Classe moguda\",\"start\":{\"dateTime\":\"2026-12-15T12:00:00+01:00\"},\"end\":{\"dateTime\":\"2026-12-15T13:00:00+01:00\"}}"),
  Item("{\"id\":\"utc\",\"status\":\"cancelled\"}")});
 T("esborrat a google desapareix",!cal.Events.ContainsKey("tokio")&&!cal.Events.ContainsKey("utc")&&cal.Events.Count==2,true);
 T("canviat a google s'actualitza",cal.Events["hora"].Title=="Classe moguda",true);
 T("el de fora es queda",cal.Events.ContainsKey("marc"),true);

 // Copia local
 cal.Account="usuari@example.com";
 var copy=new GoogleCal(); copy.Load(cal.Save());
 T("copia local",copy.Events.Count==2&&copy.Account=="usuari@example.com"&&copy.Events["hora"].Title=="Classe moguda"&&copy.Fresh.Count==0,true);
 copy.Load("no json"); T("copia espatllada",copy.Events.Count==0,true);

 // Intervals: es baixa nomes el que falta
 var have=new List<KeyValuePair<DateTime,DateTime>>(); DateTime d0=new DateTime(2026,1,1);
 Ranges.Add(have,d0,d0.AddDays(10)); Ranges.Add(have,d0.AddDays(20),d0.AddDays(30)); Ranges.Add(have,d0.AddDays(10),d0.AddDays(12));
 T("intervals s'ajunten",have.Count==2&&have[0].Value==d0.AddDays(12),true);
 var miss=Ranges.Missing(have,d0.AddDays(-5),d0.AddDays(40));
 T("falta",miss.Count==3&&miss[0].Key==d0.AddDays(-5)&&miss[0].Value==d0&&miss[1].Key==d0.AddDays(12)&&miss[1].Value==d0.AddDays(20)&&miss[2].Key==d0.AddDays(30),true);
 T("no falta res",Ranges.Missing(have,d0.AddDays(1),d0.AddDays(9)).Count==0,true);
 DateTime wa2,wb2; GoogleCal.Window(new DateTime(2026,12,16),out wa2,out wb2);
 T("finestra d'un any enrere a dos endavant",wa2==new DateTime(2025,12,15,23,0,0)&&wb2==new DateTime(2028,12,15,23,0,0),true);

 // authuser als enllacos de Google
 string A="usuari@example.com",ev="https://www.google.com/calendar/event?eid=abc123";
 T("authuser afegit",Store.WithAuthUser(ev,A)==ev+"&authuser=usuari%40example.com",true);
 T("authuser sense parametres",Store.WithAuthUser("https://calendar.google.com/calendar/r",A)=="https://calendar.google.com/calendar/r?authuser=usuari%40example.com",true);
 T("authuser conserva parametres i fragment",Store.WithAuthUser("https://www.google.com/calendar/event?eid=x&ctz=Europe/Madrid#top",A)=="https://www.google.com/calendar/event?eid=x&ctz=Europe/Madrid&authuser=usuari%40example.com#top",true);
 T("authuser ja hi es",Store.WithAuthUser(ev+"&authuser=1",A)==ev+"&authuser=1"&&Store.WithAuthUser("https://www.google.com/calendar/event?AuthUser=altre@example.com&eid=x",A)=="https://www.google.com/calendar/event?AuthUser=altre@example.com&eid=x",true);
 T("authuser acabat en ?",Store.WithAuthUser("https://www.google.com/calendar/event?",A)=="https://www.google.com/calendar/event?authuser=usuari%40example.com",true);
 T("authuser escapa el compte",Store.WithAuthUser(ev,"nom+etiqueta@example.com")==ev+"&authuser=nom%2Betiqueta%40example.com",true);
 T("sense compte no el toca",Store.WithAuthUser(ev,null)==ev&&Store.WithAuthUser(ev,"")==ev&&Store.WithAuthUser(ev,"no es un correu")==ev,true);
 T("calendari no principal no",Store.WithAuthUser(ev,"abc@group.calendar.google.com")==ev,true);
 T("fora de google no",Store.WithAuthUser("https://moodle.example.com/calendar/view.php?view=day",A)=="https://moodle.example.com/calendar/view.php?view=day"&&Store.WithAuthUser("https://google.com.example.com/x",A)=="https://google.com.example.com/x"&&Store.WithAuthUser("http://www.google.com/calendar/event?eid=x",A)=="http://www.google.com/calendar/event?eid=x",true);
 T("enllac buit",Store.WithAuthUser(null,A)==null&&Store.WithAuthUser("",A)=="",true);
 var og=new Occ{Source=0,Id="e1",Link=ev};
 T("esdeveniment de google",Store.LinkFor(og,true,A)==ev+"&authuser=usuari%40example.com",true);
 T("google sense compte conegut",Store.LinkFor(og,true,null)==ev,true);
 T("google desconnectat (ical)",Store.LinkFor(new Occ{Source=0,Link=ev},false,A)==ev&&Store.LinkFor(new Occ{Source=0,Link=ev},true,A)==ev,true);
 T("moodle no",Store.LinkFor(new Occ{Source=1,Link="https://moodle.example.com/calendar/view.php?view=day&time=1"},true,A)=="https://moodle.example.com/calendar/view.php?view=day&time=1",true);
 T("tercer calendari no",Store.LinkFor(new Occ{Source=2,Link="https://www.google.com/calendar/event?eid=z"},true,A)=="https://www.google.com/calendar/event?eid=z",true);

 LoopbackTests();
 SettingsFits();
 Creating();
 FormTests();
 Editing();
 EditFormTests();
}

// La configuracio no passa mai de l'area util: 1080p amb barra de tasques de 48 px (100%), 60 px (125%) i 72 px (150%)
static void Fits(string n,float k,System.Drawing.Rectangle wa,bool expScroll){
 using(var f=new Settings(new Store(),"drecera","",System.Drawing.SystemIcons.Application,k,wa)){
  IntPtr h=f.Handle; f.PerformLayout();
  var save=f.Controls.OfType<System.Windows.Forms.Button>().First(b=>b.Text=="Comprovar i desar");
  var body=f.Body; bool scroll=body.AutoScroll&&body.VerticalScroll.Visible;
  int widest=body.Controls.Cast<System.Windows.Forms.Control>().Max(c=>c.Right);
  Console.WriteLine("   "+n+": finestra "+f.Width+"x"+f.Height+" a "+f.Top+", area "+wa.Height+", desplacament "+(scroll?"si":"no"));
  T(n+" dins l'area util",wa.Contains(f.Bounds),true);
  T(n+" desar sempre a la vista",save.Parent==f&&save.Top>=body.Bottom&&save.Bottom<=f.ClientSize.Height&&save.Right<=f.ClientSize.Width&&f.AcceptButton==save,true);
  T(n+" sense barra horitzontal",!body.HorizontalScroll.Visible&&widest<=body.ClientSize.Width,true);
  T(n+(expScroll?" es desplaca":" no cal desplacar"),scroll==expScroll,true);
  int bottom=body.Controls.Cast<System.Windows.Forms.Control>().Max(c=>c.Bottom);
  // La finestra no es mostra a les proves: es comprova l'interval de desplacament, no la posicio
  if(scroll) T(n+" s'arriba al final",body.AutoScrollMinSize.Height>=bottom&&body.AutoScrollMinSize.Width==0&&body.ClientSize.Height<bottom,true);
  else T(n+" es veu tot",bottom<=body.ClientSize.Height,true);
 }}
static void SettingsFits(){
 Fits("1080p 100%",1f,new System.Drawing.Rectangle(0,0,1920,1032),false);
 Fits("1080p 125%",1.25f,new System.Drawing.Rectangle(0,0,1920,1020),false);
 Fits("1080p 150%",1.5f,new System.Drawing.Rectangle(0,0,1920,1008),true);
 Fits("segona pantalla 150%",1.5f,new System.Drawing.Rectangle(1920,-200,1920,1008),true);
 Fits("pantalla petita 125%",1.25f,new System.Drawing.Rectangle(0,0,1280,660),true);
}

// El TcpListener de veritat, nomes a 127.0.0.1 (Google no hi intervé: l'intercanvi del codi es fa amb un servidor fals)
static string Hit(int port,string target){
 using(var c=new System.Net.Sockets.TcpClient()){c.Connect(System.Net.IPAddress.Loopback,port);var s=c.GetStream();var b=System.Text.Encoding.ASCII.GetBytes("GET "+target+" HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n");s.Write(b,0,b.Length);
  using(var r=new StreamReader(s))return r.ReadToEnd();}}
static Dictionary<string,string> Qs(string s){var d=new Dictionary<string,string>();foreach(var kv in s.TrimStart('?').Split('&')){int e=kv.IndexOf('=');if(e>0)d[Uri.UnescapeDataString(kv.Substring(0,e))]=Uri.UnescapeDataString(kv.Substring(e+1).Replace('+',' '));}return d;}
static bool Closed(int port){try{using(var c=new System.Net.Sockets.TcpClient()){c.Connect(System.Net.IPAddress.Loopback,port);}return false;}catch(System.Net.Sockets.SocketException){return true;}}
static GoogleLogin Login(HttpSend http,out string url,out int port,out System.Threading.ManualResetEvent done){
 var gc=GoogleClient.Parse(ClientJson("installed",FakeId,"GOCSPX-inventat_0123456789"));
 var l=new GoogleLogin(gc,http); var ev=new System.Threading.ManualResetEvent(false); l.Finished+=x=>ev.Set(); string u=null; l.Start(x=>u=x);
 url=u; done=ev; var q=Qs(new Uri(u).Query); port=new Uri(q["redirect_uri"]).Port; return l;}
static void LoopbackTests(){
 string url; int port; System.Threading.ManualResetEvent done; string form=null;
 HttpSend tok=(m,u,f,b)=>{form=f;return R(200,"{\"access_token\":\"a\",\"expires_in\":3600,\"refresh_token\":\"1//r\",\"scope\":\""+G.Scope+"\"}");};
 var l=Login(tok,out url,out port,out done);
 var q=Qs(new Uri(url).Query);
 T("redirect a 127.0.0.1",q["redirect_uri"]=="http://127.0.0.1:"+port+"/"&&port>0,true);
 T("favicon no acaba",Hit(port,"/favicon.ico").Contains("404")&&!done.WaitOne(200),true);
 string page=Hit(port,"/?state="+Uri.EscapeDataString(q["state"])+"&code=4%2Finventat&scope="+Uri.EscapeDataString(G.Scope));
 T("connexio completa",done.WaitOne(5000)&&l.Result!=null&&l.Result.Refresh=="1//r"&&l.Error==null&&page.Contains("200 OK"),true);
 T("envia el verifier pkce",form!=null&&form.Contains("grant_type=authorization_code")&&form.Contains("code=4%2Finventat")&&form.Contains("code_verifier=")&&form.Contains("redirect_uri="+Uri.EscapeDataString(q["redirect_uri"])),true);
 var fq=Qs(form);
 T("el verifier correspon al challenge",Pkce.Challenge(fq["code_verifier"])==q["code_challenge"],true);
 T("la pagina no mostra el codi",!page.Contains("inventat"),true);
 T("port tancat en acabar",Closed(port),true);

 // Un "state" dolent s'ignora: no s'intercanvia cap codi, el port segueix obert i despres arriba el bo
 form=null; l=Login(tok,out url,out port,out done); q=Qs(new Uri(url).Query);
 page=Hit(port,"/?state=dolent&code=abc");
 T("state dolent s'ignora",page.Contains("400 Bad Request")&&!page.Contains("abc")&&!done.WaitOne(300)&&l.Result==null&&l.Error==null&&!Closed(port),true);
 T("state dolent no intercanvia el codi",form==null,true);
 page=Hit(port,"/?error=access_denied&state=dolent");
 T("denegat amb state dolent s'ignora",page.Contains("400 Bad Request")&&!done.WaitOne(300)&&!Closed(port),true);
 page=Hit(port,"/?state="+Uri.EscapeDataString(q["state"])+"&code=4%2Fbo");
 T("despres arriba el state bo",done.WaitOne(5000)&&l.Result!=null&&l.Error==null&&page.Contains("200 OK")&&Closed(port),true);
 T("nomes s'intercanvia el codi bo",form!=null&&form.Contains("code=4%2Fbo")&&!form.Contains("code=abc"),true);

 l=Login(tok,out url,out port,out done); q=Qs(new Uri(url).Query);
 Hit(port,"/?error=access_denied&state="+Uri.EscapeDataString(q["state"]));
 T("permis denegat atura",done.WaitOne(5000)&&l.Result==null&&l.Error=="No s'ha donat el permís a Google."&&Closed(port),true);

 l=Login(tok,out url,out port,out done);
 l.Cancel();
 T("cancel.lar tanca el port",done.WaitOne(5000)&&l.Result==null&&l.Error=="S'ha cancel·lat la connexió."&&Closed(port),true);

 l=Login((m,u,f,b)=>R(401,"{\"error\":\"invalid_client\"}"),out url,out port,out done); q=Qs(new Uri(url).Query);
 Hit(port,"/?state="+Uri.EscapeDataString(q["state"])+"&code=x");
 T("client rebutjat a l'intercanvi",done.WaitOne(5000)&&l.Result==null&&l.BadClient,true);
 T("limit de 5 minuts",GoogleLogin.Limit==TimeSpan.FromMinutes(5),true);
 // Si falla l'inici despres d'obrir el port (el navegador no s'obre), el port es tanca de seguida i no avisa
 var gc2=GoogleClient.Parse(ClientJson("installed",FakeId,"GOCSPX-inventat_0123456789"));
 var lf=new GoogleLogin(gc2,tok); int fport=0; bool avisa=false; lf.Finished+=x=>avisa=true;
 bool llenca=false;
 try{lf.Start(u=>{fport=new Uri(Qs(new Uri(u).Query)["redirect_uri"]).Port;T("port obert abans de fallar",!Closed(fport),true);throw new IOException();});}catch(IOException){llenca=true;}
 T("inici fallit tanca el port",llenca&&fport>0&&Closed(fport),true);
 System.Threading.Thread.Sleep(300);
 T("inici fallit no avisa",!avisa,true);
}
// ---- Crear esdeveniments: sense connectar-se a Google, amb dades inventades ----
static readonly TimeZoneInfo Mad=TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");
static GoogleAccount Acc(string tmp){var a=new GoogleAccount(tmp);a.SaveClient(GoogleClient.Parse(ClientJson("installed",FakeId,"GOCSPX-inventat_0123456789")));a.Accept(new TokenSet{Access="tok1",Refresh="1//r",ExpiresUtc=DateTime.UtcNow.AddHours(1)});return a;}
// Un servidor fals: desa el que rep i respon el que diu la llista (o el que torni la funcio)
class Fake{public List<string> Log=new List<string>();public List<string> Bodies=new List<string>();public Func<string,string,string,HttpReply> Do;public int Tokens;
 public HttpReply Send(string m,string u,string f,string b){if(u==G.TokenUrl){Tokens++;return R(200,"{\"access_token\":\"tok"+(Tokens+1)+"\",\"expires_in\":3600}");}Log.Add(m+" "+(u.Contains("/events/")?"item":"insert")+" "+b);if(f!=null)Bodies.Add(f);return Do(m,u,f);}}
// El que Google retornaria per un cos d'events.insert
static string Echo(string body){var d=Json.Obj(body);d.Remove("reminders");d["etag"]="\"1\"";d["status"]="confirmed";d["htmlLink"]="https://www.google.com/calendar/event?eid=x";return Json.Write(d);}
static Draft D(string title,string s,string e){var d=new Draft{Title=title};DateTime a=DateTime.Parse(s),b=DateTime.Parse(e);d.StartDay=a.Date;d.StartTime=a.TimeOfDay;d.EndDay=b.Date;d.EndTime=b.TimeOfDay;return d;}
static void Creating(){
 // Valors inicials
 var d=Draft.For(new DateTime(2026,12,16),new DateTime(2026,12,16,10,20,0));
 T("avui: seguent hora en punt",d.Start==new DateTime(2026,12,16,11,0,0)&&d.End==new DateTime(2026,12,16,12,0,0)&&!d.AllDay&&d.Title=="",true);
 d=Draft.For(new DateTime(2026,12,16),new DateTime(2026,12,16,10,0,0));
 T("avui a l'hora en punt: la seguent",d.Start==new DateTime(2026,12,16,11,0,0),true);
 d=Draft.For(new DateTime(2026,12,20),new DateTime(2026,12,16,10,20,0));
 T("un altre dia: a les 9",d.Start==new DateTime(2026,12,20,9,0,0)&&d.End==new DateTime(2026,12,20,10,0,0),true);
 d=Draft.For(new DateTime(2026,12,16),new DateTime(2026,12,16,23,30,0));
 T("avui a les 23:30: mitjanit, una hora",d.Start==new DateTime(2026,12,17,0,0,0)&&d.End==new DateTime(2026,12,17,1,0,0),true);
 // Canviar l'inici mou el final i manté la durada
 d=D("x","2026-12-16 10:00","2026-12-16 11:30"); d.MoveStart(new DateTime(2026,12,16),new TimeSpan(15,0,0));
 T("durada en canviar l'hora",d.Start==new DateTime(2026,12,16,15,0,0)&&d.End==new DateTime(2026,12,16,16,30,0),true);
 d.MoveStart(new DateTime(2026,12,20),d.StartTime);
 T("durada en canviar el dia",d.Start==new DateTime(2026,12,20,15,0,0)&&d.End==new DateTime(2026,12,20,16,30,0),true);
 d=D("x","2026-12-16 23:00","2026-12-17 01:00"); d.MoveStart(new DateTime(2026,12,16),new TimeSpan(23,30,0));
 T("durada creuant mitjanit",d.End==new DateTime(2026,12,17,1,30,0),true);
 d=D("x","2026-12-24 00:00","2026-12-26 00:00"); d.AllDay=true; d.MoveStart(new DateTime(2026,12,28),d.StartTime);
 T("durada de diversos dies (tot el dia)",d.StartDay==new DateTime(2026,12,28)&&d.EndDay==new DateTime(2026,12,30),true);
 // No es pot desar si el final és abans de l'inici
 T("final abans de l'inici",D("x","2026-12-16 10:00","2026-12-16 09:59").Problem(Mad)!=null,true);
 T("final igual que l'inici",D("x","2026-12-16 10:00","2026-12-16 10:00").Problem(Mad)==null,true);
 d=D("x","2026-12-16 10:00","2026-12-15 10:00"); d.AllDay=true;
 T("tot el dia: final abans de l'inici",d.Problem(Mad)!=null,true);
 d=D("x","2026-12-16 10:00","2026-12-16 08:00"); d.AllDay=true;
 T("tot el dia: un sol dia (les hores no compten)",d.Problem(Mad)==null,true);
 // Cos d'events.insert
 d=D("Festa","2026-12-24 00:00","2026-12-24 00:00"); d.AllDay=true;
 var b=Json.Obj(d.Body("abc",Mad));
 T("tot el dia: final exclusiu",Json.Str(Json.Sub(b,"start"),"date")=="2026-12-24"&&Json.Str(Json.Sub(b,"end"),"date")=="2026-12-25"&&Json.Sub(b,"start").Count==1,true);
 d.EndDay=new DateTime(2026,12,26); b=Json.Obj(d.Body("abc",Mad));
 T("diversos dies: final exclusiu",Json.Str(Json.Sub(b,"end"),"date")=="2026-12-27",true);
 d.EndDay=new DateTime(2027,1,1); b=Json.Obj(d.Body("abc",Mad));
 T("diversos dies: canvi d'any",Json.Str(Json.Sub(b,"end"),"date")=="2027-01-02",true);
 var back=new GoogleCal(); back.Add(Json.Obj(Echo(d.Body("abcde",Mad))));
 T("tot el dia es mostra fins a l'ultim dia",Show(back.Between(new DateTime(2026,12,1),new DateTime(2027,2,1))[0])=="1224+9",true);
 b=Json.Obj(D("Classe","2026-12-16 10:00","2026-12-16 11:00").Body("abc",Mad));
 T("hora d'hivern +01:00",Json.Str(Json.Sub(b,"start"),"dateTime")=="2026-12-16T10:00:00+01:00"&&Json.Str(Json.Sub(b,"end"),"dateTime")=="2026-12-16T11:00:00+01:00",true);
 T("hora d'estiu +02:00",Draft.Rfc3339(new DateTime(2027,7,1,10,0,0),Mad)=="2027-07-01T10:00:00+02:00",true);
 T("dia del canvi d'hora de marc",Draft.Rfc3339(new DateTime(2027,3,28,1,30,0),Mad)=="2027-03-28T01:30:00+01:00"&&Draft.Rfc3339(new DateTime(2027,3,28,10,0,0),Mad)=="2027-03-28T10:00:00+02:00",true);
 T("hora que no existeix (02:30 de marc)",Draft.Rfc3339(new DateTime(2027,3,28,2,30,0),Mad)=="2027-03-28T03:30:00+02:00",true);
 T("dia del canvi d'hora d'octubre",Draft.Rfc3339(new DateTime(2026,10,25,1,30,0),Mad)=="2026-10-25T01:30:00+02:00"&&Draft.Rfc3339(new DateTime(2026,10,25,10,0,0),Mad)=="2026-10-25T10:00:00+01:00",true);
 T("hora repetida (02:30 d'octubre)",Draft.Rfc3339(new DateTime(2026,10,25,2,30,0),Mad)=="2026-10-25T02:30:00+01:00",true);
 b=Json.Obj(D("Nit","2026-10-24 22:00","2026-10-25 10:00").Body("abc",Mad));
 T("creua el canvi d'hora",Json.Str(Json.Sub(b,"start"),"dateTime")=="2026-10-24T22:00:00+02:00"&&Json.Str(Json.Sub(b,"end"),"dateTime")=="2026-10-25T10:00:00+01:00",true);
 T("altres zones",Draft.Rfc3339(new DateTime(2026,12,16,9,0,0),TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time"))=="2026-12-16T09:00:00-05:00"&&Draft.Rfc3339(new DateTime(2026,12,16,9,0,0),TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"))=="2026-12-16T09:00:00+05:30"&&Draft.Rfc3339(new DateTime(2026,12,16,9,0,0),TimeZoneInfo.Utc)=="2026-12-16T09:00:00+00:00",true);
 string weird="Reunió \"àèòç·ÑÜ\" & <b>'x'</b> \\ / € 😀 l·l";
 d=D("  "+weird+"\r\n  ","2026-12-16 10:00","2026-12-16 11:00"); d.Location="Plaça d'Espanya, 1 · 2n-3a";
 b=Json.Obj(d.Body("abc",Mad));
 T("accents i caracters especials",Json.Str(b,"summary")==weird&&Json.Str(b,"location")=="Plaça d'Espanya, 1 · 2n-3a",true);
 T("utf-8 d'anada i tornada",Json.Str(Json.Obj(System.Text.Encoding.UTF8.GetString(new System.Text.UTF8Encoding(false).GetBytes(d.Body("abc",Mad)))),"summary")==weird,true);
 b=Json.Obj(D("   ","2026-12-16 10:00","2026-12-16 11:00").Body("abc",Mad));
 T("titol buit: sense summary",!b.ContainsKey("summary")&&!b.ContainsKey("location"),true);
 var gc=new GoogleCal(); gc.Add(Json.Obj(Echo(D("","2026-12-16 10:00","2026-12-16 11:00").Body("senset",Mad))));
 T("titol buit es mostra com (sense títol)",gc.Between(new DateTime(2026,12,16),new DateTime(2026,12,17))[0].Title=="(sense títol)",true);
 T("recordatoris per defecte i sense convidats",b.ContainsKey("reminders")&&Json.Sub(b,"reminders").Count==1&&(bool)Json.Sub(b,"reminders")["useDefault"]&&!b.ContainsKey("attendees")&&Json.Str(b,"id")=="abc",true);
 // L'id
 var cr=new EventCreator(); string id0=cr.Id;
 T("id uuid hexadecimal minuscul",System.Text.RegularExpressions.Regex.IsMatch(id0,"^[0-9a-f]{32}$")&&new EventCreator().Id!=id0,true);
 T("adreca d'insert",EventCreator.InsertUrl.StartsWith(G.EventsUrl+"?")&&EventCreator.InsertUrl.Contains("sendUpdates=none")&&G.Allowed(EventCreator.InsertUrl)&&G.Allowed(EventCreator.ItemUrl(id0))&&EventCreator.ItemUrl(id0).StartsWith(G.EventsUrl+"/"+id0+"?"),true);

 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 try{
  Draft ev=D(weird,"2026-12-16 10:00","2026-12-16 11:00"); SaveResult r;
  // Tot bé
  var f=new Fake(); f.Do=(m,u,body)=>R(200,Echo(body)); cr=new EventCreator();
  r=cr.Save(f.Send,Acc(tmp),ev,Mad);
  T("creat",r.Outcome==Outcome.Created&&Json.Str(r.Item,"id")==cr.Id&&f.Log.Count==1&&f.Log[0]=="POST insert tok1",true);
  T("envia el cos",Json.Str(Json.Obj(f.Bodies[0]),"id")==cr.Id&&Json.Str(Json.Obj(f.Bodies[0]),"summary")==weird,true);
  // Error de xarxa i reintent amb el mateix id
  f=new Fake(); int n=0; f.Do=(m,u,body)=>{n++; if(n==1)throw new IOException(G.Offline); return R(200,Echo(body));}; cr=new EventCreator(); string id=cr.Id; var acc=Acc(tmp);
  r=cr.Save(f.Send,acc,ev,Mad);
  T("error de xarxa: no se sap",r.Outcome==Outcome.Unsure&&r.Item==null&&cr.Pending&&r.Message!=null&&!r.Message.Contains("Reuni")&&!r.Message.Contains("tok"),true);
  r=cr.Save(f.Send,acc,ev,Mad);
  T("reintent amb el mateix id",r.Outcome==Outcome.Created&&cr.Id==id&&f.Bodies.Count==2&&f.Bodies[0]==f.Bodies[1]&&Json.Str(Json.Obj(f.Bodies[1]),"id")==id&&!cr.Pending,true);
  // 409: el primer intent ja l'havia creat
  string created=null; f=new Fake(); n=0;
  f.Do=(m,u,body)=>{ if(m=="GET")return created==null?R(404,"{}"):R(200,created); n++; created=Echo(body); if(n==1)throw new IOException(G.Offline); return R(409,"{\"error\":{\"code\":409,\"message\":\"The requested identifier already exists.\"}}"); };
  cr=new EventCreator(); acc=Acc(tmp);
  r=cr.Save(f.Send,acc,ev,Mad); T("409: primer intent dubtos",r.Outcome==Outcome.Unsure,true);
  r=cr.Save(f.Send,acc,ev,Mad);
  T("409 amb el mateix: creat",r.Outcome==Outcome.Created&&Json.Str(r.Item,"id")==cr.Id&&f.Log.Count==3&&f.Log[1].StartsWith("POST insert")&&f.Log[2].StartsWith("GET item"),true);
  // 409 amb dades diferents
  f=new Fake(); f.Do=(m,u,body)=>m=="GET"?R(200,Echo(D("Una altra cosa","2026-12-16 10:00","2026-12-16 11:00").Body(cr.Id,Mad))):R(409,"{}"); cr=new EventCreator(); id=cr.Id;
  r=cr.Save(f.Send,Acc(tmp),ev,Mad);
  T("409 amb dades diferents: avisa",r.Outcome==Outcome.Earlier&&r.Item!=null&&r.Message!=null,true);
  f.Do=(m,u,body)=>R(200,Echo(body)); r=cr.Save(f.Send,Acc(tmp),ev,Mad);
  T("si torna a desar, en fa un de nou",r.Outcome==Outcome.Created&&cr.Id!=id,true);
  // Canvia les dades després d'un intent dubtós: primer comprova si ja existeix
  f=new Fake(); created=null; n=0;
  f.Do=(m,u,body)=>{ if(m=="GET")return created==null?R(404,"{\"error\":{\"code\":404}}"):R(200,created); n++; if(n==1){created=Echo(body);throw new IOException(G.Offline);} return R(200,Echo(body)); };
  cr=new EventCreator(); acc=Acc(tmp); id=cr.Id;
  r=cr.Save(f.Send,acc,ev,Mad); T("canvi despres de dubte: primer intent",r.Outcome==Outcome.Unsure,true);
  Draft ev2=ev.Copy(); ev2.Title="Títol canviat";
  r=cr.Save(f.Send,acc,ev2,Mad);
  T("canvi despres de dubte: ja existia, avisa",r.Outcome==Outcome.Earlier&&f.Log.Count==2&&f.Log[1].StartsWith("GET item")&&Json.Str(r.Item,"summary")==weird,true);
  T("canvi despres de dubte: no l'ha tornat a enviar",f.Bodies.Count==1,true);
  f=new Fake(); n=0; f.Do=(m,u,body)=>{ if(m=="GET")return R(404,"{}"); n++; if(n==1)throw new IOException(G.Offline); return R(200,Echo(body)); };
  cr=new EventCreator(); acc=Acc(tmp); id=cr.Id;
  cr.Save(f.Send,acc,ev,Mad); r=cr.Save(f.Send,acc,ev2,Mad);
  T("canvi despres de dubte: no existia, el crea amb les dades noves",r.Outcome==Outcome.Created&&f.Log[1].StartsWith("GET item")&&f.Log[2].StartsWith("POST insert")&&Json.Str(r.Item,"summary")=="Títol canviat"&&cr.Id==id,true);
  f=new Fake(); n=0; f.Do=(m,u,body)=>{ if(m=="GET")throw new IOException(G.Offline); n++; throw new IOException(G.Offline); };
  cr=new EventCreator(); acc=Acc(tmp); cr.Save(f.Send,acc,ev,Mad); r=cr.Save(f.Send,acc,ev2,Mad);
  T("canvi despres de dubte sense connexio: no envia",r.Outcome!=Outcome.Created&&f.Bodies.Count==1&&cr.Pending,true);
  // 401: renova el token un sol cop
  f=new Fake(); f.Do=(m,u,body)=>R(200,Echo(body)); var f401=f.Do; f.Do=(m,u,body)=>f.Log[f.Log.Count-1].EndsWith("tok1")?R(401,"{}"):f401(m,u,body);
  acc=Acc(tmp); cr=new EventCreator(); r=cr.Save(f.Send,acc,ev,Mad);
  T("401 amb renovacio",r.Outcome==Outcome.Created&&f.Tokens==1&&f.Log.Count==2&&f.Log[1]=="POST insert tok2"&&f.Bodies[0]==f.Bodies[1],true);
  f=new Fake(); f.Do=(m,u,body)=>R(401,"{}"); acc=Acc(tmp); cr=new EventCreator(); r=cr.Save(f.Send,acc,ev,Mad);
  T("401 dos cops: cal reconnectar i no insisteix",r.Outcome==Outcome.Reconnect&&f.Log.Count==2&&f.Tokens==1&&acc.NeedsReconnect,true);
  f=new Fake(); f.Do=(m,u,body)=>R(403,"{\"error\":{\"errors\":[{\"reason\":\"insufficientPermissions\"}]}}"); acc=Acc(tmp); r=new EventCreator().Save(f.Send,acc,ev,Mad);
  T("sense permis: cal reconnectar",r.Outcome==Outcome.Reconnect&&f.Log.Count==1,true);
  // Errors que no es reintenten
  f=new Fake(); f.Do=(m,u,body)=>R(503,""); cr=new EventCreator(); r=cr.Save(f.Send,Acc(tmp),ev,Mad);
  T("503: no se sap i no reintenta",r.Outcome==Outcome.Unsure&&f.Log.Count==1&&cr.Pending,true);
  f=new Fake(); f.Do=(m,u,body)=>R(400,"{\"error\":{\"message\":\"Bad Request\"}}"); cr=new EventCreator(); r=cr.Save(f.Send,Acc(tmp),ev,Mad);
  T("400: no s'ha creat",r.Outcome==Outcome.Failed&&f.Log.Count==1&&!cr.Pending,true);
  f=new Fake(); f.Do=(m,u,body)=>R(429,""); r=new EventCreator().Save(f.Send,Acc(tmp),ev,Mad);
  T("429: no s'ha creat",r.Outcome==Outcome.Failed&&f.Log.Count==1,true);
  f=new Fake(); f.Do=(m,u,body)=>R(200,"<html>"); cr=new EventCreator(); r=cr.Save(f.Send,Acc(tmp),ev,Mad);
  T("resposta estranya: no diu que s'ha creat",r.Outcome==Outcome.Unsure&&r.Item==null,true);
  // Sense connexió abans d'enviar (renovant el token): segur que no s'ha creat
  acc=new GoogleAccount(tmp); acc.SaveClient(GoogleClient.Parse(ClientJson("installed",FakeId,"GOCSPX-inventat_0123456789"))); acc.Accept(new TokenSet{Access="vell",Refresh="1//r",ExpiresUtc=DateTime.UtcNow.AddMinutes(-5)});
  f=new Fake(); f.Do=(m,u,body)=>R(200,Echo(body)); cr=new EventCreator();
  r=cr.Save((m,u,fo,be)=>{if(u==G.TokenUrl)throw new IOException(G.Offline);return f.Send(m,u,fo,be);},acc,ev,Mad);
  T("sense connexio abans d'enviar",r.Outcome==Outcome.Failed&&f.Log.Count==0&&!cr.Pending&&!acc.NeedsReconnect,true);
  // Un tall i després un altre error: mentre no se sap si el primer l'ha creat, no es pot dir que no s'ha creat
  Func<SaveResult,bool> stillUnsure=x=>x.Outcome==Outcome.Unsure&&x.Message.Contains("no se sap")&&x.Message.Contains("no es duplicarà")&&!x.Message.Contains("No s'ha creat");
  f=new Fake(); n=0; f.Do=(m,u,body)=>{n++; if(n==1)throw new IOException(G.Offline); return R(429,"{}");}; cr=new EventCreator(); acc=Acc(tmp); id=cr.Id;
  cr.Save(f.Send,acc,ev,Mad); r=cr.Save(f.Send,acc,ev,Mad);
  T("tall i despres 429: encara no se sap",stillUnsure(r)&&cr.Id==id&&cr.Pending,true);
  f.Do=(m,u,body)=>R(403,"{\"error\":{\"errors\":[{\"reason\":\"rateLimitExceeded\"}]}}"); r=cr.Save(f.Send,acc,ev,Mad);
  T("tall i despres 403: encara no se sap",stillUnsure(r)&&cr.Id==id,true);
  f.Do=(m,u,body)=>R(400,"{}"); r=cr.Save(f.Send,acc,ev,Mad);
  T("tall i despres 400: encara no se sap",stillUnsure(r)&&cr.Id==id,true);
  f.Do=(m,u,body)=>R(200,Echo(body)); r=cr.Save(f.Send,acc,ev,Mad);
  T("tall, 429 i despres exit amb el mateix id",r.Outcome==Outcome.Created&&Json.Str(r.Item,"id")==id&&!cr.Pending,true);
  // Tall i després sense connexió abans d'enviar (renovant el token)
  f=new Fake(); f.Do=(m,u,body)=>{throw new IOException(G.Offline);}; cr=new EventCreator(); id=cr.Id;
  cr.Save(f.Send,Acc(tmp),ev,Mad);
  var accOff=new GoogleAccount(tmp); accOff.Load(); int posts=f.Bodies.Count;
  r=cr.Save((m,u,fo,be)=>{if(u==G.TokenUrl)throw new IOException(G.Offline);return f.Send(m,u,fo,be);},accOff,ev,Mad);
  T("tall i despres sense connexio: encara no se sap",stillUnsure(r)&&cr.Id==id&&cr.Pending&&f.Bodies.Count==posts,true);
  // Tall i després error a la comprovació (amb dades canviades)
  f=new Fake(); n=0; f.Do=(m,u,body)=>{ if(m=="GET")return R(500,""); n++; throw new IOException(G.Offline); }; cr=new EventCreator(); acc=Acc(tmp); id=cr.Id;
  cr.Save(f.Send,acc,ev,Mad); r=cr.Save(f.Send,acc,ev2,Mad);
  T("tall i despres error a la comprovacio: encara no se sap",stillUnsure(r)&&cr.Id==id&&cr.Pending&&f.Bodies.Count==1,true);
  f.Do=(m,u,body)=>{ if(m=="GET")throw new IOException(G.Offline); throw new IOException(G.Offline); }; r=cr.Save(f.Send,acc,ev2,Mad);
  T("tall i despres comprovacio sense connexio: encara no se sap",stillUnsure(r)&&cr.Id==id&&f.Bodies.Count==1,true);
  f.Do=(m,u,body)=>m=="GET"?R(404,"{}"):R(200,Echo(body)); r=cr.Save(f.Send,acc,ev2,Mad);
  T("comprovacio que resol: el crea amb el mateix id",r.Outcome==Outcome.Created&&Json.Str(r.Item,"id")==id&&Json.Str(r.Item,"summary")=="Títol canviat",true);
  // Tall i després cal tornar a connectar
  f=new Fake(); n=0; f.Do=(m,u,body)=>{n++; if(n==1)throw new IOException(G.Offline); return R(401,"{}");}; cr=new EventCreator(); acc=Acc(tmp); id=cr.Id;
  cr.Save(f.Send,acc,ev,Mad); r=cr.Save(f.Send,acc,ev,Mad);
  T("tall i despres reconnectar: ho diu i conserva l'id",r.Outcome==Outcome.Reconnect&&r.Message.Contains("no se sap")&&cr.Id==id&&cr.Pending,true);
  // Tall i després èxit
  f=new Fake(); n=0; f.Do=(m,u,body)=>{n++; if(n==1)throw new IOException(G.Offline); return R(200,Echo(body));}; cr=new EventCreator(); acc=Acc(tmp); id=cr.Id;
  r=cr.Save(f.Send,acc,ev,Mad); T("tall: no se sap",r.Outcome==Outcome.Unsure,true);
  r=cr.Save(f.Send,acc,ev,Mad);
  T("tall i despres exit",r.Outcome==Outcome.Created&&Json.Str(r.Item,"id")==id&&f.Bodies.Count==2&&f.Bodies[0]==f.Bodies[1]&&!cr.Pending,true);
  // Sense intent dubtós, un error segueix dient que no s'ha creat
  f=new Fake(); f.Do=(m,u,body)=>R(429,""); r=new EventCreator().Save(f.Send,Acc(tmp),ev,Mad);
  T("429 sense tall abans: no s'ha creat",r.Outcome==Outcome.Failed&&r.Message.Contains("No s'ha creat"),true);
  // La finestra: en tancar-la amb un intent dubtós ho avisa
  using(var nf=new NewEventForm(new Store(),new DateTime(2026,12,20),new DateTime(2026,12,16,10,20,0),System.Drawing.SystemIcons.Application,a=>a(),1f,new System.Drawing.Rectangle(0,0,1920,1032))){
   IntPtr hh=nf.Handle;
   T("tancar sense canvis no pregunta",nf.CloseQuestion()==null,true);
   f=new Fake(); f.Do=(m,u,body)=>{throw new IOException(G.Offline);};
   r=nf.SaveWith(f.Send,Acc(tmp));
   string q=nf.CloseQuestion();
   T("tancar amb un intent dubtos avisa",r.Outcome==Outcome.Unsure&&q!=null&&q.Contains("potser ja s'ha creat")&&q.Contains("Comprova-ho al calendari"),true);
   bool refreshed=false; string asked=null; nf.RefreshWanted+=delegate{refreshed=true;};
   nf.Confirm=x=>{asked=x;return false;}; nf.Close();
   T("si no la tanca, no actualitza",asked==q&&!refreshed&&!nf.IsDisposed,true);
   nf.Confirm=x=>true; nf.Close();
   T("en tancar-la, actualitza Google",refreshed,true);
  }
  // Només GET i POST, només a Google
  var all=new List<string>(); f=new Fake(); f.Do=(m,u,body)=>{all.Add(m+" "+u);return m=="GET"?R(404,"{}"):R(409,"{}");};
  new EventCreator().Save(f.Send,Acc(tmp),ev,Mad);
  T("nomes GET i POST a google",all.Count>0&&all.All(x=>(x.StartsWith("GET ")||x.StartsWith("POST "))&&G.Allowed(x.Substring(x.IndexOf(' ')+1))),true);
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}

 // Una actualitzacio que ja s'havia començat no fa desapareixer el que s'acaba de crear
 var cal=new GoogleCal(); DateTime ua=new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc),ub=new DateTime(2027,1,1,0,0,0,DateTimeKind.Utc);
 cal.Merge(ua,ub,new List<Dictionary<string,object>>{Item("{\"id\":\"vell\",\"summary\":\"Vell\",\"start\":{\"date\":\"2026-12-10\"},\"end\":{\"date\":\"2026-12-11\"}}")});
 int since=cal.Version; // comença l'actualitzacio
 cal.Add(Json.Obj(Echo(D("Nou","2026-12-16 10:00","2026-12-16 11:00").Body("nou00",Mad)))); // es crea mentrestant
 cal.Merge(ua,ub,new List<Dictionary<string,object>>{Item("{\"id\":\"vell\",\"summary\":\"Vell\",\"start\":{\"date\":\"2026-12-10\"},\"end\":{\"date\":\"2026-12-11\"}}")},since);
 T("actualitzacio simultania no l'esborra",cal.Events.ContainsKey("nou00")&&cal.Events.ContainsKey("vell"),true);
 cal.Merge(ua,ub,new List<Dictionary<string,object>>{Item(Echo(D("Nou","2026-12-16 10:00","2026-12-16 11:00").Body("nou00",Mad)))},cal.Version);
 T("la seguent actualitzacio el porta de Google",cal.Events.ContainsKey("nou00")&&!cal.Events.ContainsKey("vell"),true);
 cal.Merge(ua,ub,new List<Dictionary<string,object>>(),cal.Version);
 T("si s'esborra a Google, desapareix",!cal.Events.ContainsKey("nou00"),true);
 var copy=new GoogleCal(); cal.Add(Json.Obj(Echo(D("Desat","2026-12-16 10:00","2026-12-16 11:00").Body("desat",Mad)))); copy.Load(cal.Save());
 T("es desa a la copia local",copy.Events.ContainsKey("desat")&&copy.Events["desat"].Title=="Desat",true);
 T("no afegeix cancel.lats",cal.Add(Item("{\"id\":\"c\",\"status\":\"cancelled\"}"))==null&&cal.Add(null)==null,true);
}

// ---- La finestra de crear ----
static double Lum(System.Drawing.Color c){Func<double,double> f=v=>{v/=255;return v<=0.03928?v/12.92:Math.Pow((v+0.055)/1.055,2.4);};return 0.2126*f(c.R)+0.7152*f(c.G)+0.0722*f(c.B);}
static double Contrast(System.Drawing.Color a,System.Drawing.Color b){double x=Lum(a),y=Lum(b);return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05);}
static void FormFits(string n,float k,System.Drawing.Rectangle wa){
 using(var f=new NewEventForm(new Store(),new DateTime(2026,12,20),new DateTime(2026,12,16,10,20,0),System.Drawing.SystemIcons.Application,a=>a(),k,wa)){
  IntPtr h=f.Handle; f.PerformLayout();
  Console.WriteLine("   "+n+": finestra "+f.Width+"x"+f.Height+" a "+f.Left+","+f.Top);
  T(n+" dins l'area util",wa.Contains(f.Bounds),true);
  int right=f.Controls.Cast<System.Windows.Forms.Control>().Max(c=>c.Right),bottom=f.Controls.Cast<System.Windows.Forms.Control>().Max(c=>c.Bottom);
  T(n+" es veu tot",right<=f.ClientSize.Width&&bottom<=f.ClientSize.Height,true);
 }}
// Tots els missatges que pot donar EventCreator: cada codi de Google, amb i sense un intent dubtós abans, i els textos fixos de la finestra
static List<string> AllMessages(){
 var all=new HashSet<string>(NewEventForm.Texts);
 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 try{
  Draft ev=D("x","2026-12-16 10:00","2026-12-16 11:00"),ev2=D("y","2026-12-16 10:00","2026-12-16 11:00");
  Action<SaveResult> add=r=>{if(r!=null&&r.Message!=null)all.Add(r.Message);};
  int[] codes={200,400,401,403,404,408,409,410,429,500,502,503,504,599};
  foreach(int c in codes) foreach(bool before in new[]{false,true}) foreach(int g in new[]{200,404,500,-1}){
   int code=c,get=g; var f=new Fake(); bool first=before; EventCreator cr=new EventCreator(); string idd=cr.Id;
   f.Do=(m,u,body)=>{
    if(m=="GET"){ if(get<0)throw new IOException(G.Offline); return get==200?R(200,Echo(ev2.Body(idd,Mad))):R(get,"{}"); }
    if(first){first=false;throw new IOException(G.Offline);}
    return code==200?R(200,"<html>"):R(code,"{}"); };
   var acc=Acc(tmp);
   if(before) add(cr.Save(f.Send,acc,ev,Mad));
   add(cr.Save(f.Send,acc,ev,Mad));
   if(before){ f=new Fake(); first=true; cr=new EventCreator(); idd=cr.Id; f.Do=(m,u,body)=>{ if(m=="GET"){ if(get<0)throw new IOException(G.Offline); return get==200?R(200,Echo(ev.Body(idd,Mad))):R(get,"{}"); } if(first){first=false;throw new IOException(G.Offline);} return code==200?R(200,"<html>"):R(code,"{}"); };
    acc=Acc(tmp); add(cr.Save(f.Send,acc,ev,Mad)); add(cr.Save(f.Send,acc,ev2,Mad)); }
  }
  // Sense connexió abans d'enviar, amb i sense intent dubtós
  foreach(bool before in new[]{false,true}){
   var f=new Fake(); f.Do=(m,u,body)=>{throw new IOException(G.Offline);}; var cr=new EventCreator();
   if(before) add(cr.Save(f.Send,Acc(tmp),ev,Mad));
   var off=new GoogleAccount(tmp); off.Load();
   add(cr.Save((m,u,fo,be)=>{if(u==G.TokenUrl)throw new IOException(G.Offline);return f.Send(m,u,fo,be);},off,ev,Mad));
  }
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}
 return all.ToList();
}
static void FormTests(){
 var wa=new System.Drawing.Rectangle(0,0,1920,1032);
 FormFits("crear 1080p 100%",1f,wa);
 FormFits("crear 1080p 125%",1.25f,new System.Drawing.Rectangle(0,0,1920,1020));
 FormFits("crear 1080p 150%",1.5f,new System.Drawing.Rectangle(0,0,1920,1008));
 FormFits("crear 1366x768 125%",1.25f,new System.Drawing.Rectangle(0,0,1366,708));
 FormFits("crear 1280x720 150%",1.5f,new System.Drawing.Rectangle(0,0,1280,648));
 FormFits("crear segona pantalla 150%",1.5f,new System.Drawing.Rectangle(1920,-200,1920,1008));
 using(var f=new NewEventForm(new Store(),new DateTime(2026,12,20),new DateTime(2026,12,16,10,20,0),System.Drawing.SystemIcons.Application,a=>a(),1f,wa)){
  IntPtr h=f.Handle;
  T("crear: comença el dia triat a les 9",f.StartDay.Value==new DateTime(2026,12,20)&&f.StartTime.Value==new TimeSpan(9,0,0)&&f.EndDay.Value==new DateTime(2026,12,20)&&f.EndTime.Value==new TimeSpan(10,0,0),true);
  T("crear: enter desa i esc tanca",f.AcceptButton==f.SaveButton&&f.CancelButton==f.CancelBtn,true);
  var order=new System.Windows.Forms.Control[]{f.TitleField,f.AllDay,f.StartDay,f.StartTime,f.EndDay,f.EndTime,f.PlaceField,f.CancelBtn,f.SaveButton};
  bool inc=true; for(int i=1;i<order.Length;i++) if(order[i].TabIndex<=order[i-1].TabIndex) inc=false;
  T("crear: ordre del tabulador",inc&&f.TitleField.Box.TabStop&&f.StartDay.Box.TabStop&&!f.TitleField.TabStop,true);
  f.StartTime.Box.Text="15.30"; f.StartTime.Commit();
  T("crear: canviar l'hora d'inici mou el final",f.EndTime.Value==new TimeSpan(16,30,0)&&f.EndTime.Box.Text=="16:30",true);
  f.StartDay.Box.Text="22/12/2026"; f.StartDay.Commit();
  T("crear: canviar el dia d'inici mou el final",f.EndDay.Value==new DateTime(2026,12,22)&&f.Current().Start==new DateTime(2026,12,22,15,30,0)&&f.Current().End==new DateTime(2026,12,22,16,30,0),true);
  f.EndTime.Box.Text="14:00"; f.EndTime.Commit();
  T("crear: final abans de l'inici no es pot desar",f.Current().Problem(TimeZoneInfo.Local)!=null,true);
  f.EndTime.Box.Text="23:59"; f.EndTime.Commit(); f.StartTime.Box.Text="23:00"; f.StartTime.Commit();
  T("crear: durada que passa de mitjanit",f.EndDay.Value==new DateTime(2026,12,23)&&f.EndTime.Value==new TimeSpan(7,29,0),true);
  f.AllDay.Checked=true; var d=f.Current();
  T("crear: tot el dia",d.AllDay&&Json.Str(Json.Sub(Json.Obj(d.Body("abc",Mad)),"end"),"date")=="2026-12-24",true);
  f.StartDay.Box.Text="dia dolent"; T("crear: data que no s'entén",!f.StartDay.Commit()&&f.StartDay.Bad,true);
 }
 // Tots els missatges hi caben sencers
 var msgs=AllMessages();
 Console.WriteLine("   missatges diferents: "+msgs.Count+", el mes llarg de "+msgs.Max(x=>x.Length)+" caracters");
 T("s'han recollit els missatges",msgs.Count>=25&&msgs.Contains(NewEventForm.Saving)&&msgs.Any(x=>x.StartsWith("Aquest esdeveniment ja s'havia creat")),true);
 var scales=new[]{new{n="100%",k=1f,wa=new System.Drawing.Rectangle(0,0,1920,1032)},new{n="125%",k=1.25f,wa=new System.Drawing.Rectangle(0,0,1920,1020)},new{n="150%",k=1.5f,wa=new System.Drawing.Rectangle(0,0,1920,1008)}};
 foreach(var sc in scales) using(var f=new NewEventForm(new Store(),new DateTime(2026,12,20),new DateTime(2026,12,16,10,20,0),System.Drawing.SystemIcons.Application,a=>a(),sc.k,sc.wa)){
  IntPtr h=f.Handle; int h0=f.Height,area0=f.MsgArea.Height; var bad=new List<string>(); int tallest=0;
  foreach(string m in msgs){ f.Say(m,true); if(!f.MessageFits()) bad.Add(m); tallest=Math.Max(tallest,f.MsgArea.Height); }
  Console.WriteLine("   "+sc.n+": espai del missatge de "+area0+" a "+tallest+" px");
  foreach(string m in bad) Console.WriteLine("     no hi cap: "+m);
  T("tots els missatges hi caben sencers a "+sc.n,bad.Count==0,true);
  T("l'espai creix amb els llargs a "+sc.n,tallest>area0,true);
  f.Say("",false); T("i torna a la mida de sempre a "+sc.n,f.Height==h0&&f.MsgArea.Height==area0,true);
 }
 // Una pantalla molt petita: mai fora de l'area util (si cal, el missatge es desplaça)
 using(var f=new NewEventForm(new Store(),new DateTime(2026,12,20),new DateTime(2026,12,16,10,20,0),System.Drawing.SystemIcons.Application,a=>a(),1.5f,new System.Drawing.Rectangle(0,0,1280,560))){
  IntPtr h=f.Handle; bool inside=true; string longest=msgs.OrderByDescending(x=>x.Length).First();
  foreach(string m in msgs){ f.Say(m,true); if(!new System.Drawing.Rectangle(0,0,1280,560).Contains(f.Bounds)) inside=false; }
  f.Say(longest+" "+longest+" "+longest,true);
  T("pantalla petita: mai fora de l'area util",inside&&new System.Drawing.Rectangle(0,0,1280,560).Contains(f.Bounds)&&f.SaveButton.Bottom<=f.ClientSize.Height,true);
 }
 // Escriure dates i hores amb el teclat
 DateTime dd; TimeSpan tt; DateTime today=new DateTime(2026,12,16);
 T("data dd/mm/aaaa",DateBox.Parse("20/12/2026",today,out dd)&&dd==new DateTime(2026,12,20),true);
 T("data amb dia de la setmana",DateBox.Parse(DateBox.Format(new DateTime(2027,1,5)),today,out dd)&&dd==new DateTime(2027,1,5)&&DateBox.Format(new DateTime(2027,1,5))=="dt. 05/01/2027",true);
 T("data curta",DateBox.Parse("5/1/27",today,out dd)&&dd==new DateTime(2027,1,5)&&DateBox.Parse("24-12",today,out dd)&&dd==new DateTime(2026,12,24)&&DateBox.Parse("2027-03-28",today,out dd)&&dd==new DateTime(2027,3,28),true);
 T("data impossible",DateBox.Parse("30/02/2027",today,out dd)||DateBox.Parse("",today,out dd)||DateBox.Parse("demà",today,out dd)||DateBox.Parse("1/2/3/4",today,out dd)||DateBox.Parse("12/13/2026",today,out dd),false);
 T("hores",TimeBox.Parse("9:30",out tt)&&tt==new TimeSpan(9,30,0)&&TimeBox.Parse("9.30",out tt)&&tt==new TimeSpan(9,30,0)&&TimeBox.Parse("9h30",out tt)&&tt==new TimeSpan(9,30,0)&&TimeBox.Parse("930",out tt)&&tt==new TimeSpan(9,30,0)&&TimeBox.Parse("17",out tt)&&tt==new TimeSpan(17,0,0)&&TimeBox.Parse("0005",out tt)&&tt==new TimeSpan(0,5,0)&&TimeBox.Parse(" 18 h ",out tt)&&tt==new TimeSpan(18,0,0),true);
 T("hora impossible",TimeBox.Parse("24:00",out tt)||TimeBox.Parse("9:60",out tt)||TimeBox.Parse("",out tt)||TimeBox.Parse("abc",out tt)||TimeBox.Parse("9:3",out tt)||TimeBox.Parse("12345",out tt),false);
 T("fletxes de l'hora",TimeBox.Stepped(new TimeSpan(9,7,0),1,false)==new TimeSpan(9,15,0)&&TimeBox.Stepped(new TimeSpan(9,7,0),-1,false)==new TimeSpan(9,0,0)&&TimeBox.Stepped(new TimeSpan(9,0,0),-1,false)==new TimeSpan(8,45,0)&&TimeBox.Stepped(new TimeSpan(23,45,0),1,false)==TimeSpan.Zero&&TimeBox.Stepped(new TimeSpan(9,30,0),1,true)==new TimeSpan(10,0,0),true);
 // Llegible en tema clar i fosc (contrast WCAG de 4,5 com a minim)
 byte[] pal={153,235,255,0,76,194,255,0,0,145,248,0,0,120,212,0,0,103,192,0,0,62,146,0,0,26,104,0};
 foreach(bool dark in new[]{false,true}){
  Theme th=Theme.Make(dark,false,pal); string n=dark?"fosc":"clar";
  T("contrast "+n+": text dels camps",Contrast(th.Text,Field.Inside(th))>=4.5,true);
  T("contrast "+n+": etiquetes i avisos",Contrast(th.Text,th.Back)>=4.5&&Contrast(th.Due,th.Back)>=4.5&&Contrast(th.Soft,th.Back)>=4.5,true);
  T("contrast "+n+": dia i hora triats",Contrast(th.OnAccent,th.Accent)>=4.5,true);
 }
}

// ---- Editar i esborrar: sense connectar-se a Google, amb dades inventades ----
// Un Google fals: un sol esdeveniment, etag que canvia a cada canvi, PATCH que barreja com l'API (null treu el camp) i 412 si l'If-Match no coincideix
class GServer{
 public Dictionary<string,object> Item;public int N=1,Tokens;public bool Deleted,DropNext,OfflineNext;public int DeletedGet=404;
 public List<string> Log=new List<string>(),Urls=new List<string>(),Bodies=new List<string>();public Func<string,HttpReply> Before;
 public GServer(string json){Item=Json.Obj(json);}
 public string Etag{get{return Json.Str(Item,"etag");}}
 public HttpReply Send(string m,string u,string body,string bearer,string ifMatch){
  if(u==G.TokenUrl){Tokens++;return R(200,"{\"access_token\":\"tok"+(Tokens+1)+"\",\"expires_in\":3600}");}
  Log.Add(m+" "+(ifMatch??"-")+" "+bearer);Urls.Add(u);if(body!=null)Bodies.Add(body);
  if(OfflineNext){OfflineNext=false;throw new IOException(G.Offline);}
  if(Before!=null){var r=Before(m);if(r!=null)return r;}
  string id=Json.Str(Item,"id");
  if(!u.StartsWith(G.EventsUrl+"/"+Uri.EscapeDataString(id)+"?"))return R(404,"{}");
  HttpReply res;
  if(m=="GET")res=Deleted?(DeletedGet==200?R(200,"{\"id\":\""+id+"\",\"status\":\"cancelled\"}"):R(DeletedGet,"{}")):R(200,Json.Write(Item));
  else if(Deleted)res=R(410,"{}");
  else if(ifMatch!=Etag)res=R(412,"{\"error\":{\"code\":412,\"message\":\"Precondition Failed\"}}");
  else if(m=="PATCH"){Merge(Item,Json.Obj(body));Item["etag"]="\"e"+(++N)+"\"";res=R(200,Json.Write(Item));}
  else if(m=="DELETE"){Deleted=true;res=R(204,"");}
  else res=R(400,"{}");
  if(DropNext&&m!="GET"){DropNext=false;throw new IOException(G.Offline);} // Google ho ha fet, pero la resposta no arriba
  return res;}
 static void Merge(Dictionary<string,object> to,Dictionary<string,object> from){foreach(var kv in from){var sub=kv.Value as Dictionary<string,object>;
  if(kv.Value==null)to.Remove(kv.Key);else if(sub!=null&&to.ContainsKey(kv.Key)&&to[kv.Key] is Dictionary<string,object>)Merge((Dictionary<string,object>)to[kv.Key],sub);else to[kv.Key]=kv.Value;}}
 // Un canvi fet des d'un altre lloc
 public void Elsewhere(string k,object v){if(v==null)Item.Remove(k);else Item[k]=v;Item["etag"]="\"e"+(++N)+"\"";}
 public int Writes{get{return Log.Count(x=>!x.StartsWith("GET"));}}
}
static string Ev(string id,string extra){return "{\"id\":\""+id+"\",\"etag\":\"\\\"e1\\\"\",\"status\":\"confirmed\",\"eventType\":\"default\",\"organizer\":{\"self\":true},\"summary\":\"Reunió secreta\",\"location\":\"Aula 3\",\"htmlLink\":\"https://www.google.com/calendar/event?eid=x\",\"description\":\"No s'ha de perdre\",\"colorId\":\"5\",\"reminders\":{\"useDefault\":false,\"overrides\":[{\"method\":\"popup\",\"minutes\":5}]},\"start\":{\"dateTime\":\"2026-12-16T10:00:00+01:00\",\"timeZone\":\"Europe/Madrid\"},\"end\":{\"dateTime\":\"2026-12-16T11:00:00+01:00\",\"timeZone\":\"Europe/Madrid\"}"+extra+"}";}
static string AllDayEv(string id){return "{\"id\":\""+id+"\",\"etag\":\"\\\"e1\\\"\",\"status\":\"confirmed\",\"eventType\":\"default\",\"organizer\":{\"self\":true},\"summary\":\"Festa\",\"start\":{\"date\":\"2026-12-24\"},\"end\":{\"date\":\"2026-12-26\"}}";}
static bool NotBoth(Dictionary<string,object> p){return p==null||!(p.ContainsKey("date")&&p["date"]!=null&&p.ContainsKey("dateTime")&&p["dateTime"]!=null);}
static System.Collections.ArrayList Guests(){return new System.Collections.ArrayList{new Dictionary<string,object>{{"self",true}},new Dictionary<string,object>()};}
static void Editing(){
 // El cos del PATCH: nomes el que ha canviat
 var b0=Draft.FromEvent(GEvent.From(Item(Ev("a",""))));
 T("editar: dades llegides",b0.Title=="Reunió secreta"&&b0.Location=="Aula 3"&&!b0.AllDay&&b0.Start==new DateTime(2026,12,16,10,0,0)&&b0.End==new DateTime(2026,12,16,11,0,0),true);
 T("editar: sense canvis no hi ha cos",b0.Copy().PatchBody(b0,Mad)==null,true);
 var d=b0.Copy();d.Title="  Reunió secreta \r\n";T("editar: espais no compten com a canvi",d.PatchBody(b0,Mad)==null,true);
 d=b0.Copy();d.Title="Nou títol";var pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: nomes el titol",pb.Count==1&&Json.Str(pb,"summary")=="Nou títol",true);
 d=b0.Copy();d.Location="Aula 5";pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: nomes el lloc",pb.Count==1&&Json.Str(pb,"location")=="Aula 5",true);
 d=b0.Copy();d.Title="";d.Location="  ";pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: buidar titol i lloc (null)",pb.Count==2&&pb.ContainsKey("summary")&&pb["summary"]==null&&pb.ContainsKey("location")&&pb["location"]==null,true);
 d=b0.Copy();d.MoveStart(d.StartDay,new TimeSpan(15,30,0));pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: canvi d'hora",pb.Count==2&&Json.Str(Json.Sub(pb,"start"),"dateTime")=="2026-12-16T15:30:00+01:00"&&Json.Str(Json.Sub(pb,"end"),"dateTime")=="2026-12-16T16:30:00+01:00"&&Json.Sub(pb,"start").ContainsKey("date")&&Json.Sub(pb,"start")["date"]==null,true);
 d=b0.Copy();d.EndTime=new TimeSpan(12,0,0);pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: nomes el final",pb.Count==1&&pb.ContainsKey("end")&&Json.Str(Json.Sub(pb,"end"),"dateTime")=="2026-12-16T12:00:00+01:00",true);
 d=b0.Copy();d.MoveStart(new DateTime(2027,7,1),new TimeSpan(10,0,0));pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: canvi a l'estiu (+02:00)",Json.Str(Json.Sub(pb,"start"),"dateTime")=="2027-07-01T10:00:00+02:00",true);
 d=b0.Copy();d.AllDay=true;pb=Json.Obj(d.PatchBody(b0,Mad));
 T("editar: amb hora a tot el dia",Json.Str(Json.Sub(pb,"start"),"date")=="2026-12-16"&&Json.Sub(pb,"start").ContainsKey("dateTime")&&Json.Sub(pb,"start")["dateTime"]==null&&Json.Str(Json.Sub(pb,"end"),"date")=="2026-12-17"&&Json.Sub(pb,"end")["dateTime"]==null&&!pb.ContainsKey("summary"),true);
 var ga=Draft.FromEvent(GEvent.From(Item(AllDayEv("t"))));
 T("editar: tot el dia es llegeix amb l'ultim dia inclos",ga.AllDay&&ga.StartDay==new DateTime(2026,12,24)&&ga.EndDay==new DateTime(2026,12,25),true);
 d=ga.Copy();d.AllDay=false;pb=Json.Obj(d.PatchBody(ga,Mad));
 T("editar: tot el dia a amb hora",Json.Str(Json.Sub(pb,"start"),"dateTime")=="2026-12-24T09:00:00+01:00"&&Json.Sub(pb,"start")["date"]==null&&Json.Str(Json.Sub(pb,"end"),"dateTime")=="2026-12-25T10:00:00+01:00"&&Json.Sub(pb,"end")["date"]==null,true);
 d=ga.Copy();d.EndDay=new DateTime(2026,12,27);pb=Json.Obj(d.PatchBody(ga,Mad));
 T("editar: allargar un de tot el dia (final exclusiu)",pb.Count==1&&Json.Str(Json.Sub(pb,"end"),"date")=="2026-12-28",true);

 // Adreces: l'id de l'aparicio, sendUpdates=none, nomes Google, i dels convidats nomes "self"
 string inst="rep_20261219T090000Z";
 T("editar: adreces",EventEditor.PatchUrl(inst).StartsWith(G.EventsUrl+"/"+inst+"?")&&EventEditor.PatchUrl(inst).Contains("sendUpdates=none")&&EventEditor.DeleteUrl(inst).StartsWith(G.EventsUrl+"/"+inst+"?")&&EventEditor.DeleteUrl(inst).Contains("sendUpdates=none")&&G.Allowed(EventEditor.PatchUrl(inst))&&G.Allowed(EventEditor.DeleteUrl(inst))&&G.Allowed(EventEditor.ReadUrl(inst)),true);
 T("editar: demana el minim",EventEditor.ReadFields.Contains("attendees(self)")&&EventEditor.ReadFields.Contains("organizer(self)")&&!EventEditor.ReadFields.Contains("email")&&!EventEditor.ReadFields.Contains("displayName")&&!EventEditor.ReadFields.Contains("description"),true);

 // Quins es poden editar
 Func<string,string> why=x=>EventEditor.WhyNot(Item(Ev("a",x)));
 Func<string,string,string> whyR=(a,b)=>EventEditor.WhyNot(Item(Ev("a","").Replace(a,b)));
 T("editable: propi i sense convidats",why("")==null&&why(",\"attendees\":[]")==null&&why(",\"attendeesOmitted\":false,\"locked\":false,\"privateCopy\":false")==null,true);
 T("no editable: aniversari",whyR("\"default\"","\"birthday\"")==EventEditor.Birthday,true);
 T("no editable: de Gmail",whyR("\"default\"","\"fromGmail\"")==EventEditor.FromGmail,true);
 T("no editable: altres tipus",whyR("\"default\"","\"outOfOffice\"")==EventEditor.OtherType&&whyR("\"default\"","\"focusTime\"")==EventEditor.OtherType&&whyR(",\"eventType\":\"default\"","")==EventEditor.OtherType,true);
 T("no editable: d'una altra persona",whyR("{\"self\":true}","{}")==EventEditor.NotYours&&whyR(",\"organizer\":{\"self\":true}","")==EventEditor.NotYours&&whyR("{\"self\":true}","{\"self\":false}")==EventEditor.NotYours,true);
 T("no editable: amb convidats",why(",\"attendees\":[{\"self\":true},{}]")==EventEditor.Guests&&why(",\"attendees\":[{}]")==EventEditor.Guests&&why(",\"attendeesOmitted\":true")==EventEditor.Guests&&why(",\"attendees\":\"?\"")==EventEditor.Guests,true);
 T("no editable: bloquejat i copia privada",why(",\"locked\":true")==EventEditor.Locked&&why(",\"privateCopy\":true")==EventEditor.PrivateCopy,true);
 T("no editable: la serie",why(",\"recurrence\":[\"RRULE:FREQ=WEEKLY\"]")==EventEditor.Series,true);

 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 try{
  var acc=Acc(tmp); EditResult r; EventEditor ed; GServer s; int w;
  // Llegir abans d'editar
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); r=ed.Load(s.Send,acc);
  T("llegir: es pot editar",r.Outcome==EditOutcome.Loaded&&ed.Editable&&ed.Etag=="\"e1\""&&ed.Base.Title=="Reunió secreta"&&s.Log.Count==1&&s.Log[0].StartsWith("GET - ")&&s.Urls[0]==EventEditor.ReadUrl("ev1"),true);
  s=new GServer(Ev("ev1","")); s.Deleted=true; r=new EventEditor("ev1",null).Load(s.Send,acc); T("llegir: 404, ja no existeix",r.Outcome==EditOutcome.Gone,true);
  s.DeletedGet=410; r=new EventEditor("ev1",null).Load(s.Send,acc); T("llegir: 410, ja no existeix",r.Outcome==EditOutcome.Gone,true);
  s.DeletedGet=200; r=new EventEditor("ev1",null).Load(s.Send,acc); T("llegir: cancel.lat, ja no existeix",r.Outcome==EditOutcome.Gone,true);
  s=new GServer(Ev("ev1","")); s.OfflineNext=true; ed=new EventEditor("ev1",null); r=ed.Load(s.Send,acc);
  T("llegir: sense connexio no deixa editar",r.Outcome==EditOutcome.Failed&&!ed.Editable&&r.Message==EventEditor.NoConnectionRead,true);
  T("llegir: sense connexio no deixa desar ni esborrar",ed.Save(s.Send,acc,b0,Mad).Outcome==EditOutcome.Blocked&&ed.Delete(s.Send,acc,false).Outcome==EditOutcome.Blocked&&s.Writes==0,true);
  s=new GServer(Ev("ev1",",\"attendees\":[{\"self\":true},{}]")); ed=new EventEditor("ev1",null); r=ed.Load(s.Send,acc);
  T("llegir: amb convidats no es pot editar",r.Outcome==EditOutcome.Blocked&&r.Message==EventEditor.Guests&&!ed.Editable,true);
  T("llegir: amb convidats no s'envia res",ed.Save(s.Send,acc,b0,Mad).Outcome==EditOutcome.Blocked&&ed.Delete(s.Send,acc,false).Outcome==EditOutcome.Blocked&&s.Writes==0,true);
  s=new GServer(Ev("ev1","")); s.Before=m=>R(503,""); r=new EventEditor("ev1",null).Load(s.Send,acc); T("llegir: error de Google",r.Outcome==EditOutcome.Failed,true);
  s=new GServer(Ev("ev1","")); s.Before=m=>R(401,"{}"); var accR=Acc(tmp); r=new EventEditor("ev1",null).Load(s.Send,accR);
  T("llegir: 401 dos cops, cal reconnectar",r.Outcome==EditOutcome.Reconnect&&s.Tokens==1&&accR.NeedsReconnect,true);

  // Desar: nomes els camps canviats, amb If-Match i sendUpdates=none; la resta es conserva
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc);
  d=ed.Base.Copy(); d.Title="Nou títol"; r=ed.Save(s.Send,acc,d,Mad);
  T("desar: canvi de titol",r.Outcome==EditOutcome.Saved&&Json.Str(s.Item,"summary")=="Nou títol"&&s.Log.Count==2&&s.Log[1]=="PATCH \"e1\" tok1"&&s.Urls[1]==EventEditor.PatchUrl("ev1"),true);
  T("desar: nomes el titol al cos",Json.Obj(s.Bodies[0]).Count==1,true);
  T("desar: es conserva la resta",Json.Str(s.Item,"description")=="No s'ha de perdre"&&Json.Str(s.Item,"colorId")=="5"&&Json.Sub(s.Item,"reminders")!=null&&Json.Str(s.Item,"location")=="Aula 3",true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc);
  r=ed.Save(s.Send,acc,ed.Base.Copy(),Mad); T("desar: sense canvis no envia res",r.Outcome==EditOutcome.NoChanges&&s.Log.Count==1,true);
  d=ed.Base.Copy(); d.Title=""; d.Location=""; r=ed.Save(s.Send,acc,d,Mad);
  T("desar: buidar titol i lloc",r.Outcome==EditOutcome.Saved&&!s.Item.ContainsKey("summary")&&!s.Item.ContainsKey("location"),true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc);
  d=ed.Base.Copy(); d.AllDay=true; r=ed.Save(s.Send,acc,d,Mad);
  T("desar: a tot el dia, sense date i dateTime alhora",r.Outcome==EditOutcome.Saved&&NotBoth(Json.Sub(s.Item,"start"))&&NotBoth(Json.Sub(s.Item,"end"))&&Json.Str(Json.Sub(s.Item,"start"),"date")=="2026-12-16"&&!Json.Sub(s.Item,"start").ContainsKey("dateTime"),true);
  ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); d=ed.Base.Copy(); d.AllDay=false; r=ed.Save(s.Send,acc,d,Mad);
  T("desar: i tornar a amb hora",r.Outcome==EditOutcome.Saved&&NotBoth(Json.Sub(s.Item,"start"))&&NotBoth(Json.Sub(s.Item,"end"))&&!Json.Sub(s.Item,"start").ContainsKey("date")&&Json.Str(Json.Sub(s.Item,"start"),"dateTime")=="2026-12-16T09:00:00+01:00",true);
  // 401: renova el token un cop i repeteix amb el mateix If-Match
  s=new GServer(Ev("ev1","")); var acc401=Acc(tmp); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc401); int calls=0;
  s.Before=m=>{if(m=="PATCH"&&calls++==0)return R(401,"{}");return null;};
  d=ed.Base.Copy(); d.Title="x"; r=ed.Save(s.Send,acc401,d,Mad);
  T("desar: 401 renova i repeteix un cop",r.Outcome==EditOutcome.Saved&&s.Tokens==1&&s.Log.Count(x=>x.StartsWith("PATCH"))==2&&s.Log[2]=="PATCH \"e1\" tok2",true);
  s=new GServer(Ev("ev1","")); var acc401b=Acc(tmp); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc401b); s.Before=m=>m=="PATCH"?R(401,"{}"):null;
  r=ed.Save(s.Send,acc401b,d,Mad); T("desar: 401 dos cops, cal reconnectar",r.Outcome==EditOutcome.Reconnect&&s.Log.Count(x=>x.StartsWith("PATCH"))==2&&acc401b.NeedsReconnect,true);
  // 404 i 410: esborrat des d'un altre lloc
  foreach(int code in new[]{404,410}){ s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); int c2=code; s.Before=m=>m=="PATCH"?R(c2,"{}"):null;
   r=ed.Save(s.Send,acc,d,Mad); T("desar: "+code+", ja no existeix",r.Outcome==EditOutcome.Gone&&r.Message==EventEditor.GoneMsg&&s.Writes==1,true);}
  // 412 amb els mateixos canvis: es dona per desat
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("summary","Nou títol");
  d=ed.Base.Copy(); d.Title="Nou títol"; r=ed.Save(s.Send,acc,d,Mad);
  T("412 amb els mateixos canvis: desat",r.Outcome==EditOutcome.Saved&&s.Writes==1&&s.Log[2].StartsWith("GET"),true);
  // 412 amb altres canvis: no sobreescriu, avisa i deixa triar
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("location","Una altra aula");
  d=ed.Base.Copy(); d.Title="El meu títol"; r=ed.Save(s.Send,acc,d,Mad);
  T("412 amb altres canvis: no sobreescriu",r.Outcome==EditOutcome.Conflict&&ed.Latest!=null&&Json.Str(s.Item,"summary")=="Reunió secreta"&&Json.Str(s.Item,"location")=="Una altra aula"&&s.Writes==1,true);
  T("412: diu quin camp ha canviat Google, sense el contingut",r.Message==EventEditor.ConflictText(Draft.PlaceChanged)&&r.Message.Contains("Ha canviat: lloc.")&&!r.Message.Contains("Una altra aula")&&!r.Message.Contains("Aula 3"),true);
  ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("412 en camps diferents: desar la meva nomes posa el titol",r.Outcome==EditOutcome.Saved&&Json.Str(s.Item,"summary")=="El meu títol"&&Json.Str(s.Item,"location")=="Una altra aula"&&s.Log[s.Log.Count-1].StartsWith("PATCH \"e2\"")&&Json.Obj(s.Bodies[s.Bodies.Count-1]).Count==1&&s.Writes==2,true);
  // Usar la de Google: la versio nova passa a ser el punt de partida
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("location","Una altra aula"); ed.Save(s.Send,acc,d,Mad);
  ed.TakeGoogle(); T("412: carregar la versio de Google",ed.Base.Location=="Una altra aula"&&ed.Orig.Location=="Una altra aula"&&ed.Etag==s.Etag,true);
  r=ed.Save(s.Send,acc,ed.Base.Copy(),Mad); T("412: la de Google sense tocar no envia res",r.Outcome==EditOutcome.NoChanges&&s.Writes==1,true);
  // L'hora canviada des d'un altre lloc es manté si l'usuari nomes ha canviat el titol
  Func<string,Dictionary<string,object>> At=t=>new Dictionary<string,object>{{"dateTime","2026-12-16T"+t+":00+01:00"},{"timeZone","Europe/Madrid"}};
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("start",At("12:00")); s.Elsewhere("end",At("13:00"));
  d=ed.Base.Copy(); d.Title="Nomes el titol"; r=ed.Save(s.Send,acc,d,Mad);
  T("412: Ha canviat: data i hora",r.Outcome==EditOutcome.Conflict&&r.Message.Contains("Ha canviat: data i hora.")&&!r.Message.Contains("12:00"),true);
  ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("412: no torna a posar l'hora antiga",r.Outcome==EditOutcome.Saved&&Json.Str(Json.Sub(s.Item,"start"),"dateTime")=="2026-12-16T12:00:00+01:00"&&Json.Str(Json.Sub(s.Item,"end"),"dateTime")=="2026-12-16T13:00:00+01:00"&&Json.Str(s.Item,"summary")=="Nomes el titol"&&Json.Obj(s.Bodies[s.Bodies.Count-1]).Count==1,true);
  // El mateix camp: guanya el de l'usuari, i la resta es queda com la te Google
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("summary","De Google"); s.Elsewhere("colorId","9");
  d=ed.Base.Copy(); d.Title="El meu"; r=ed.Save(s.Send,acc,d,Mad);
  T("412 al mateix camp: Ha canviat: titol",r.Outcome==EditOutcome.Conflict&&r.Message.Contains("Ha canviat: títol.")&&!r.Message.Contains("De Google"),true);
  ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("412 al mateix camp: desar la meva",r.Outcome==EditOutcome.Saved&&Json.Str(s.Item,"summary")=="El meu"&&Json.Str(s.Item,"location")=="Aula 3"&&Json.Str(s.Item,"colorId")=="9",true);
  // Inici, final i tot el dia van junts
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("end",At("12:00"));
  d=ed.Base.Copy(); d.AllDay=true; ed.Save(s.Send,acc,d,Mad); ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("412 i l'usuari passa a tot el dia: tot el bloc es seu",r.Outcome==EditOutcome.Saved&&NotBoth(Json.Sub(s.Item,"start"))&&NotBoth(Json.Sub(s.Item,"end"))&&Json.Str(Json.Sub(s.Item,"start"),"date")=="2026-12-16"&&Json.Str(Json.Sub(s.Item,"end"),"date")=="2026-12-17",true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("start",At("09:00"));
  d=ed.Base.Copy(); d.EndTime=new TimeSpan(12,0,0); ed.Save(s.Send,acc,d,Mad); ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("412: l'usuari canvia el final i Google l'inici, queda el bloc de l'usuari",r.Outcome==EditOutcome.Saved&&Json.Str(Json.Sub(s.Item,"start"),"dateTime")=="2026-12-16T10:00:00+01:00"&&Json.Str(Json.Sub(s.Item,"end"),"dateTime")=="2026-12-16T12:00:00+01:00",true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("start",At("09:00")); s.Elsewhere("location","Una altra");
  d=ed.Base.Copy(); d.Title="Meu"; ed.Save(s.Send,acc,d,Mad); ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("412: si l'usuari no toca les dates, es queden les de Google",r.Outcome==EditOutcome.Saved&&Json.Str(Json.Sub(s.Item,"start"),"dateTime")=="2026-12-16T09:00:00+01:00"&&Json.Str(Json.Sub(s.Item,"end"),"dateTime")=="2026-12-16T11:00:00+01:00"&&Json.Str(s.Item,"location")=="Una altra",true);
  // Dos conflictes seguits
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("location","Primer canvi");
  d=ed.Base.Copy(); d.Title="El meu títol"; r=ed.Save(s.Send,acc,d,Mad); bool c1=r.Outcome==EditOutcome.Conflict&&r.Message.Contains("Ha canviat: lloc.");
  ed.KeepMine(); s.Elsewhere("start",At("15:00")); s.Elsewhere("end",At("16:00")); r=ed.Save(s.Send,acc,d,Mad);
  T("dos conflictes: el segon diu nomes el que ha canviat despres",c1&&r.Outcome==EditOutcome.Conflict&&r.Message.Contains("Ha canviat: data i hora.")&&!r.Message.Contains("lloc,")&&!r.Message.Contains("lloc."),true);
  ed.KeepMine(); r=ed.Save(s.Send,acc,d,Mad);
  T("dos conflictes: nomes el titol, i la resta com la te Google",r.Outcome==EditOutcome.Saved&&Json.Str(s.Item,"summary")=="El meu títol"&&Json.Str(s.Item,"location")=="Primer canvi"&&Json.Str(Json.Sub(s.Item,"start"),"dateTime")=="2026-12-16T15:00:00+01:00"&&Json.Obj(s.Bodies[s.Bodies.Count-1]).Count==1&&s.Writes==3,true);
  // Els textos del conflicte
  T("ha canviat: diversos camps",EventEditor.WhatChanged(Draft.TitleChanged|Draft.PlaceChanged|Draft.StartChanged)=="Ha canviat: títol, lloc, data i hora. "&&EventEditor.WhatChanged(Draft.TitleChanged|Draft.PlaceChanged)=="Ha canviat: títol i lloc. "&&EventEditor.WhatChanged(Draft.EndChanged)=="Ha canviat: data i hora. "&&EventEditor.WhatChanged(0).Contains("no es veu"),true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("description","Una altra");
  d=ed.Base.Copy(); d.Title="x"; r=ed.Save(s.Send,acc,d,Mad);
  T("412 per un camp que no es veu",r.Outcome==EditOutcome.Conflict&&r.Message.Contains("no es veu")&&!r.Message.Contains("Una altra"),true);
  // 412 i ara no es pot editar (algu hi ha posat convidats)
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("attendees",Guests());
  r=ed.Save(s.Send,acc,d,Mad); T("412 i ara amb convidats: no s'envia",r.Outcome==EditOutcome.Blocked&&r.Message.EndsWith(EventEditor.Guests)&&s.Writes==1&&!ed.Editable,true);
  // Talls de connexio
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.OfflineNext=true;
  d=ed.Base.Copy(); d.Title="Tallat"; r=ed.Save(s.Send,acc,d,Mad);
  T("tall: sense saber-ho no diu ni que si ni que no",r.Outcome==EditOutcome.Unsure&&ed.Pending&&!r.Message.Contains("No s'ha desat")&&!r.Message.Contains("S'ha desat"),true);
  r=ed.Save(s.Send,acc,d,Mad);
  T("tall: en tornar a desar, comprova i desa",r.Outcome==EditOutcome.Saved&&s.Log[s.Log.Count-2].StartsWith("GET")&&Json.Str(s.Item,"summary")=="Tallat"&&!ed.Pending,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.DropNext=true;
  r=ed.Save(s.Send,acc,d,Mad); T("tall despres de desar: no se sap",r.Outcome==EditOutcome.Unsure&&ed.Pending&&Json.Str(s.Item,"summary")=="Tallat",true);
  w=s.Writes; r=ed.Save(s.Send,acc,d,Mad);
  T("tall despres de desar: la comprovacio diu que s'ha desat, sense reenviar",r.Outcome==EditOutcome.Saved&&s.Writes==w&&!ed.Pending,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.DropNext=true; ed.Save(s.Send,acc,d,Mad);
  var d2=d.Copy(); d2.Location="Aula 9"; w=s.Writes; r=ed.Save(s.Send,acc,d2,Mad);
  T("tall i despres un altre canvi: nomes envia el que falta",r.Outcome==EditOutcome.Saved&&s.Writes==w+1&&Json.Obj(s.Bodies[s.Bodies.Count-1]).Count==1&&Json.Str(s.Item,"location")=="Aula 9"&&Json.Str(s.Item,"summary")=="Tallat",true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Before=m=>m=="PATCH"?R(503,""):null;
  r=ed.Save(s.Send,acc,d,Mad); T("503: no se sap i no reintenta",r.Outcome==EditOutcome.Unsure&&s.Writes==1&&ed.Pending,true);
  s.Before=m=>m=="GET"?R(500,""):null; r=ed.Save(s.Send,acc,d,Mad);
  T("503 i la comprovacio falla: encara no se sap, no envia",r.Outcome==EditOutcome.Unsure&&r.Message.Contains("Encara no se sap")&&s.Writes==1,true);
  s.Before=null; r=ed.Save(s.Send,acc,d,Mad); T("503 i despres: no s'havia desat, ara si",r.Outcome==EditOutcome.Saved&&s.Writes==2,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.DropNext=true; ed.Save(s.Send,acc,d,Mad); s.Elsewhere("summary","Un altre");
  r=ed.Save(s.Send,acc,d,Mad); T("tall i canviat des d'un altre lloc: conflicte",r.Outcome==EditOutcome.Conflict&&Json.Str(s.Item,"summary")=="Un altre",true);
  // Sense connexio abans d'enviar (renovant el token): segur que no s'ha desat
  var old=Acc(tmp); s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,old);
  old.Accept(new TokenSet{Access="vell",Refresh="1//r",ExpiresUtc=DateTime.UtcNow.AddMinutes(-5)});
  r=ed.Save((m,u,f,b,im)=>{if(u==G.TokenUrl)throw new IOException(G.Offline);return s.Send(m,u,f,b,im);},old,d,Mad);
  T("sense connexio abans d'enviar: no s'ha desat",r.Outcome==EditOutcome.Failed&&r.Message.Contains("No s'ha desat")&&s.Writes==0&&!ed.Pending,true);
  foreach(int code in new[]{400,403,429}){ s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); int c3=code; s.Before=m=>m=="PATCH"?R(c3,"{}"):null;
   r=ed.Save(s.Send,acc,d,Mad); T("desar: "+code+" no reintenta",r.Outcome==EditOutcome.Failed&&s.Writes==1&&!ed.Pending,true);}

  // Esborrar
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); r=ed.Delete(s.Send,acc,false);
  T("esborrar: amb If-Match i sendUpdates=none",r.Outcome==EditOutcome.Deleted&&s.Deleted&&s.Log[1]=="DELETE \"e1\" tok1"&&s.Urls[1]==EventEditor.DeleteUrl("ev1"),true);
  foreach(int code in new[]{404,410}){ s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); int c4=code; s.Before=m=>m=="DELETE"?R(c4,"{}"):null;
   r=ed.Delete(s.Send,acc,false); T("esborrar: "+code+" vol dir que ja no hi es",r.Outcome==EditOutcome.Deleted&&s.Writes==1,true);}
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Elsewhere("summary","Canviat");
  r=ed.Delete(s.Send,acc,false);
  T("esborrar: 412, ha canviat i no s'esborra",r.Outcome==EditOutcome.Changed&&!s.Deleted&&ed.Latest!=null&&Json.Str(r.Item,"summary")=="Canviat",true);
  r=ed.Delete(s.Send,acc,true); T("esborrar: confirmat amb les dades noves",r.Outcome==EditOutcome.Deleted&&s.Deleted&&s.Log[s.Log.Count-1].StartsWith("DELETE \"e2\""),true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); bool first412=true;
  s.Before=m=>{if(m=="DELETE"&&first412){first412=false;s.Deleted=true;return R(412,"{}");}return null;};
  r=ed.Delete(s.Send,acc,false); T("esborrar: 412 i ja no hi es",r.Outcome==EditOutcome.Deleted,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.DropNext=true;
  r=ed.Delete(s.Send,acc,false); T("esborrar: tall, no se sap",r.Outcome==EditOutcome.Unsure&&ed.Pending&&!r.Message.Contains("No s'ha esborrat"),true);
  w=s.Writes; r=ed.Delete(s.Send,acc,false); T("esborrar: tall i comprovacio, ja esborrat sense reenviar",r.Outcome==EditOutcome.Deleted&&s.Writes==w,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.OfflineNext=true; ed.Delete(s.Send,acc,false);
  r=ed.Delete(s.Send,acc,false); T("esborrar: tall abans d'arribar i comprovacio, l'esborra",r.Outcome==EditOutcome.Deleted&&s.Writes==2&&s.Deleted,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.DropNext=true; ed.Delete(s.Send,acc,false);
  r=ed.Save(s.Send,acc,d,Mad); T("esborrar amb tall i despres desar: diu que s'ha esborrat",r.Outcome==EditOutcome.Deleted&&s.Writes==1,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.Before=m=>m=="DELETE"?R(503,""):null;
  r=ed.Delete(s.Send,acc,false); T("esborrar: 503 no reintenta",r.Outcome==EditOutcome.Unsure&&s.Writes==1,true);
  s=new GServer(Ev("ev1","")); ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); s.DropNext=true; d=ed.Base.Copy(); d.Title="Tallat"; ed.Save(s.Send,acc,d,Mad);
  w=s.Writes; r=ed.Delete(s.Send,acc,false); T("desar amb tall i despres esborrar: comprova i esborra amb l'etag nou",r.Outcome==EditOutcome.Deleted&&s.Deleted&&s.Writes==w+1,true);

  // Repeticions: nomes l'aparicio, mai la serie
  s=new GServer(Ev(inst,",\"recurringEventId\":\"rep\"")); ed=new EventEditor(inst,"rep"); r=ed.Load(s.Send,acc);
  T("aparicio: es pot editar",r.Outcome==EditOutcome.Loaded&&ed.Recurring,true);
  d=ed.Base.Copy(); d.Title="Nomes avui"; ed.Save(s.Send,acc,d,Mad); s.Elsewhere("x","y"); ed.Delete(s.Send,acc,false); ed.Delete(s.Send,acc,true);
  T("aparicio: tot va a l'id de l'aparicio",s.Writes==3&&s.Deleted&&s.Urls.All(u=>u.StartsWith(G.EventsUrl+"/"+inst+"?")),true);
  T("aparicio: mai a la serie",!s.Urls.Any(u=>u.StartsWith(G.EventsUrl+"/rep?")),true);
  T("comprovacio: mai la serie",!EventEditor.SafeTarget("rep",null,Item(Ev("rep",",\"recurrence\":[\"RRULE:FREQ=DAILY\"]")))&&!EventEditor.SafeTarget("rep","rep",Item(Ev("rep","")))&&!EventEditor.SafeTarget("rep",null,Item(Ev("rep",",\"recurringEventId\":\"rep\"")))&&!EventEditor.SafeTarget("a",null,Item(Ev("b","")))&&!EventEditor.SafeTarget("",null,Item(Ev("","")))&&EventEditor.SafeTarget(inst,"rep",Item(Ev(inst,",\"recurringEventId\":\"rep\""))),true);
  s=new GServer(Ev("rep",",\"recurrence\":[\"RRULE:FREQ=WEEKLY\"]")); ed=new EventEditor("rep",null); r=ed.Load(s.Send,acc);
  T("serie llegida: no es pot editar",r.Outcome==EditOutcome.Blocked&&r.Message==EventEditor.Series,true);
  T("serie llegida: no s'envia res",ed.Save(s.Send,acc,b0,Mad).Outcome==EditOutcome.Blocked&&ed.Delete(s.Send,acc,false).Outcome==EditOutcome.Blocked&&s.Writes==0,true);
  s=new GServer(Ev("rep","")); ed=new EventEditor("rep","rep"); r=ed.Load(s.Send,acc);
  T("id igual que la serie: no es pot editar",r.Outcome==EditOutcome.Blocked&&r.Message==EventEditor.SeriesGuard&&s.Writes==0,true);
  // Una aparicio que, en tornar a llegir-la despres d'un 412, porta "recurrence": no s'hi envia res
  s=new GServer(Ev(inst,",\"recurringEventId\":\"rep\"")); ed=new EventEditor(inst,"rep"); ed.Load(s.Send,acc); s.Elsewhere("recurrence",new System.Collections.ArrayList{"RRULE:FREQ=DAILY"});
  r=ed.Delete(s.Send,acc,false); w=s.Writes; T("412 i ara porta recurrence: no s'esborra",r.Outcome==EditOutcome.Blocked&&ed.Delete(s.Send,acc,true).Outcome==EditOutcome.Blocked&&s.Writes==w&&!s.Deleted,true);
  T("nomes a google",s.Urls.All(u=>G.Allowed(u)),true);
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}

 // Missatges sense dades de l'esdeveniment ni tokens
 var msgs=EditMessages();
 T("missatges sense titol, lloc ni token",msgs.All(x=>!x.Contains("Reunió secreta")&&!x.Contains("Aula")&&!x.Contains("tok")&&!x.Contains("ev1")),true);

 // Una actualitzacio que ja estava en marxa no desfa l'edicio ni fa reapareixer l'esborrat
 var cal=new GoogleCal(); DateTime ua=new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc),ub=new DateTime(2027,1,1,0,0,0,DateTimeKind.Utc);
 Func<List<Dictionary<string,object>>> before=()=>new List<Dictionary<string,object>>{Item(Ev("ed","")),Item(Ev("es","").Replace("Reunió secreta","Per esborrar"))};
 cal.Merge(ua,ub,before());
 int since=cal.Version;
 cal.Add(Item(Ev("ed","").Replace("Reunió secreta","Editat"))); cal.Remove("es");
 cal.Merge(ua,ub,before(),since);
 T("actualitzacio simultania: no desfa l'edicio",cal.Events["ed"].Title=="Editat",true);
 T("actualitzacio simultania: no reapareix l'esborrat",!cal.Events.ContainsKey("es"),true);
 cal.Merge(ua,ub,new List<Dictionary<string,object>>{Item(Ev("ed","").Replace("Reunió secreta","Canviat a Google"))},cal.Version);
 T("la seguent actualitzacio porta el que hi ha a Google",cal.Events["ed"].Title=="Canviat a Google"&&!cal.Events.ContainsKey("es"),true);
 cal.Add(Item(Ev("ed",",\"attendees\":[{\"self\":true}]")));
 T("la copia local nomes desa els camps de la llista",!cal.Save().Contains("attendees")&&!cal.Save().Contains("organizer")&&!cal.Save().Contains("description"),true);
}

// Tots els missatges que pot donar EventEditor amb cada codi de Google, amb i sense un intent dubtos abans
static List<string> EditMessages(){
 var all=new HashSet<string>(NewEventForm.EditTexts); foreach(string x in EventEditor.Reasons)all.Add(x); foreach(string x in EventEditor.ConflictTexts())all.Add(x);
 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 try{
  Action<EditResult> add=r=>{if(r!=null&&r.Message!=null)all.Add(r.Message);};
  int[] codes={200,204,400,401,403,404,408,409,410,412,429,500,502,503,504,599};
  foreach(int c in codes) foreach(int g in new[]{200,404,500,-1}) foreach(bool before in new[]{false,true}) foreach(bool del in new[]{false,true}) foreach(bool guests in new[]{false,true}){
   var acc=Acc(tmp); var s=new GServer(Ev("ev1","")); var ed=new EventEditor("ev1",null); ed.Load(s.Send,acc);
   int code=c,get=g; var d=ed.Base.Copy(); d.Title="b";
   if(before){s.DropNext=true; if(del)add(ed.Delete(s.Send,acc,false)); else add(ed.Save(s.Send,acc,d,Mad));}
   s.Elsewhere("summary","altre"); if(guests)s.Elsewhere("attendees",Guests());
   s.Before=m=>{ if(m=="GET"){ if(get<0)throw new IOException(G.Offline); return get==200?null:R(get,"{}"); } return code==200?R(200,"<html>"):R(code,"{}"); };
   add(del?ed.Delete(s.Send,acc,false):ed.Save(s.Send,acc,d,Mad));
   add(del?ed.Delete(s.Send,acc,true):ed.Save(s.Send,acc,d,Mad));
  }
  foreach(int g in new[]{401,403,404,410,500,503,-1}){ var s=new GServer(Ev("ev1","")); int get=g; s.Before=m=>{if(get<0)throw new IOException(G.Offline);return R(get,"{}");}; add(new EventEditor("ev1",null).Load(s.Send,Acc(tmp))); }
  foreach(bool del in new[]{false,true}) foreach(bool before in new[]{false,true}){
   var acc=Acc(tmp); var s=new GServer(Ev("ev1","")); var ed=new EventEditor("ev1",null); ed.Load(s.Send,acc); var d=ed.Base.Copy(); d.Title="c";
   if(before){s.DropNext=true; if(del)ed.Delete(s.Send,acc,false); else ed.Save(s.Send,acc,d,Mad);}
   var off=Acc(tmp); off.Accept(new TokenSet{Access="vell",Refresh="1//r",ExpiresUtc=DateTime.UtcNow.AddMinutes(-5)});
   ApiSend noNet=(m,u,f,b,im)=>{throw new IOException(G.Offline);};
   add(del?ed.Delete(noNet,off,false):ed.Save(noNet,off,d,Mad));
   var rev=Acc(tmp); rev.NeedsReconnect=true; add(del?ed.Delete(s.Send,rev,false):ed.Save(s.Send,rev,d,Mad));
  }
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}
 return all.ToList();
}

// ---- La finestra d'editar ----
static NewEventForm EditForm(Store st,Occ o,float k,System.Drawing.Rectangle wa,GServer s,GoogleAccount acc){
 var f=new NewEventForm(st,o,System.Drawing.SystemIcons.Application,a=>a(),k,wa); f.Background=a=>a(); f.Http=s.Send; f.Account=acc; f.Confirm=x=>false; return f;}
static Occ OccOf(string json){var g=GEvent.From(Item(json));return new Occ{Source=0,Id=g.Id,RecurringId=g.RecurringId,Etag=g.Etag,Link=g.Link,Title=g.Title,Sub=g.Location,AllDay=g.AllDay,Start=g.AllDay?g.Start:GEvent.Local(g.Start),End=g.AllDay?g.End:GEvent.Local(g.End)};}
static void EditFormTests(){
 var wa=new System.Drawing.Rectangle(0,0,1920,1032);
 string tmp=Path.Combine(Path.GetTempPath(),"TaskbarCal-proves-"+Guid.NewGuid().ToString("N"));
 try{
  var acc=Acc(tmp); var st=new Store(); GServer s; string asked=null;
  string inst="rep_20261219T090000Z", rj=Ev(inst,",\"recurringEventId\":\"rep\"").Replace("2026-12-16","2026-12-19");
  // Mentre llegeix, no es pot canviar res
  s=new GServer(Ev("ev1","")); var pend=new List<Action>();
  using(var f=new NewEventForm(st,OccOf(Ev("ev1","")),System.Drawing.SystemIcons.Application,a=>a(),1f,wa)){
   IntPtr h=f.Handle; f.Background=a=>pend.Add(a); f.Http=s.Send; f.Account=acc; f.Confirm=x=>false;
   f.StartLoad();
   T("finestra: llegint, tot desactivat",f.State==NewEventForm.Mode.Loading&&!f.SaveButton.Enabled&&!f.DeleteBtn.Enabled&&f.TitleField.ReadOnly&&!f.AllDay.Enabled&&f.Message==NewEventForm.Reading&&s.Log.Count==0,true);
   T("finestra: titol d'editar i Obrir a Google",f.Text=="Editar esdeveniment"&&f.OpenLink!=null&&f.Controls.Contains(f.OpenLink)&&f.GoogleLink().StartsWith("https://www.google.com/calendar/event?eid=x"),true);
   pend[0](); pend.Clear();
   T("finestra: llegit, es pot editar",f.State==NewEventForm.Mode.Ready&&f.SaveButton.Enabled&&f.DeleteBtn.Enabled&&!f.TitleField.ReadOnly&&f.TitleField.Box.Text=="Reunió secreta"&&f.PlaceField.Box.Text=="Aula 3",true);
   T("finestra: tancar sense canvis no pregunta",f.CloseQuestion()==null,true);
   var order=new System.Windows.Forms.Control[]{f.TitleField,f.AllDay,f.StartDay,f.StartTime,f.EndDay,f.EndTime,f.PlaceField,f.OpenLink,f.DeleteBtn,f.CancelBtn,f.SaveButton};
   bool inc=true; for(int i=1;i<order.Length;i++) if(order[i].TabIndex<=order[i-1].TabIndex) inc=false;
   T("finestra: ordre del tabulador",inc,true);
   f.TitleField.Box.Text="Nou"; f.Save();
   T("finestra: desant, botons desactivats",!f.SaveButton.Enabled&&!f.DeleteBtn.Enabled&&f.TitleField.ReadOnly&&!f.AllDay.Enabled&&f.SaveButton.Text=="Desant…"&&f.CloseQuestion()!=null,true);
   f.Save(); f.Delete(); T("finestra: no fa res mes mentre desa",pend.Count==1,true);
   Dictionary<string,object> saved=null; f.EventSaved+=(it,ep)=>saved=it;
   pend[0](); pend.Clear();
   T("finestra: desat i tancada",saved!=null&&Json.Str(saved,"summary")=="Nou"&&f.IsDisposed&&s.Writes==1&&Json.Obj(s.Bodies[0]).Count==1,true);
  }
  // Sense connexio: no es pot editar i ho explica
  s=new GServer(Ev("ev1","")); s.OfflineNext=true;
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad();
   T("finestra: sense connexio no deixa canviar res",f.State==NewEventForm.Mode.Retry&&f.TitleField.ReadOnly&&!f.AllDay.Enabled&&!f.DeleteBtn.Enabled&&f.SaveButton.Text=="Tornar a provar"&&f.Message==EventEditor.NoConnectionRead,true);
   f.Save(); T("finestra: tornar a provar torna a llegir",f.State==NewEventForm.Mode.Ready&&s.Log.Count==2,true);
  }
  // Ja no existeix: ho diu i actualitza el calendari
  s=new GServer(Ev("ev1","")); s.Deleted=true; string gone=null;
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.EventGone+=(id,ep)=>gone=id; f.StartLoad();
   T("finestra: ja no existeix",gone=="ev1"&&f.State==NewEventForm.Mode.Blocked&&f.Message==EventEditor.GoneMsg&&!f.SaveButton.Enabled&&!f.DeleteBtn.Enabled,true); }
  // No editable: ho explica i ofereix Obrir a Google
  s=new GServer(Ev("ev1",",\"attendees\":[{\"self\":true},{}]"));
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad();
   T("finestra: amb convidats, nomes Obrir a Google",f.State==NewEventForm.Mode.Blocked&&f.Message==EventEditor.Guests&&!f.SaveButton.Enabled&&!f.DeleteBtn.Enabled&&f.TitleField.ReadOnly&&f.Controls.Contains(f.OpenLink)&&f.OpenLink.Enabled,true); }
  // Esborrar: confirmacio amb el titol i la data, i "No" no fa res
  s=new GServer(Ev("ev1","")); DateTime delDay=DateTime.MinValue; string delId=null;
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); f.EventDeleted+=(id,day,ep)=>{delId=id;delDay=day;};
   f.Confirm=x=>{asked=x;return false;}; f.Delete();
   T("esborrar: pregunta amb el titol i la data",asked!=null&&asked.Contains("«Reunió secreta»")&&asked.Contains("dc. 16/12/2026, 10:00 – 11:00")&&s.Writes==0&&!f.IsDisposed,true);
   f.Confirm=x=>true; f.Delete();
   T("esborrar: esborrat i tornar al dia",s.Deleted&&delId=="ev1"&&delDay==new DateTime(2026,12,16)&&f.IsDisposed,true); }
  // Esborrar amb 412: torna a preguntar amb les dades noves
  s=new GServer(Ev("ev1","")); var qs=new List<string>();
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); s.Elsewhere("summary","Nom nou");
   f.Confirm=x=>{qs.Add(x);return qs.Count==1;}; f.Delete();
   T("esborrar 412: torna a preguntar amb les dades noves",qs.Count==2&&qs[1].Contains("«Nom nou»")&&qs[1].Contains("ha canviat")&&!s.Deleted&&!f.IsDisposed,true);
   f.Confirm=x=>true; f.Delete(); T("esborrar 412: i si diu que si, s'esborra",s.Deleted,true); }
  // Aparicio d'un que es repeteix: ho diu a la finestra i a la confirmacio
  s=new GServer(rj);
  using(var f=EditForm(st,OccOf(rj),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad();
   T("repeticio: la finestra diu nomes aquest dia",f.Note!=null&&f.Note.Text.Contains("només afecten aquest dia")&&f.Note.Text.Contains("19/12/2026")&&f.Note.Bottom<f.TitleField.Top,true);
   f.Confirm=x=>{asked=x;return false;}; f.Delete();
   T("repeticio: la confirmacio diu nomes aquest dia",asked.Contains("només aquest dia")&&asked.Contains("La resta de la sèrie es queda"),true); }
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,new GServer(Ev("ev1","")),acc)){ T("sense repeticio no hi ha avis",f.Note==null,true); }
  // Conflicte en desar: conserva el text i deixa triar
  s=new GServer(Ev("ev1",""));
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); s.Elsewhere("location","Una altra aula");
   f.TitleField.Box.Text="El meu"; f.Save();
   T("conflicte: conserva el que s'ha escrit",f.State==NewEventForm.Mode.Conflict&&f.TitleField.Box.Text=="El meu"&&!f.TitleField.ReadOnly&&f.UseGoogleShown&&!f.DeleteShown&&f.SaveButton.Text=="Desar la meva"&&f.Message==EventEditor.ConflictText(Draft.PlaceChanged),true);
   T("conflicte: els botons no es trepitgen",f.UseGoogleBtn.Right<f.CancelBtn.Left&&f.CancelBtn.Right<f.SaveButton.Left&&f.SaveButton.Right<=f.ClientSize.Width,true);
   int w=s.Writes; f.UseGoogle();
   T("conflicte: carregar la de Google",f.State==NewEventForm.Mode.Ready&&f.PlaceField.Box.Text=="Una altra aula"&&f.TitleField.Box.Text=="Reunió secreta"&&s.Writes==w&&f.DeleteShown&&!f.UseGoogleShown&&f.SaveButton.Text=="Desar",true); }
  s=new GServer(Ev("ev1",""));
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); s.Elsewhere("location","Una altra aula");
   f.TitleField.Box.Text="El meu"; f.Save(); f.Save();
   T("conflicte: desar la seva nomes posa el que ha canviat",f.IsDisposed&&Json.Str(s.Item,"summary")=="El meu"&&Json.Str(s.Item,"location")=="Una altra aula",true); }
  // Dos conflictes seguits a la finestra
  s=new GServer(Ev("ev1",""));
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); s.Elsewhere("location","Primer canvi");
   f.TitleField.Box.Text="El meu"; f.Save(); bool c1=f.State==NewEventForm.Mode.Conflict;
   s.Elsewhere("start",new Dictionary<string,object>{{"dateTime","2026-12-16T15:00:00+01:00"}}); s.Elsewhere("end",new Dictionary<string,object>{{"dateTime","2026-12-16T16:00:00+01:00"}});
   f.Save();
   T("finestra: segon conflicte, conserva el text",c1&&f.State==NewEventForm.Mode.Conflict&&f.TitleField.Box.Text=="El meu"&&f.Message.Contains("Ha canviat: data i hora.")&&f.UseGoogleShown,true);
   f.Save();
   T("finestra: segon conflicte, desar la meva",f.IsDisposed&&Json.Str(s.Item,"summary")=="El meu"&&Json.Str(s.Item,"location")=="Primer canvi"&&Json.Str(Json.Sub(s.Item,"start"),"dateTime")=="2026-12-16T15:00:00+01:00",true); }
  // Enter amb el focus a l'enllac l'obre i no desa
  s=new GServer(Ev("ev1","")); string opened=null;
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); f.OpenUrl=u=>opened=u; f.TitleField.Box.Text="Canviat";
   T("enter a l'enllac: l'obre i no desa",f.EnterKey(f.OpenLink)&&opened!=null&&opened.StartsWith("https://www.google.com/calendar/event?eid=x")&&s.Writes==0&&!f.IsDisposed&&f.State==NewEventForm.Mode.Ready&&f.TitleField.Box.Text=="Canviat",true);
   T("enter a un boto: el boto fa la seva feina",!f.EnterKey(f.CancelBtn)&&s.Writes==0,true);
   s.Elsewhere("location","Una altra"); f.EnterKey(f.TitleField.Box); opened=null;
   T("enter en un camp desa; en un conflicte, no",f.State==NewEventForm.Mode.Conflict&&s.Writes==1&&f.EnterKey(f.TitleField.Box)&&s.Writes==1&&opened==null,true);
   T("enter a l'enllac tambe en un conflicte",f.EnterKey(f.OpenLink)&&opened!=null&&s.Writes==1&&f.State==NewEventForm.Mode.Conflict,true); }
  s=new GServer(Ev("ev1",""));
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); f.OpenUrl=u=>{}; f.TitleField.Box.Text="Per Enter";
   f.EnterKey(f.TitleField.Box); T("enter des d'un camp desa",f.IsDisposed&&Json.Str(s.Item,"summary")=="Per Enter",true); }
  // Tancar amb un resultat dubtos: avisa i actualitza Google
  s=new GServer(Ev("ev1",""));
  using(var f=EditForm(st,OccOf(Ev("ev1","")),1f,wa,s,acc)){ IntPtr h=f.Handle; f.StartLoad(); s.DropNext=true; f.TitleField.Box.Text="Tallat"; f.Save();
   string q=f.CloseQuestion(); bool refreshed=false; f.RefreshWanted+=delegate{refreshed=true;};
   T("tall: no diu que s'ha desat i conserva el text",f.State==NewEventForm.Mode.Ready&&!f.IsDisposed&&f.TitleField.Box.Text=="Tallat"&&q!=null&&q.Contains("potser sí"),true);
   f.Confirm=x=>true; f.Close(); T("tall: en tancar, actualitza Google",refreshed,true); }

  // Hi cap tot a 100%, 125% i 150%
  var msgs=EditMessages();
  Console.WriteLine("   editar: missatges diferents: "+msgs.Count+", el mes llarg de "+msgs.Max(x=>x.Length)+" caracters");
  T("editar: s'han recollit els missatges",msgs.Count>=30&&msgs.Contains(EventEditor.ConflictText(Draft.PlaceChanged))&&EventEditor.ConflictTexts().All(x=>msgs.Contains(x))&&msgs.Contains(EventEditor.GoneMsg),true);
  var scales=new[]{new{n="100%",k=1f,wa=new System.Drawing.Rectangle(0,0,1920,1032)},new{n="125%",k=1.25f,wa=new System.Drawing.Rectangle(0,0,1920,1020)},new{n="150%",k=1.5f,wa=new System.Drawing.Rectangle(0,0,1920,1008)}};
  Func<System.Windows.Forms.Button,bool> fitsText=b=>System.Windows.Forms.TextRenderer.MeasureText(b.Text,b.Font).Width<=b.Width-4;
  foreach(var sc in scales) foreach(bool rep in new[]{false,true}){
   string json=rep?rj:Ev("ev1",""); s=new GServer(json); string n="editar "+sc.n+(rep?" (es repeteix)":"");
   using(var f=EditForm(st,OccOf(json),sc.k,sc.wa,s,acc)){
    IntPtr h=f.Handle; f.PerformLayout(); f.StartLoad();
    var bad=new List<string>(); foreach(string m in msgs){ f.Say(m,true); if(!f.MessageFits()) bad.Add(m); }
    foreach(string m in bad) Console.WriteLine("     no hi cap: "+m);
    T(n+": tots els missatges hi caben sencers",bad.Count==0,true);
    f.Say("",false);
    var ctrls=f.Controls.Cast<System.Windows.Forms.Control>().ToList();
    T(n+": dins l'area util i es veu tot",sc.wa.Contains(f.Bounds)&&ctrls.Max(c=>c.Right)<=f.ClientSize.Width&&ctrls.Max(c=>c.Bottom)<=f.ClientSize.Height,true);
    T(n+": l'avis hi cap",f.Note==null||(f.Note.GetPreferredSize(new System.Drawing.Size(f.Note.Width,0)).Height<=f.Note.Height&&f.Note.Right<=f.ClientSize.Width),true);
    T(n+": Esborrar separat de Desar",f.DeleteBtn.Right<f.CancelBtn.Left&&f.CancelBtn.Right<f.SaveButton.Left&&fitsText(f.DeleteBtn)&&fitsText(f.SaveButton)&&fitsText(f.CancelBtn),true);
    T(n+": l'enllac hi cap",f.OpenLink.Right<=f.ClientSize.Width&&f.OpenLink.Bottom<=f.SaveButton.Top&&f.OpenLink.Top>=f.MsgArea.Bottom,true);
    s.Elsewhere("location","x"); f.TitleField.Box.Text="y"; f.Save();
    T(n+": botons del conflicte hi caben",f.State==NewEventForm.Mode.Conflict&&fitsText(f.UseGoogleBtn)&&fitsText(f.SaveButton)&&f.UseGoogleBtn.Right<f.CancelBtn.Left&&f.CancelBtn.Right<f.SaveButton.Left,true);
   }
   using(var f=EditForm(st,OccOf(json),sc.k,sc.wa,new GServer(json),acc)){
    IntPtr h=f.Handle; f.Http=(m,u,b,t,im)=>{throw new IOException(G.Offline);}; f.StartLoad();
    T(n+": Tornar a provar hi cap",f.SaveButton.Text=="Tornar a provar"&&fitsText(f.SaveButton)&&f.CancelBtn.Right<f.SaveButton.Left,true);
   }}
 }finally{try{Directory.Delete(tmp,true);}catch(Exception){}}
}
}
