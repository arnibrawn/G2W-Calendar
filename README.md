# TaskbarCal for Google Calendar

**Your Google Calendar in the Windows taskbar.** Click the clock and your calendar opens, in a window just like the Windows 11 one.

*Formerly G2W Calendar.* Website: [arnibrawn.github.io/TaskbarCal](https://arnibrawn.github.io/TaskbarCal/) · Code: [github.com/arnibrawn/TaskbarCal](https://github.com/arnibrawn/TaskbarCal)

<img src="docs/captura.png" width="360" alt="TaskbarCal in dark mode: the month of December 2026 with dots on busy days, the + button to create an event at the top, and the agenda for today with made-up events and Moodle assignments">

Windows 11 shows the month when you click the clock, but not your events. With TaskbarCal, the same click opens the month with your busy days marked and, below it, your agenda, including your Moodle assignments.

The app is in Catalan. This guide gives the English meaning of each button the first time it comes up.

## Quick start

You don't need to know how to program. You need Windows 11 (or Windows 10 with .NET Framework 4.8). Nothing else needs to be installed, and you don't need administrator rights.

1. On the [project page](https://github.com/arnibrawn/TaskbarCal), click the green **Code** button and then **Download ZIP**.
2. Right-click the ZIP you've downloaded, choose **Extract All…** and then **Extract**. The files don't work from inside the ZIP.
3. In the extracted folder, double-click **`installar.bat`**. A black window builds the app, installs it and opens it. When it says *Instal·lat a…* (Installed in…), press any key to close that window.
4. **If a blue window says "Windows protected your PC"**, click **More info** and then **Run anyway**. Windows shows it because the file comes from the internet and isn't signed with a certificate, so Microsoft SmartScreen doesn't know it yet; it doesn't mean a virus was found. Only do this if you downloaded the ZIP from the project page above. More in [Why Windows may warn you](#why-windows-may-warn-you-smartscreen).
5. The calendar opens next to the clock. Click **Afegir calendaris** (Add calendars) to open the settings.
6. **Google Calendar:** choose one of [the two ways](#two-ways-to-use-google-calendar). The quickest is the iCal link: in Google Calendar on the web, open **Settings** → your calendar's name → **Integrate calendar**, copy the **Secret address in iCal format** and paste it into **Google Calendar (enllaç iCal)**. To create and edit events too, use **Connectar amb Google** (Connect with Google) instead.
7. **Moodle:** in your Moodle site, open the **Calendar** and click **Export calendar** (on some sites it's under *Import or export calendars*). Choose which events and which period, click **Get calendar URL** and copy the address it shows. Paste it into **Moodle**.
8. If you like, add any other `.ics` link in **Un altre calendari** (Another calendar), for example a calendar of public holidays.
9. If you like, tick **Obrir-lo quan s'engegui l'ordinador** (Open it when the computer starts).
10. Click **Comprovar i desar** (Check and save). The app checks each link and tells you how many events it found, or what's wrong with it.

From now on, clicking the clock on the taskbar opens TaskbarCal. The app runs from its own folder, so you can delete the extracted folder.

### Updating

Download the ZIP again, extract it and run `installar.bat`. It closes the installed app, replaces it and opens it again, keeping your calendars and settings. If the build fails, the installed version is left untouched. The [changelog](CHANGELOG.md) lists what's new in each version.

### Uninstalling

1. In the settings, untick **Obrir-lo quan s'engegui l'ordinador** and click **Comprovar i desar**. If you connected Google, click **Desconnectar** (Disconnect) too.
2. Right-click the day icon in the notification area (it may be hidden under the **^** arrow) and choose **Tancar TaskbarCal** (Close TaskbarCal).
3. Delete the folders `%LOCALAPPDATA%\Programs\TaskbarCal` (the app) and `%LOCALAPPDATA%\TaskbarCal` (your links and local copies). You can paste each path into the File Explorer address bar. If you like, also delete the registry key `HKEY_CURRENT_USER\Software\TaskbarCal`, which only has your preferences.

## Two ways to use Google Calendar

| | **iCal link** | **OAuth client** (*Connectar amb Google*) |
|---|---|---|
| See your events | Yes | Yes, from your primary calendar |
| Create, edit and delete events | No | Yes |
| What you need | The secret iCal address from Google Calendar's settings | The JSON file of an OAuth client: your own, or one from someone you trust |
| Google sign-in | No | Yes, with a warning that the app isn't verified |

You can switch at any time. While Google is connected, it replaces the iCal link, so nothing shows up twice; the link stays saved and is used again if you disconnect. Moodle and the other calendar always use their links.

### With the iCal link (view only)

No JSON file and no sign-in: just paste the link, as in step 6 of the [quick start](#quick-start). Anyone who has that secret address can read your calendar, so don't share it. If it leaks, reset it in the same place in Google Calendar.

### With an OAuth client (view, create, edit and delete)

The app talks to your Google account through the Google Calendar API. For that, Google needs an *OAuth client*, and this repository doesn't include one. You need the JSON file of a client, either:

- **your own**, which is free: see [Registering your own Google Cloud client](#registering-your-own-google-cloud-client); or
- **one from someone you trust**, who has created it in their own Google Cloud project. While their app is in *Testing*, they must first add your Google account as a test user.

Then click **Connectar amb Google** and choose the JSON file. [Connecting Google Calendar](#connecting-google-calendar) explains what happens next.

> [!WARNING]
> **Never publish the JSON file.** Don't upload it to GitHub or anywhere else, attach it to an issue or paste it in a chat: it contains the client's secret, and anyone who has it can pass their own program off as that client. The app only keeps the client ID and secret, encrypted, so you can store the file somewhere private. This repository's `.gitignore` already ignores `client_secret*.json`.

> [!NOTE]
> **Google will warn that the app isn't verified.** That's expected: Google only verifies apps whose owner has sent them for review, and a client for personal use isn't. If the client is yours or comes from someone you trust, continue (if there's no **Continue** button, click **Advanced** and then **Go to … (unsafe)**). The name shown is the app name given in that Google Cloud project; if you don't recognise it, stop.

## What it does

- Opens **when you click the clock on the taskbar**, instead of the Windows calendar.
- A month view with dots on the days that have something on, and the agenda for the day you pick.
- A **Pròximament** (Upcoming) list with what comes next.
- Moodle assignments show up in a different colour. An assignment due Thursday at 00:00 is shown on Wednesday at 24:00.
- Uses your Windows colours and theme (light or dark).
- Creates, edits and deletes events in your primary Google calendar, if you've connected it with an OAuth client.
- Refreshes every 15 minutes and, when you're offline, shows the last saved copy.
- A button opens Windows notifications, which used to come up with that same click.
- Handles recurring events, exceptions, time zones and daylight saving time changes.

## Usage

| Action | How |
|---|---|
| Open or close | Click the clock, the day icon, or <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>C</kbd> |
| Change day | Click, or use the arrow keys |
| Change month | Mouse wheel, or <kbd>Page Up</kbd> / <kbd>Page Down</kbd> |
| Back to today | Click the month name, or <kbd>Home</kbd> |
| Refresh | Click "Actualitzat a les…" (Updated at…), or <kbd>F5</kbd> |
| Reconnect Google | Click "Cal tornar a connectar Google" (Google needs reconnecting) |
| New event | The **+** button, or <kbd>Ctrl</kbd> + <kbd>N</kbd> |
| Edit or delete an event | Click it (only events read with the OAuth client) |
| Settings | The button with sliders, at the top right |
| Windows notifications | The bell, or <kbd>Win</kbd> + <kbd>N</kbd> |
| Close | <kbd>Esc</kbd>, or click outside |

## Creating events

Click **+** at the top of the calendar, or press <kbd>Ctrl</kbd> + <kbd>N</kbd> while it's open. It needs Google connected with an [OAuth client](#with-an-oauth-client-view-create-edit-and-delete), not the iCal link: if it isn't connected, or it needs reconnecting, the app tells you and opens the settings.

The **Nou esdeveniment** (New event) window has a title, **Tot el dia** (All day), start and end (day and time), and a location.

- It starts on the day you've selected, lasting one hour: today, at the next full hour; any other day, at 9:00.
- When you change the start, the end moves with it and keeps the same duration. You can't save an event that ends before it starts.
- The title can be empty, like in Google Calendar; it shows up as "(sense títol)" (no title).
- For all-day events you choose the last day included; the app sends Google the day after, as the API expects.
- Only one New event or Edit event window can be open at a time. It doesn't close when you click outside it, so you don't lose what you've typed.

Keyboard: <kbd>Tab</kbd> moves between fields, <kbd>Enter</kbd> saves and <kbd>Esc</kbd> closes (it asks first if you've changed anything). In the date and time fields you can type (`16/12/2026`, `16/12`, `9:30`, `930`…), use <kbd>↑</kbd> / <kbd>↓</kbd> to change the day or move the time by 15 minutes (<kbd>Page Up</kbd> / <kbd>Page Down</kbd>: a month or an hour), and open the picker with <kbd>Alt</kbd> + <kbd>↓</kbd> or <kbd>F4</kbd>.

### What it sends to Google

- One `events.insert` request to your `primary` calendar, with `sendUpdates=none`, no guests and your calendar's default reminders.
- Times in RFC 3339 with the right UTC offset for that day in your Windows time zone, including the days the clocks change. A time that doesn't exist that day (02:30 when clocks go forward) becomes the next valid one (03:30).
- An event ID generated by the app (a lowercase hexadecimal UUID), kept while the window is open.

### When something goes wrong

Saving doesn't freeze the window; the **Desar** (Save) button is disabled while it's saving, so a double click doesn't save twice. The app never says an event was created until Google has confirmed it, and if saving fails, everything you've typed stays in the window with a clear message.

- **The connection drops:** the app can't know whether Google created the event. Save again: it uses the same ID, so Google answers that it already exists instead of creating a second one, and the app checks that it's the same event.
- **You change something after that:** before saving, the app checks whether the earlier attempt created the event. If it did, it shows it in the calendar and tells you your changes weren't saved, instead of losing them silently; saving again creates a new event with your changes.
- **The access token has expired:** it's renewed and the request is repeated once. That's the only automatic retry; nothing else is retried on its own.
- **The permission is no longer valid:** the app opens the settings so you can reconnect, and keeps the window open.

Once Google confirms it, the event shows up straight away, is saved to the local copy and the calendar opens on that day. A refresh that had already started before you created it doesn't make it disappear.

## Editing and deleting events

Click an event from your Google calendar (read with the OAuth client) and the **Editar esdeveniment** (Edit event) window opens. Moodle events, the other calendar and events from the Google iCal link open in the browser instead.

It's the same window as for creating events, with the same fields, checks and keyboard shortcuts (<kbd>Enter</kbd> on the **Obrir a Google Calendar** link opens it instead of saving), plus:

- **Esborrar** (Delete), on the left, away from **Desar** (Save). It asks first, showing the title and the date, with **No** as the default answer.
- **Obrir a Google Calendar** (Open in Google Calendar), to open the event in your browser.

### Before you can edit

The window opens straight away, but first the app reads the event from Google again, so it has the current details and version (etag). Until then nothing can be changed. If you're offline, the window says you can't edit it now and offers **Tornar a provar** (Try again). If the event no longer exists, the app says so and refreshes the calendar.

The app only lets you edit an event if all of this is true; otherwise it explains why and offers **Obrir a Google Calendar**:

- It's a normal event (`eventType` `default`): not a birthday, an event from Gmail, out of office, focus time or a working location.
- Your own calendar is the organizer, it isn't a private copy of someone else's event and it isn't locked.
- It has no guests. If the app can't tell whether it has guests, it treats it as if it had.

To check this it only asks Google whether each guest is you (`attendees(self)`), never for names or email addresses, and none of that is saved to the local copy.

### Recurring events

Only the occurrence you clicked is changed or deleted, using its own instance ID. The window and the delete confirmation both say it only affects that day ("només aquest dia"). To change the whole series, use **Obrir a Google Calendar**.

The app never sends a change or a deletion to the series itself: just before sending, it checks that the ID isn't the series ID (`recurringEventId`), and that the event it read doesn't have a `recurrence` rule. If either check fails, nothing is sent.

### What it sends to Google

- **Saving:** one `events.patch` request to that event, with `If-Match` (the etag it read) and `sendUpdates=none`. It only sends the fields you've changed, so the description, reminders, colour, video call and everything else stay as they were. If nothing has changed, it sends nothing. Clearing the title or the location removes them. Switching between all-day and timed sends `date` or `dateTime` and sets the other one to `null`, so an event never has both.
- **Deleting:** one `events.delete` request with `If-Match` and `sendUpdates=none`. A 404 or 410 answer means it was already gone.

### When something goes wrong

Saving and deleting don't freeze the window, and the buttons are disabled while one of them is running. Nothing is retried automatically, except once when the access token has to be renewed.

- **The event changed somewhere else (412) while you were saving:** the app reads it again. If Google already has your changes, they count as saved. Otherwise nothing is saved, your text stays in the window, the message says which fields Google changed (for example "Ha canviat: data i hora", without showing their content) and you choose:
  - **Usar la de Google** (Use Google's version) loads the new version into the window, discarding your changes.
  - **Desar la meva** (Save mine) applies on top of Google's new version only the fields you changed since you opened the window, and leaves the rest as Google has it. Start, end and all-day count as one block, so you never get a mix of your dates and Google's. If it changes again in the meantime, you get the same choice again.

  It never overwrites anything silently.
- **The event changed somewhere else while you were deleting:** nothing is deleted. The app asks again, showing the new details.
- **The connection drops:** the app doesn't say it was saved or deleted, or that it wasn't, until Google confirms it. Your text stays in the window. The next time you save or delete, it reads the event first to see whether the earlier attempt worked. If you close the window without knowing, it warns you and refreshes the calendar.

Once Google confirms the change, it shows up straight away, the local copy is updated and the calendar opens on that day. A refresh that had already started doesn't undo the change or bring back a deleted event.

## Connecting Google Calendar

This is the [OAuth client](#with-an-oauth-client-view-create-edit-and-delete) way: the app reads your **primary** Google calendar through the Google Calendar API.

### How it works

1. In the settings, click **Connectar amb Google**. The first time, the app asks for the JSON file of the OAuth client. It checks the file, saves only the client ID and secret, encrypted, and never changes or deletes the original file.
2. The app opens your usual browser on Google's sign-in page. It uses the OAuth flow for desktop apps with PKCE (S256) and a random `state`.
3. Google sends the answer back to the app at `http://127.0.0.1:<port>/`, on a free port that only listens on your own computer. A request whose `state` doesn't match is ignored (no code is exchanged) and the app keeps waiting for the right one. The app closes that port as soon as it gets the answer, when you click **Cancel·lar** (Cancel), or after 5 minutes. The settings window keeps working in the meantime.
4. The settings show the connected account and a **Desconnectar** (Disconnect) button.

While Google is connected:

- It loads from one year ago to two years ahead, and downloads any other month when you go to it. It refreshes every 15 minutes, like the other calendars.
- It shows all-day and multi-day events, time zones, events without a title (as "(sense títol)") and each occurrence of recurring events. Cancelled events and working location entries aren't shown.
- For each event it keeps its ID, etag, recurring event ID and link.
- You can [create](#creating-events), [edit and delete](#editing-and-deleting-events) events in it.
- If the permission has expired or has been revoked, the app keeps showing the last copy and says **Cal tornar a connectar Google** (Google needs reconnecting). If you're just offline, it says **Google: No hi ha connexió** (No connection) instead.

**Disconnecting** asks for confirmation, then deletes the saved permission and the local copy of the Google calendar. The installed version also revokes the permission at Google; a test version doesn't (see [Test versions](#test-versions)). You can always remove the access yourself at [myaccount.google.com/connections](https://myaccount.google.com/connections).

### The permission it asks for

Only one: `https://www.googleapis.com/auth/calendar.events.owned` (*See, create, change and delete events on Google calendars you own*). If you untick it on Google's consent screen, the app doesn't connect. The app reads, creates, edits and deletes events with it. It doesn't ask for your email, contacts or anything else: the account name shown in the settings is the name of your primary calendar.

### Registering your own Google Cloud client

It's free and takes about ten minutes:

1. Go to [console.cloud.google.com](https://console.cloud.google.com/) and create a project.
2. In **APIs & Services → Library**, enable the **Google Calendar API**.
3. In **Google Auth Platform** (the *OAuth consent screen*), set it up for **External** users, with any app name and your email as the support and contact address.
4. In **Data access**, add the scope `https://www.googleapis.com/auth/calendar.events.owned`.
5. In **Audience**, while the app is in *Testing*, add your own Google account as a **test user**, and the account of anyone you'll share the client with.
6. In **Clients**, create a client of type **Desktop app** and download its JSON file. Don't add redirect URIs: desktop clients accept `127.0.0.1` on any port.
7. In TaskbarCal, click **Connectar amb Google** and choose that JSON file.

Keep the JSON file private (see the [warning above](#with-an-oauth-client-view-create-edit-and-delete)). While the app is in *Testing*, Google makes the permission expire after 7 days, so you'll see "Cal tornar a connectar Google" once a week. Publishing the app in **Audience** avoids that, but the sign-in page keeps saying that the app isn't verified until Google verifies it.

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

The app only connects to the addresses you've entered and, if you connect Google, to Google's fixed addresses, always over HTTPS. There's no server of its own and no analytics. There are no calendar links, clients or keys in the code, and no key, code or token is ever written to a log or an error message. The [privacy policy](docs/privacy.html) has the details.

### What's stored and where

Everything is encrypted with your Windows user account (DPAPI), in `%LOCALAPPDATA%\TaskbarCal` (`%LOCALAPPDATA%\TaskbarCal-prova` for test versions):

| File | What's inside |
|---|---|
| `google.url`, `moodle.url`, `extra.url` | Your iCal links |
| `google.cau`, `moodle.cau`, `extra.cau` | Local copy of each iCal calendar |
| `gclient.dat` | The client ID and secret from your JSON file (nothing else from it) |
| `gtoken.dat` | The Google refresh token and the account name |
| `gcal.cau` | Local copy of your Google calendar |
| `migracio-feta.txt` | A note saying the data from G2W Calendar has already been copied (or wasn't needed), so it's never copied again |

The access token is only kept in memory and is renewed automatically. Preferences (opening on the clock click, and so on) are in the registry under `HKEY_CURRENT_USER\Software\TaskbarCal` (`TaskbarCal-prova` for test versions) and contain no calendar data. If you delete `gclient.dat`, the app asks for the JSON file again the next time you connect.

## Security

### What the app protects

- **Your links, tokens and local copies** are encrypted with your Windows account (DPAPI), so they can't be read from another Windows account or by copying the files to another computer.
- **Downloads:** iCal links must use HTTPS (plain HTTP is only accepted for `127.0.0.1`, for testing). Redirects are followed by the app itself: at most 5, and only to HTTPS addresses. A calendar can't be bigger than 20 MB once decompressed, and a Google response can't be bigger than 16 MB. Error messages never include your link.
- **Google:** the app only talks to Google's fixed HTTPS addresses, uses PKCE and a random `state`, and ignores any answer on the local port whose `state` doesn't match.
- **Windows libraries:** the system functions the app calls are only loaded from `System32`, never from the folder the exe is in.
- **No elevated rights:** it runs as your normal user, never asks to be administrator and doesn't change Windows files. The mouse hook only looks at where you click; nothing is recorded and the keyboard isn't watched.

### What it doesn't protect

- **A malicious program running as your same Windows user.** It can read what you can read (DPAPI decrypts for any program running as you), replace the exe in `%LOCALAPPDATA%\Programs\TaskbarCal`, or watch your screen. No app running as a normal user can prevent that; keep your antivirus on and don't run programs you don't trust.
- **Someone who has your iCal links.** They're secret addresses: anyone who has them can read those calendars without the app. If one leaks, reset it in Google Calendar or Moodle.
- **Someone who has your OAuth client's JSON file.** It doesn't let them read your calendar, but they can pass their own program off as your client. If it leaks, delete that client in Google Cloud and create a new one.
- **Someone using your unlocked computer.**

### Why Windows may warn you (SmartScreen)

Nothing here is signed with a code-signing certificate, so Windows has no reputation for it. Files you download (the ZIP and everything extracted from it, including `installar.bat`) are marked as coming from the internet, and SmartScreen may say it "protected your PC"; Microsoft Defender may also upload a file for a closer look. That's expected for a new, unsigned program; it isn't a detection. `installar.bat` builds the exe on your own computer from the code in the folder, which you can read first. The app doesn't try to hide from or get around the antivirus.

### Reporting a security problem

Please don't describe it in a public issue. If this repository shows **Security → Report a vulnerability**, use that private report. If it doesn't, open an issue that only says you'd like to report a security problem, with no details, and you'll be told how to send it privately. Either way, don't include your iCal links, tokens, the client JSON file, your email address or screenshots with calendar data: a description and steps to reproduce it with made-up data are enough.

## The code

C# 5 with Windows Forms, no dependencies: it builds with the `csc.exe` that ships with Windows (.NET Framework 4.8), and reads JSON with `JavaScriptSerializer` from `System.Web.Extensions`.

| File | What's inside |
|---|---|
| `src/Ical.cs` | iCalendar parser: recurrences, exceptions and time zones |
| `src/Google.cs` | Google connection: OAuth with PKCE, local port, tokens and encrypted files |
| `src/GoogleCal.cs` | Reading the primary calendar with the API, and its local copy |
| `src/NewEvent.cs` | Creating events: the request sent to Google, the event ID and safe retries |
| `src/EditEvent.cs` | Editing and deleting events: what can be edited, `If-Match`, conflicts and never touching a whole series |
| `src/NewEventForm.cs` | The New event and Edit event window |
| `src/Pickers.cs` | Text, date and time fields in the app's colours |
| `src/Store.cs` | Downloading, local copy and choosing between Google and iCal |
| `src/Flyout.cs` | The calendar window |
| `src/Clock.cs` | Finds the clock and intercepts its click |
| `src/Settings.cs` | Settings |
| `src/Theme.cs` | Windows colours, system functions and Catalan strings |
| `src/App.cs` | Icon, shortcut, updates and the version number |
| `src/Install.cs` | Installed version or test version, their separate data, and copying the data from G2W Calendar |
| `src/app.rc`, `src/app.manifest`, `src/app.res` | Icon, version information and manifest; `app.res` is built from `app.rc` (with `app.ico` and `app.manifest`) using `windres` |
| `tests/Proves.cs` | Tests for the parser, the clock, the installed/test versions, copying the data from G2W Calendar, the Google connection, creating, editing and deleting events, and the version number being the same everywhere, with made-up data and without connecting to Google (`provar.bat`) |
| `installar.bat` | Builds and installs the app |
| `compilar.bat` | Builds a test version in the code folder |

## Test versions

Only the exe in `%LOCALAPPDATA%\Programs\TaskbarCal` is the installed version. Any `TaskbarCal.exe` opened from another folder (for example, the one `compilar.bat` builds) is a **test version**:

- It shows "(prova)" (test) next to the version number and in the tray icon tooltip.
- It never reads or changes the startup setting, so it can't leave Windows pointing to a temporary folder. That option is greyed out in its settings.
- It keeps its own data in `%LOCALAPPDATA%\TaskbarCal-prova` and its own settings in the registry. The first time it opens, it copies your links and settings from the installed version (or, if that has no links yet, from G2W Calendar), without changing them.
- It doesn't copy the Google connection: you connect it separately. When you disconnect Google in a test version, it doesn't revoke the permission at Google, because that would also disconnect the installed version.

Only one copy runs at a time: opening a test version closes the installed one, and the other way round.

## Coming from G2W Calendar

TaskbarCal used to be called G2W Calendar (`CalendariBarra.exe`). Install TaskbarCal as in the [quick start](#quick-start); `installar.bat` closes the old app if it's running. The first time the installed TaskbarCal opens:

- If its data folder is still empty, it copies from `%LOCALAPPDATA%\CalendariBarra` your links, the local copies, the Google client and the Google permission, and from `HKEY_CURRENT_USER\Software\CalendariBarra` your settings. It checks that every copied file can be read before using it, and it only does this once. If it already has data of its own, it copies nothing.
- If the old app opened when Windows started, TaskbarCal opens instead, and the old startup entry is removed.
- Test versions don't do any of this, and never change the old data or the startup setting.

The old data isn't deleted or changed. Once you've checked that everything works in TaskbarCal, you can delete these yourself:

- the folder `%LOCALAPPDATA%\Programs\G2WCalendar` (the old exe),
- the folders `%LOCALAPPDATA%\CalendariBarra` and `%LOCALAPPDATA%\CalendariBarra-prova` (if it exists),
- the registry keys `HKEY_CURRENT_USER\Software\CalendariBarra` and `HKEY_CURRENT_USER\Software\CalendariBarra-prova` (if it exists).

If you open the old exe again while TaskbarCal is running, it just opens TaskbarCal's calendar and closes.

## Licence

[MIT](LICENSE)

TaskbarCal is an independent open-source project and is not affiliated with Google.
