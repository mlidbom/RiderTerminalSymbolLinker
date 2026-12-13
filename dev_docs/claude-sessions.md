# Opening code in a JetBrains IDE from Cloyt

Claude Sessions runs in Rider, IntelliJ IDEA and PyCharm. Cloyt reads the plugin's local API to find the
window that shows a file's checkout, open the editor there and mark open files in the link picker.

## The IDE’s local API

The first open project starts `LocalApi`. It listens on a loopback port and writes its process ID, port,
protocol and token to `%LOCALAPPDATA%\ClaudeSessions\ides\<process ID>.json`. The plugin withdraws the
announcement when its API stops.

- `GET /windows` lists each open project's folder, window title, native handle and virtual desktop.
- `POST /files/open` opens a file in its project window at an optional one-based line and column.
  Passing `focus: false` opens it in the background. The response gives Cloyt the window handle.
  The request requires the announcement’s bearer token.
- `GET /files/opened?project=<folder>` lists the paths open in that project’s editors.

Every request must use the API's loopback address and port as its Host. The server answers 403 for another
host, 401 when a file-opening request lacks the token, and 404 when the requested project or file is missing.

## Verifying the plugin

The sandbox enables a separate observation channel using `dev.magnus.claudesessions.observation.port`.
`GET /state` reports open projects, their selected editors and carets, and tasks that can delay exit.
`POST /plugins/refresh` asks the sandbox to reload changed plugins. The development tools use the
channel’s start time to tell when the new build is running.
