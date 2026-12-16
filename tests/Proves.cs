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
 Console.WriteLine(bad==0?"TOT OK":"ERRORS "+bad);}}
