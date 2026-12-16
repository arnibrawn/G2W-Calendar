using System;using System.Collections.Generic;using System.IO;using System.Linq;using CalendariBarra;
class Proves{static int bad=0;
static void N(string name,string now,bool exp){if(ClockHook.IsClockName(name,DateTime.Parse(now))!=exp){bad++;Console.WriteLine("FAIL rellotge "+name);}else Console.WriteLine("ok rellotge "+name);}
static void T(string n,bool got,bool exp){if(got!=exp){bad++;Console.WriteLine("FAIL "+n);}else Console.WriteLine("ok "+n);}
static string W(string body){return "BEGIN:VCALENDAR\r\nX-WR-CALNAME:prova\r\n"+body.Replace("\n","\r\n")+"\r\nEND:VCALENDAR\r\n";}
static void C(string n,string body,string from,string to,string exp){
 var o=Calendar.Parse(W(body)).Between(DateTime.Parse(from),DateTime.Parse(to)).OrderBy(x=>x.Start).Select(x=>x.AllDay?x.Start.ToString("MMdd")+"+"+(x.End-x.Start).Days:x.Start.ToString("MMdd HHmm"));
 var g=string.Join(",",o.ToArray()); if(g!=exp){bad++;Console.WriteLine("FAIL "+n+"\n got "+g+"\n exp "+exp);}else Console.WriteLine("ok "+n);}
static string E(string s){return "BEGIN:VEVENT\nUID:a\nSUMMARY:X\n"+s+"\nEND:VEVENT";}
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
 string L=@"C:\Users\usuari\AppData\Local",F=L+@"\Programs\G2WCalendar\";
 T("installada",Install.IsInstalled(F+"CalendariBarra.exe",L),true);
 T("installada majuscules",Install.IsInstalled(@"c:\users\USUARI\appdata\local\PROGRAMS\g2wcalendar\CALENDARIBARRA.EXE",L),true);
 T("installada amb ..",Install.IsInstalled(F+@"vell\..\CalendariBarra.exe",L),true);
 T("installada amb /",Install.IsInstalled((F+"CalendariBarra.exe").Replace('\\','/'),L),true);
 T("prova temporal",Install.IsInstalled(L+@"\Temp\G2W\CalendariBarra.exe",L),false);
 T("prova escriptori",Install.IsInstalled(@"C:\Users\usuari\Desktop\G2W-Calendar\CalendariBarra.exe",L),false);
 T("prova carpeta de dades",Install.IsInstalled(L+@"\CalendariBarra\CalendariBarra.exe",L),false);
 T("prova carpeta semblant",Install.IsInstalled(L+@"\Programs\G2WCalendar2\CalendariBarra.exe",L),false);
 T("prova subcarpeta",Install.IsInstalled(F+@"vell\CalendariBarra.exe",L),false);
 T("prova un altre nom",Install.IsInstalled(F+"CalendariBarra (2).exe",L),false);
 T("prova un altre usuari",Install.IsInstalled(F+"CalendariBarra.exe",@"C:\Users\altre\AppData\Local"),false);
 T("prova sense cami",Install.IsInstalled(null,L)||Install.IsInstalled("",L),false);
 T("dades installada",Install.DataFolder(L,false)==L+@"\CalendariBarra"&&Install.RegKey(false)==@"Software\CalendariBarra",true);
 T("dades prova",Install.DataFolder(L,true)==L+@"\CalendariBarra-prova"&&Install.RegKey(true)==@"Software\CalendariBarra-prova",true);
 T("proves.exe es de prova",Install.Test&&Install.Tag==" (prova)"&&Store.Folder==Install.DataFolder(Install.Local,true),true);
 T("prova sense inici automatic",App.AutoStart,false);
 string tmp=Path.Combine(Path.GetTempPath(),"G2W-proves-"+Guid.NewGuid().ToString("N")),bona=Path.Combine(tmp,"bona"),prova=Path.Combine(tmp,"prova");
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
 Google();
 Console.WriteLine(bad==0?"TOT OK":"ERRORS "+bad);}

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

 string tmp=Path.Combine(Path.GetTempPath(),"G2W-proves-"+Guid.NewGuid().ToString("N"));
 try{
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

 l=Login(tok,out url,out port,out done);
 page=Hit(port,"/?state=dolent&code=abc");
 T("state incorrecte atura",done.WaitOne(5000)&&l.Result==null&&l.Error!=null&&Closed(port),true);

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
}}
