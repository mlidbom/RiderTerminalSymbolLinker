package dev.magnus.claudesessions.api

import com.google.gson.GsonBuilder
import com.google.gson.JsonObject
import com.google.gson.JsonParser
import com.intellij.openapi.Disposable
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.application.ModalityState
import com.intellij.openapi.components.Service
import com.intellij.openapi.components.service
import com.intellij.openapi.fileEditor.FileEditorManager
import com.intellij.openapi.fileEditor.OpenFileDescriptor
import com.intellij.openapi.project.ProjectManager
import com.intellij.openapi.vfs.LocalFileSystem
import com.sun.net.httpserver.HttpExchange
import com.sun.net.httpserver.HttpServer
import dev.magnus.claudesessions.windows.ProjectWindow
import java.net.InetAddress
import java.nio.file.Path
import java.net.InetSocketAddress
import java.net.URLDecoder
import java.security.SecureRandom
import java.util.HexFormat
import java.util.concurrent.ExecutorService
import java.util.concurrent.Executors

/**
 * Claude Sessions' API for other tools on the same machine: an HTTP server that listens on a free port of the loopback
 * address only, and that the IDE's [LocalApiAnnouncement] names. Its requests:
 *
 *  - `GET /windows`: the windows of the projects open in the IDE, as `{"windows": [{"project": <the project's folder>,
 *    "title": <the window's title>, "window": <its native handle, HWND>, "desktop": <the GUID of the virtual desktop it's
 *    on, or null>}]}`.
 *  - `POST /files/open` with `{"project": <the project's folder>, "file": <a file's full path>, "line": <from 1, or left
 *    out>, "column": <from 1, or left out>, "focus": <false to open it in the background, or left out>}`, and the
 *    announcement's token: opens the file in an editor of that project's window, at the line and column, with the IDE's
 *    focus in it unless `focus` is false, as a click on a link in Cloyt's chat asks, a Ctrl+click in its picker in the
 *    background.
 *    The file may be outside the project, as a worktree's is. It answers 200 with `{"window": <the window's native
 *    handle>}`, which the asker brings forward itself: the IDE may not take the foreground from it. 404 with
 *    `{"error": <why>}` when no window of the IDE shows the project, or no file is at the path.
 *  - `GET /files/opened?project=<the project's folder>`: the full paths of the files open in the editors of that
 *    project's window, `{"files": [...]}`, which Cloyt's picker marks as open. 404 when no window shows the project.
 *
 * Opening a file requires the token in the IDE's announcement. Every request must use the API's
 * loopback address and port as its Host.
 */
@Service(Service.Level.APP)
class LocalApi : Disposable {
    private val gson = GsonBuilder().serializeNulls().disableHtmlEscaping().create()

    /** What a request that changes something must carry: see the API's description. */
    private val token: String = HexFormat.of().formatHex(ByteArray(32).also(SecureRandom()::nextBytes))

    private val server: HttpServer =
        HttpServer.create(InetSocketAddress(InetAddress.getLoopbackAddress(), 0), 0).apply {
            // Each request on a thread of its own, as they wait for the EDT, which may wait for this server to stop.
            executor = Executors.newCachedThreadPool()
            createContext("/windows") { exchange -> ifItsHostIsThisApi(exchange, ::answerWithTheWindows) }
            createContext("/files/open") { exchange -> ifItsHostIsThisApi(exchange, ::openAFile) }
            createContext("/files/opened") { exchange -> ifItsHostIsThisApi(exchange, ::answerWithTheFilesOpen) }
            start()
        }

    private val announcement = LocalApiAnnouncement.of(ProcessHandle.current()).also { it.announce(server.address.port, token) }

    override fun dispose() {
        announcement.withdraw()
        server.stop(0)
        (server.executor as ExecutorService).shutdown()
    }

    private fun answerWithTheWindows(exchange: HttpExchange) = reply(exchange) {
        val windows = onTheEdt { ProjectWindow.ofTheOpenProjects() }.map {
            mapOf("project" to it.project.toString(), "title" to it.title, "window" to it.handle.value, "desktop" to it.desktop?.value?.toString())
        }
        200 to mapOf("windows" to windows)
    }

