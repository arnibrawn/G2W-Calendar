# Changelog

All notable changes to TaskbarCal for Google Calendar (formerly G2W Calendar) are listed here. Newest first.

## [1.2.0] - 2026-12-16

### New name: TaskbarCal for Google Calendar

G2W Calendar is now **TaskbarCal for Google Calendar**.

- The exe is now `TaskbarCal.exe` (it was `CalendariBarra.exe`). `installar.bat` installs it to `%LOCALAPPDATA%\Programs\TaskbarCal` (it was `%LOCALAPPDATA%\Programs\G2WCalendar`).
- Data is kept in `%LOCALAPPDATA%\TaskbarCal` and settings in `HKEY_CURRENT_USER\Software\TaskbarCal`.
- The code is now at [github.com/arnibrawn/TaskbarCal](https://github.com/arnibrawn/TaskbarCal) and the website at [arnibrawn.github.io/TaskbarCal](https://arnibrawn.github.io/TaskbarCal/). The old website address no longer works.

### What happens to your G2W Calendar data

- The first time the installed TaskbarCal opens, if its data folder is still empty, it copies once from `%LOCALAPPDATA%\CalendariBarra` your links, the local copies, the Google client and the Google permission, and from `HKEY_CURRENT_USER\Software\CalendariBarra` your settings. It checks that every copied file can be read before using it. If it already has data of its own, it copies nothing.
- If G2W Calendar opened when Windows started, TaskbarCal opens instead, and only the old startup entry is removed.
- `installar.bat` and TaskbarCal close a running `CalendariBarra.exe` in the same Windows session. If you open the old exe while TaskbarCal is running, it only opens TaskbarCal's calendar and closes.
- The old data is never deleted or changed. Once everything works in TaskbarCal, you can delete `%LOCALAPPDATA%\Programs\G2WCalendar`, `%LOCALAPPDATA%\CalendariBarra`, `%LOCALAPPDATA%\CalendariBarra-prova` and the registry keys `HKEY_CURRENT_USER\Software\CalendariBarra` and `HKEY_CURRENT_USER\Software\CalendariBarra-prova` yourself.
- Test versions never copy the old data and never change the startup setting.

### Added

- **Google Calendar connection (optional):** reads your primary Google calendar through the Google Calendar API instead of the iCal link, using your own OAuth client (desktop app flow with PKCE and a local port on `127.0.0.1`). It asks for one permission only, `calendar.events.owned`. It loads one year back and two years ahead, and any other month when you go to it.
- **Create events** with the **+** button or <kbd>Ctrl</kbd> + <kbd>N</kbd>, in your primary Google calendar. Saving again after a dropped connection never creates a duplicate.
- **Edit and delete events** by clicking them. Only the occurrence you clicked is changed, never a whole series. Every change is sent with `If-Match`, and if the event changed somewhere else, you choose between Google's version and your own changes.
- **Installed version and test versions:** only the exe in `%LOCALAPPDATA%\Programs\TaskbarCal` is the installed version. Any other copy is a test version, with its own data and settings, marked "(prova)", and it never touches the startup setting.
- `installar.bat`, which builds and installs the app without administrator rights and leaves the installed version untouched if the build fails.
- A website and a privacy policy, published with GitHub Pages.
- The version number now also appears as the product version in the file properties, and the User-Agent includes it (`TaskbarCal/1.2.0`).

### Changed

- The README is now in English.
- Clicking an event from Google (read with the OAuth client) opens the Edit event window instead of the browser. Its **Obrir a Google Calendar** (Open in Google Calendar) link opens the event with the connected Google account.
- The settings window always fits on the screen and scrolls if needed.

### Security

- iCal redirects are followed by the app itself: at most 5, and only to HTTPS addresses.
- A calendar can't be bigger than 20 MB, and a Google response can't be bigger than 16 MB.
- When connecting Google, answers on the local port with the wrong `state` are ignored.
- Windows libraries are only loaded from `System32`.
- Error messages never include your links or file paths.

## [1.1.0] - 2026-12-15

### Added

- Opens when you click the clock on the taskbar, instead of the Windows calendar.
- A button that opens Windows notifications, which used to come up with that same click.
- The window slides in like the Windows calendar.
- Opening a new exe closes the copy that was already running and takes its place, so updating doesn't need closing the app first.
- The settings show the version number.

## [1.0.0] - 2026-12-15

First version.

- A calendar like the Windows 11 one, next to the clock: a month view with dots on busy days, the agenda for the selected day and an "Upcoming" list.
- Reads Google Calendar, Moodle and one more calendar through their iCal links, saved encrypted with your Windows account.
- Moodle assignments in a different colour; one due at 00:00 shows the day before at 24:00.
- Recurring events, exceptions, time zones and daylight saving time changes.
- Refreshes every 15 minutes and shows the last saved copy when you're offline.
- Uses your Windows colours and light or dark theme.
- Opens from its day icon in the notification area, next to the clock, or with <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>C</kbd>.
