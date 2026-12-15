# GC2WC · Google Calendar to Windows Calendar

El teu Google Calendar (i les entregues del Moodle) en un calendari com el de Windows 11, al costat del rellotge.

![Captura amb dades de prova](docs/captura.png)

Windows 11 ensenya el mes quan cliques l'hora, però no els teus esdeveniments. Aquesta app hi posa el mes amb els dies marcats i, a sota, l'agenda.

## Què fa

- Mes amb punts als dies que tenen alguna cosa i agenda del dia que triïs.
- Llista "Pròximament" amb el que ve després.
- Les entregues del Moodle surten d'un altre color. Una entrega que venç dijous a les 00:00 es mostra dimecres a les 24:00.
- Agafa els colors i el tema (clar o fosc) del teu Windows.
- S'actualitza cada 15 minuts i, sense connexió, ensenya l'última còpia.
- Entén esdeveniments repetits, excepcions, zones horàries i el canvi d'hora.

És només de lectura: per crear o editar un esdeveniment, obre Google Calendar des de l'app.

## Instal·lació

Cal Windows 11 (o Windows 10 amb .NET Framework 4.8). No s'ha d'instal·lar res més.

1. Descarrega el codi i fes doble clic a `compilar.bat`. Crea `CalendariBarra.exe` amb el compilador que ja porta Windows.
2. Obre `CalendariBarra.exe` i clica **Afegir calendaris**.
3. Enganxa-hi els enllaços:
   - **Google Calendar:** Configuració → el teu calendari → *Integra el calendari* → *Adreça secreta en format iCal*.
   - **Moodle:** Calendari → *Exporta el calendari* → l'URL que et dóna.
   - **Un altre calendari:** qualsevol enllaç `.ics` (opcional).
4. Si vols, marca **Obrir-lo quan s'engegui l'ordinador**.

## Ús

| Acció | Com |
|---|---|
| Obrir o tancar | Icona del dia al costat del rellotge, o <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>C</kbd> |
| Canviar de dia | Clic, o les fletxes del teclat |
| Canviar de mes | Roda del ratolí, o <kbd>Re Pàg</kbd> / <kbd>Av Pàg</kbd> |
| Tornar a avui | Clic al nom del mes, o <kbd>Inici</kbd> |
| Actualitzar | Clic a "Actualitzat a les…", o <kbd>F5</kbd> |
| Tancar | <kbd>Esc</kbd> |

## Privacitat

Qui tingui els enllaços pot veure els teus calendaris. L'app els guarda xifrats amb el teu usuari de Windows (DPAPI) a `%LOCALAPPDATA%\CalendariBarra`, i només es connecta a les adreces que hi has posat. No hi ha cap enllaç dins del codi.

## El codi

C# amb Windows Forms, sense dependències.

| Fitxer | Què hi ha |
|---|---|
| `src/Ical.cs` | Lector d'iCalendar: repeticions, excepcions i zones horàries |
| `src/Store.cs` | Descàrrega, còpia local i xifratge |
| `src/Flyout.cs` | La finestra del calendari |
| `src/Settings.cs` | La configuració |
| `src/Theme.cs` | Colors de Windows, funcions del sistema i textos en català |
| `src/App.cs` | Icona, drecera i actualitzacions |
| `tests/ProvesIcal.cs` | Proves del lector (`provar.bat`) |

## Llicència

[MIT](LICENSE)
