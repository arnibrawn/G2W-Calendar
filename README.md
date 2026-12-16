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
- Reads your Google Calendar directly from your Google account (optional), or from iCal links.
- Refreshes every 15 minutes and, when you're offline, shows the last saved copy.
- A button opens Windows notifications, which used to come up with that same click.
- Handles recurring events, exceptions, time zones and daylight saving time changes.

For now it's read-only: to create or edit an event, open Google Calendar from the app. Creating, editing and deleting events from the app is in development.

## Installation

You need Windows 11 (or Windows 10 with .NET Framework 4.8). Nothing else needs to be installed.

1. Download the code and double-click `installar.bat`. It builds `CalendariBarra.exe` with the compiler that already ships with Windows, copies it to `%LOCALAPPDATA%\Programs\G2WCalendar` and opens it. It doesn't need administrator rights.
2. Click **Afegir calendaris** (Add calendars).
3. Add your calendars:
   - **Google Calendar**, either way:
     - **Connectar amb Google** (Connect with Google): see [Connecting Google Calendar](#connecting-google-calendar). You need your own client in Google Cloud.
     - Or paste the iCal link: Settings → your calendar → *Integrate calendar* → *Secret address in iCal format*.
   - **Moodle:** Calendar → *Export calendar* → the URL it gives you.
   - **Another calendar:** any `.ics` link (optional).
4. If you like, tick **Obrir-lo quan s'engegui l'ordinador** (Open it when the computer starts).

To update it, run `installar.bat` again: it closes the installed app, replaces the exe and opens it again, keeping your settings. If the build fails, the installed version is left untouched.

### Test versions

Only the exe in `%LOCALAPPDATA%\Programs\G2WCalendar` is the installed version. Any `CalendariBarra.exe` opened from another folder (for example, the one `compilar.bat` builds) is a **test version**:

- It shows "(prova)" (test) next to the version number and in the tray icon tooltip.
- It never reads or changes the startup setting, so it can't leave Windows pointing to a temporary folder. That option is greyed out in its settings.
- It keeps its own data in `%LOCALAPPDATA%\CalendariBarra-prova` and its own settings in the registry. The first time it opens, it copies your links and settings from the installed version, without changing them.
- It doesn't copy the Google connection: you connect it separately. When you disconnect Google in a test version, it doesn't revoke the permission at Google, because that would also disconnect the installed version.

Only one copy runs at a time: opening a test version closes the installed one, and the other way round.

## Usage

| Action | How |
|---|---|
| Open or close | Click the clock, the day icon, or <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>C</kbd> |
| Change day | Click, or use the arrow keys |
| Change month | Mouse wheel, or <kbd>Page Up</kbd> / <kbd>Page Down</kbd> |
| Back to today | Click the month name, or <kbd>Home</kbd> |
| Refresh | Click "Actualitzat a les…" (Updated at…), or <kbd>F5</kbd> |
| Reconnect Google | Click "Cal tornar a connectar Google" (Google needs reconnecting) |
| Windows notifications | The bell, or <kbd>Win</kbd> + <kbd>N</kbd> |
| Close | <kbd>Esc</kbd>, or click outside |

## Connecting Google Calendar

Instead of the iCal link, the app can read your **primary** Google calendar through the Google Calendar API. It's optional.

### How it works

1. In the settings, click **Connectar amb Google** (Connect with Google). The first time, the app asks for the JSON file of your OAuth client (see [Registering your own Google Cloud client](#registering-your-own-google-cloud-client)). It checks the file, saves only the client ID and secret, encrypted, and never changes or deletes the original file.
2. The app opens your usual browser on Google's sign-in page. It uses the OAuth flow for desktop apps with PKCE (S256) and a random `state`.
3. Google sends the answer back to the app at `http://127.0.0.1:<port>/`, on a free port that only listens on your own computer. The app closes that port as soon as it gets the answer, when you click **Cancel·lar** (Cancel), or after 5 minutes. The settings window keeps working in the meantime.
4. The settings show the connected account and a **Desconnectar** (Disconnect) button.

While Google is connected:

- It replaces the Google iCal link, so nothing shows up twice. The iCal link stays saved and is used again if you disconnect.
- It loads from one year ago to two years ahead, and downloads any other month when you go to it. It refreshes every 15 minutes, like the other calendars.
- It shows all-day and multi-day events, time zones, events without a title (as "(sense títol)") and each occurrence of recurring events. Cancelled events and working location entries aren't shown.
- For each event it keeps its ID, etag, recurring event ID and link, which will be needed to edit it.
- If the permission has expired or has been revoked, the app keeps showing the last copy and says **Cal tornar a connectar Google** (Google needs reconnecting). If you're just offline, it says **Google: No hi ha connexió** (No connection) instead.

Moodle and the other calendar keep working through their iCal links.

**Disconnecting** asks for confirmation, then deletes the saved permission and the local copy of the Google calendar. The installed version also revokes the permission at Google; a test version doesn't (see [Test versions](#test-versions)). You can always remove the access yourself at [myaccount.google.com/connections](https://myaccount.google.com/connections).

### The permission it asks for

Only one: `https://www.googleapis.com/auth/calendar.events.owned` (*See, create, change and delete events on Google calendars you own*). If you untick it on Google's consent screen, the app doesn't connect. For now the app only reads events; creating, editing and deleting will use the same permission. It doesn't ask for your email, contacts or anything else: the account name shown in the settings is the name of your primary calendar.

### Registering your own Google Cloud client

The code doesn't include any client, so you register your own (it's free):

1. Go to [console.cloud.google.com](https://console.cloud.google.com/) and create a project.
2. In **APIs & Services → Library**, enable the **Google Calendar API**.
3. In **Google Auth Platform** (the *OAuth consent screen*), set it up for **External** users, with any app name and your email as the support and contact address.
4. In **Data access**, add the scope `https://www.googleapis.com/auth/calendar.events.owned`.
5. In **Audience**, while the app is in *Testing*, add your own Google account as a **test user**.
6. In **Clients**, create a client of type **Desktop app** and download its JSON file. Don't add redirect URIs: desktop clients accept `127.0.0.1` on any port.
7. In G2W Calendar, click **Connectar amb Google** and choose that JSON file.

Keep the JSON file private and out of the repository (`.gitignore` already ignores `client_secret*.json`). While the app is in *Testing*, Google makes the permission expire after 7 days, so you'll see "Cal tornar a connectar Google" once a week. Publishing the app in **Audience** avoids that; until Google verifies it, the sign-in page warns that the app isn't verified, which you can accept for your own account.

To publish the app, Google first asks you to fill in these fields in **Branding**:

- **Application home page:** a public page about the app, for example `docs/index.html` published with GitHub Pages.
- **Application privacy policy link:** a public privacy policy, for example `docs/privacy.html` published the same way.
- **Authorized domains:** the domain where those two pages are hosted (for GitHub Pages, `<your-user>.github.io`). Google may ask you to prove that you own it in [Google Search Console](https://search.google.com/search-console).

## How the clock click works

Windows doesn't let you replace its calendar, so the app does two things:

1. **It finds the clock** using the Windows accessibility APIs: it looks on the taskbar for a button whose name contains the current time. If it can't find it, it falls back to an approximate position, and the settings tell you so.
2. **It listens to mouse clicks** and only intercepts left-button clicks that land on the clock. Everything else passes through untouched. It doesn't watch the keyboard or record any clicks.

It doesn't modify any Windows files. You can turn it off in the settings with **Obrir-lo en clicar l'hora de la barra de tasques** (Open it when clicking the taskbar clock), and when you close the app everything goes back to how it was.

Limitations: a Windows update may change the taskbar, and taps on a touchscreen may still open the original calendar.

## Privacy

Anyone who has your links can see your calendars. The app only connects to the addresses you've entered and, if you connect Google, to Google's fixed addresses (always over HTTPS). There are no calendar links, clients or keys in the code, and no key, code or token is ever written to a log or an error message. The [privacy policy](docs/privacy.html) has the details.

### What's stored and where

Everything is encrypted with your Windows user account (DPAPI), in `%LOCALAPPDATA%\CalendariBarra` (`%LOCALAPPDATA%\CalendariBarra-prova` for test versions):

| File | What's inside |
|---|---|
| `google.url`, `moodle.url`, `extra.url` | Your iCal links |
| `google.cau`, `moodle.cau`, `extra.cau` | Local copy of each iCal calendar |
| `gclient.dat` | The client ID and secret from your JSON file (nothing else from it) |
| `gtoken.dat` | The Google refresh token and the account name |
| `gcal.cau` | Local copy of your Google calendar |

The access token is only kept in memory and is renewed automatically. Preferences (opening on the clock click, and so on) are in the registry under `HKEY_CURRENT_USER\Software\CalendariBarra` (`CalendariBarra-prova` for test versions) and contain no calendar data. If you delete `gclient.dat`, the app asks for the JSON file again the next time you connect.

## The code

C# 5 with Windows Forms, no dependencies: it builds with the `csc.exe` that ships with Windows (.NET Framework 4.8), and reads JSON with `JavaScriptSerializer` from `System.Web.Extensions`.

| File | What's inside |
|---|---|
| `src/Ical.cs` | iCalendar parser: recurrences, exceptions and time zones |
| `src/Google.cs` | Google connection: OAuth with PKCE, local port, tokens and encrypted files |
| `src/GoogleCal.cs` | Reading the primary calendar with the API, and its local copy |
| `src/Store.cs` | Downloading, local copy and choosing between Google and iCal |
| `src/Flyout.cs` | The calendar window |
| `src/Clock.cs` | Finds the clock and intercepts its click |
| `src/Settings.cs` | Settings |
| `src/Theme.cs` | Windows colours, system functions and Catalan strings |
| `src/App.cs` | Icon, shortcut and updates |
| `src/Install.cs` | Installed version or test version, and their separate data |
| `tests/Proves.cs` | Tests for the parser, the clock, the installed/test versions and the Google connection, with made-up data and without connecting to Google (`provar.bat`) |
| `installar.bat` | Builds and installs the app |
| `compilar.bat` | Builds a test version in the code folder |

## Licence

[MIT](LICENSE)
