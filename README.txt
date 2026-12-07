EDGEFLOW 1.1.2 AUTOMATIC RECOVERY BETA
Touch. Swipe. Go.
Windows 11 touchscreen utility — local-build edition

QUICK START / UPGRADE
1. Exit the old EdgeFlow from its system tray menu (not just closing Settings).
2. Extract the entire ZIP into a permanent, writable folder. Do not run the
   launcher directly inside the compressed ZIP.
3. Double-click Start-EdgeFlow.cmd. It compiles a new executable using the
   installed Windows .NET Framework 4.x C# compiler and UI Automation libraries.
   The app starts and opens Settings. No admin rights should be required.
4. In Gestures, check Right edge: Swipe & release = Smart Back;
   Swipe & hold = Show desktop. The latter is the default for new/older configs
   that do not have a saved hold action. Previously saved choices are kept.
5. Click Apply & hide. If Launch with Windows was enabled before upgrading,
   applying settings updates the startup path to this version.
6. Keep the native Windows right-edge swipe disabled. Leave left edge disabled
   unless you want to customize it too; disable its native gesture if enabled.

GESTURES
- Swipe inward past the threshold, release when the indicator is ready.
- Swipe inward, stop moving for about 500 ms (adjustable 300–1000 ms), then
  release when the indicator turns purple. Only the hold action is dispatched.
- Retreat below the activation threshold before releasing to cancel either.
- The total gesture timeout is 2.5 seconds. Holding indefinitely cancels.
- Show desktop uses Win+D. It does not close apps or discard unsaved work.
- Smart Back uses accessibility heuristics to navigate or minimize; it does not
  close apps. Browsers without detectable history receive the Back shortcut.
- Both sides have independently customizable swipe and hold actions. Top and
  bottom edges remain untouched. Left side is disabled by default.
- Available choices: Disabled, Smart Back, Go back, Go forward, Browser Back,
  Browser Forward, Minimize window, Show desktop, Task view, Switch app,
  Maximize window, Restore window, Quick settings, Notifications, Screenshot,
  Clipboard history, File Explorer, Lock computer, Close window.
- Close window is an explicit opt-in action that sends Alt+F4. Use caution.
  Clipboard history opens the Windows UI; it does not read or store clipboard
  content. Screenshot opens the Windows snipping interface.

INTERFACE
Gestures: graphical drag-to-test preview; independent right/left action choices;
         hold duration, edge width and activation distance.
Appearance: Elastic Wave, Edge Glow, Rounded Panel, height, width, opacity,
            ready color, action icons, preview and reset.
System: optional startup with Windows and experimental all-display support.
Diagnostics: last action, copy diagnostic, and visible edge strip test mode.
Apply saves settings without hiding; Apply & hide returns to background use.
Settings changes do not affect other apps until applied. The preview never
executes an actual Windows action.

STABILITY UPDATE
- Cancel stale touches on timeout, focus change or another edge contact.
- Prune stale touch IDs on new contact; short shared 220 ms dispatch cooldown.
- Invalidate pending Smart Back checks on newer touch or engine reset. A hung
  accessibility provider may still block Smart Back until it returns or the
  app is restarted. This is not a hard timeout of the Windows provider.
- Avoid Smart Back minimizing standard dialog windows; keep browser fallback.
- Rebuild active overlays after resume, session unlock and display changes,
  debouncing notifications by 600 ms. Reset gesture engine in tray/Diagnostics.
- Report overlay creation failure and retry automatically while enabled.
- Settings written through a temporary file with previous copy at settings.txt.bak;
  basic validation and fallback on loading. Existing format unchanged.
- Avoid repeatedly restarting a settled animation timer while holding still.
- Last unhandled UI error type/time stored locally in last-error.txt; no telemetry.

RELEASE CANDIDATE CHANGES
- Emergency pause: Ctrl+Alt+Shift+F10, if Windows can register it. Resume
  from the tray. Diagnostics shows whether the shortcut is available.
- Active strips are removed on session lock/disconnect and suspend; they
  are rebuilt on unlock/connect/resume when enabled.
