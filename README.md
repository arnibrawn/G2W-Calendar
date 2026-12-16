# G2W Calendar · Google to Windows Calendar

Your Google Calendar in a calendar just like the Windows 11 one: click the clock and it opens.

![Screenshot with sample data](docs/captura.png)

Windows 11 shows the month when you click the clock, but not your events. With this app, the same click opens the month with your busy days marked and, below it, your agenda.

## What it does

- Opens **when you click the clock on the taskbar**, instead of the Windows calendar.
- A month view with dots on the days that have something on, and the agenda for the day you pick.
- A "Pròximament" (Upcoming) list with what comes next.
- Moodle assignments show up in a different colour. An assignment due Thursday at 00:00 is shown on Wednesday at 24:00.
- Uses your Windows colours and theme (light or dark).
- Refreshes every 15 minutes and, when you're offline, shows the last saved copy.
- A button opens Windows notifications, which used to come up with that same click.
- Handles recurring events, exceptions, time zones and daylight saving time changes.

It's read-only: to create or edit an event, open Google Calendar from the app.

## Installation

You need Windows 11 (or Windows 10 with .NET Framework 4.8). Nothing else needs to be installed.

1. Download the code and double-click `installar.bat`. It builds `CalendariBarra.exe` with the compiler that already ships with Windows, copies it to `%LOCALAPPDATA%\Programs\G2WCalendar` and opens it. It doesn't need administrator rights.
2. Click **Afegir calendaris** (Add calendars).
3. Paste in your links:
   - **Google Calendar:** Settings → your calendar → *Integrate calendar* → *Secret address in iCal format*.
   - **Moodle:** Calendar → *Export calendar* → the URL it gives you.
   - **Another calendar:** any `.ics` link (optional).
4. If you like, tick **Obrir-lo quan s'engegui l'ordinador** (Open it when the computer starts).

To update it, run `installar.bat` again: it closes the installed app, replaces the exe and opens it again, keeping your settings. If the build fails, the installed version is left untouched.

### Test versions

Only the exe in `%LOCALAPPDATA%\Programs\G2WCalendar` is the installed version. Any `CalendariBarra.exe` opened from another folder (for example, the one `compilar.bat` builds) is a **test version**:

- It shows "(prova)" (test) next to the version number and in the tray icon tooltip.
- It never reads or changes the startup setting, so it can't leave Windows pointing to a temporary folder. That option is greyed out in its settings.
- It keeps its own data in `%LOCALAPPDATA%\CalendariBarra-prova` and its own settings in the registry. The first time it opens, it copies your links and settings from the installed version, without changing them.

Only one copy runs at a time: opening a test version closes the installed one, and the other way round.

## Usage

| Action | How |
|---|---|
| Open or close | Click the clock, the day icon, or <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>C</kbd> |
| Change day | Click, or use the arrow keys |
| Change month | Mouse wheel, or <kbd>Page Up</kbd> / <kbd>Page Down</kbd> |
| Back to today | Click the month name, or <kbd>Home</kbd> |
| Refresh | Click "Actualitzat a les…" (Updated at…), or <kbd>F5</kbd> |
| Windows notifications | The bell, or <kbd>Win</kbd> + <kbd>N</kbd> |
| Close | <kbd>Esc</kbd>, or click outside |

## How the clock click works

Windows doesn't let you replace its calendar, so the app does two things:

1. **It finds the clock** using the Windows accessibility APIs: it looks on the taskbar for a button whose name contains the current time. If it can't find it, it falls back to an approximate position, and the settings tell you so.
2. **It listens to mouse clicks** and only intercepts left-button clicks that land on the clock. Everything else passes through untouched. It doesn't watch the keyboard or record any clicks.

It doesn't modify any Windows files. You can turn it off in the settings with **Obrir-lo en clicar l'hora de la barra de tasques** (Open it when clicking the taskbar clock), and when you close the app everything goes back to how it was.

Limitations: a Windows update may change the taskbar, and taps on a touchscreen may still open the original calendar.

## Privacy

Anyone who has your links can see your calendars. The app stores them encrypted with your Windows user account (DPAPI) in `%LOCALAPPDATA%\CalendariBarra` (`CalendariBarra-prova` for test versions), and only connects to the addresses you've entered. There are no links in the code.

## The code

C# with Windows Forms, no dependencies.

| File | What's inside |
|---|---|
| `src/Ical.cs` | iCalendar parser: recurrences, exceptions and time zones |
| `src/Store.cs` | Downloading, local copy and encryption |
| `src/Flyout.cs` | The calendar window |
| `src/Clock.cs` | Finds the clock and intercepts its click |
| `src/Settings.cs` | Settings |
| `src/Theme.cs` | Windows colours, system functions and Catalan strings |
| `src/App.cs` | Icon, shortcut and updates |
| `src/Install.cs` | Installed version or test version, and their separate data |
| `tests/Proves.cs` | Tests for the parser, the clock and the installed/test versions (`provar.bat`) |
| `installar.bat` | Builds and installs the app |
| `compilar.bat` | Builds a test version in the code folder |

## Licence

[MIT](LICENSE)
