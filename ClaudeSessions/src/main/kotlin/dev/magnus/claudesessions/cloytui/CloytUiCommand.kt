package dev.magnus.claudesessions.cloytui

import java.nio.file.Files
import java.nio.file.Path
import java.util.concurrent.TimeUnit
import kotlin.time.Duration
import kotlin.time.Duration.Companion.minutes

/**
 * `cloyt-ui.exe --project <folder> --because <why>`, the command that hands a project to Cloyt's UI, which shows
 * the project's window: brought forward when it's open, else opened, unless it leaves it closed for why it's asked
 * ([WhyTheWindowIsAskedFor]). The command starts the application when none runs, outside the
 * IDE's job, so that it outlives the IDE, and exits once the window shows: in a fraction of a second when the application
 * runs, and in about a second when the command starts it.
 */
class CloytUiCommand(private val program: CloytUisProgram) {
    /**
     * Has Cloyt's UI show the window of the project in [projectFolder], for [why], and returns what came of it. The
     * window comes in front of the IDE's when the IDE is the application in front, as it is when the user opens the
     * project: the command lets Cloyt's UI bring it there.
     *
     * Its output is read from a file, not a pipe, so that a command that hangs can't keep this waiting past [HOW_LONG_IT_MAY_TAKE].
     */
    fun showTheWindowOf(projectFolder: Path, why: WhyTheWindowIsAskedFor): CloytUiCommandOutcome {
        if (!program.isInstalled) return CloytUiCommandOutcome.NotInstalled(program)

        val output = Files.createTempFile("cloyt-ui-command-", ".txt")
        try {
            val command = ProcessBuilder(program.path.toString(), "--project", projectFolder.toString(), "--because", why.inTheRequest)
                .redirectErrorStream(true)
                .redirectOutput(output.toFile())
                .start()
            if (!command.waitFor(HOW_LONG_IT_MAY_TAKE.inWholeSeconds, TimeUnit.SECONDS)) {
                command.destroyForcibly()
                return CloytUiCommandOutcome.DidNotEnd(HOW_LONG_IT_MAY_TAKE)
            }
            return if (command.exitValue() == 0) CloytUiCommandOutcome.Shown else CloytUiCommandOutcome.Failed(command.exitValue(), Files.readString(output))
        } finally {
            Files.delete(output)
        }
    }

    private companion object {
        /** The command gives up starting the application after 30 seconds, and after a minute's wait for another IDE's command. */
        val HOW_LONG_IT_MAY_TAKE: Duration = 2.minutes
    }
}