- Detect cancelled pointers using Windows pointer information; keep track of
  remaining edge contacts after cancellation. This is not full palm rejection.
- Movement beyond the hold tolerance disarms the hold until it settles again.
- Detect overlay positioning failure and retry with bounded backoff.
- Diagnostics includes advisory Windows touchscreen detection and strip count.
- Run Test-EdgeFlow.cmd for local compilation and internal logic checks. This
  creates self-test-results.txt in the extracted folder, without dispatching
  gestures or modifying settings. Exit code 0 = passed, 1 = test failure,
  2 = report could not be written. This does not verify touchscreen hardware.

AUTOMATIC RECOVERY (1.1.2)
- Every three seconds, verify the expected number, position, and visibility of edge overlays.
- Restore obscured overlay z-order when a normal foreground window is active, at most once per ten seconds.
- Failed builds keep gestures enabled and retry with a 3–30 second backoff (plus timer scheduling delay).
- After 90 seconds without edge input or a rebuild, refresh overlays preventatively.
- Defer checks while a gesture is active or within 2.5 seconds of edge input. Do not recover during intentional pause, sleep, session lock, or exit.
- Diagnostics shows automatic repair/refresh count and latest recovery reason; Copy health report also includes last gesture.
- Test automatic recovery temporarily hides the strips without changing settings. Close the message and refresh status after a few seconds; verify the strips return. No Windows actions are triggered by this test.
- This in-process watchdog cannot recover a frozen UI thread or terminated process, and cannot prove that Windows delivers touch events. Smart Back provider limitations remain.

ONE CONSOLIDATED TEST ROUND
A. Normal swipe in Chrome and Notepad: Smart Back behaves as before.
B. Swipe and hold until purple, then release: desktop is shown, app still open.
C. Swipe and hold, then retreat below threshold before release: no action.
D. Short, vertical, or excessively long swipe: no action.
E. Assign Task view or another non-destructive action and test.
F. Verify normal touch scrolling outside the narrow active strip.
G. Adjust appearance and confirm the gesture still works.
H. Pause/resume through the tray and verify settings persist after restart.
I. Lock/unlock and sleep/wake; confirm gestures resume. Rotate the display or
   reconnect an external screen if applicable.
J. Touch an edge with two fingers, cancel, and immediately try a fresh swipe.
K. Rapidly swipe several times; verify no delayed action in a different app.
L. Use Reset gesture engine from the tray and test again.
M. Leave running during normal use; check CPU and memory in Task Manager.
   No performance benchmark or Windows compilation was performed here.

LIMITATIONS / PRIVACY
This is a release preview, not a certified Microsoft Store package. Windows
compilation and hardware testing have not been performed for this version.
The Smart Back heuristics and animation style are carried forward, with
additional stale-action checks and fewer redundant animation updates.
A narrow, nearly transparent touch strip reserves part of the active edge;
taps within it may be intercepted. Reduce strip width or pause if necessary.
Windows has no universal Back availability flag; Smart Back is heuristic.
Accessibility and injected shortcuts may be blocked in elevated applications,
secure screens, or applications that do not expose standard controls.
No networking, telemetry, accounts, or advertising is implemented. Settings
are stored locally at %LOCALAPPDATA%\EdgeFlow\settings.txt. The last diagnostic
is kept in memory and copied only when you explicitly click Copy diagnostic.

BUILD / ROLLBACK
The source file and application icon are included. The launcher uses the
Windows-provided Framework compiler; it does not download dependencies.
If compilation fails, copy the error text. For a rebuild, exit EdgeFlow,
delete EdgeFlow-v1.1.2-desktop.exe, and run Start-EdgeFlow.cmd again.
To revert, exit the new version and run the old version. New hold keys are
ignored by older versions; older versions may remove those keys when saving.
If needed, apply settings in your preferred version to update its startup path.
MSIX packaging, signing, store certification and broader device compatibility
testing remain separate release tasks.

STORE PREPARATION: Read STORE-START-HERE.txt. The Store build differs from
this desktop build only in startup, onboarding and packaging.