    /** Opens a file in an editor of a project's window: see the API's description. */
    private fun openAFile(exchange: HttpExchange) = reply(exchange) {
        when {
            exchange.requestMethod != "POST" -> 405 to mapOf("error" to "POST it")
            !carriesTheToken(exchange) -> 401 to mapOf("error" to "Opening a file must carry the token of the IDE's announcement, as Authorization: Bearer <token>.")
            else -> {
                val request = JsonParser.parseString(exchange.requestBody.readAllBytes().decodeToString()).asJsonObject
                val folder = Path.of(request.get("project").asString)
                val path = request.get("file").asString
                val line = request.numberOrNullOf("line")
                val column = request.numberOrNullOf("column")
                val focus = request.get("focus")?.takeUnless { it.isJsonNull }?.asBoolean ?: true
                onTheEdt {
                    val project = ProjectManager.getInstance().openProjects.firstOrNull { it.basePath?.let(Path::of) == folder }
                    val window = project?.let(ProjectWindow::of)
                    val file = LocalFileSystem.getInstance().refreshAndFindFileByPath(path.replace('\\', '/'))
                    when {
                        project == null || window == null -> 404 to mapOf("error" to "No window of the IDE shows the project $folder.")
                        file == null -> 404 to mapOf("error" to "No file is at $path.")
                        else -> {
                            (if (line == null) OpenFileDescriptor(project, file) else OpenFileDescriptor(project, file, line - 1, (column ?: 1) - 1)).navigate(focus)
                            200 to mapOf("window" to window.handle.value)
                        }
                    }
                }
            }
        }
    }

    /** The files open in the editors of a project's window: see the API's description. */
    private fun answerWithTheFilesOpen(exchange: HttpExchange) = reply(exchange) {
        val folder = queryOf(exchange)["project"]?.let(Path::of)
        when {
            exchange.requestMethod != "GET" -> 405 to mapOf("error" to "GET it")
            folder == null -> 400 to mapOf("error" to "Name the project's folder: ?project=<its folder>")
            else -> onTheEdt {
                val project = ProjectManager.getInstance().openProjects.firstOrNull { it.basePath?.let(Path::of) == folder }
                if (project == null || ProjectWindow.of(project) == null) 404 to mapOf("error" to "No window of the IDE shows the project $folder.")
                else 200 to mapOf("files" to FileEditorManager.getInstance(project).openFiles.map { Path.of(it.path).toString() })
            }
        }
    }

    /** The parameters of [exchange]'s query, each by its name, decoded. */
    private fun queryOf(exchange: HttpExchange): Map<String, String> =
        exchange.requestURI.rawQuery.orEmpty().split('&').filter { '=' in it }
            .associate { URLDecoder.decode(it.substringBefore('='), Charsets.UTF_8) to URLDecoder.decode(it.substringAfter('='), Charsets.UTF_8) }

    private fun JsonObject.numberOrNullOf(name: String): Int? = get(name)?.takeUnless { it.isJsonNull }?.asInt

    private fun carriesTheToken(exchange: HttpExchange): Boolean = exchange.requestHeaders.getFirst("Authorization") == "Bearer $token"

    /**
     * Has [answer] answer [exchange] if it names this API's own address as its `Host`, and else answers 403: see the
     * API's description.
     */
    private fun ifItsHostIsThisApi(exchange: HttpExchange, answer: (HttpExchange) -> Unit) {
        val port = server.address.port
        if (exchange.requestHeaders.getFirst("Host") in setOf("127.0.0.1:$port", "localhost:$port")) answer(exchange)
        else reply(exchange) { 403 to mapOf("error" to "The request's Host must be this API's own address, 127.0.0.1:$port.") }
    }

    /** Replies to [exchange] with the status and the body, as JSON, that [compute] returns. */
    private fun reply(exchange: HttpExchange, compute: () -> Pair<Int, Map<String, Any?>>) = exchange.use {
        val (status, body) = compute()
        val bytes = gson.toJson(body).toByteArray()
        exchange.responseHeaders.add("Content-Type", "application/json; charset=utf-8")
        exchange.sendResponseHeaders(status, bytes.size.toLong())
        exchange.responseBody.write(bytes)
    }

    /** Runs [action] on the EDT, whatever dialog is open: another tool asks, from outside the IDE. */
    private fun <T> onTheEdt(action: () -> T): T {
        var result: Result<T>? = null
        ApplicationManager.getApplication().invokeAndWait({ result = runCatching(action) }, ModalityState.any())
        return result!!.getOrThrow()
    }

    companion object {
        /** Starts the API, unless it runs already: the first project to open starts it. */
        fun start() {
            service<LocalApi>()
        }
    }
}
