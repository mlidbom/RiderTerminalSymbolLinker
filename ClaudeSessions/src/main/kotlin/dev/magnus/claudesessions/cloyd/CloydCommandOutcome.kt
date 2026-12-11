package dev.magnus.claudesessions.cloyd

import kotlin.time.Duration

/** What came of a [CloydCommand]: the project's window shows in Cloyd, or why not. */
sealed interface CloydCommandOutcome {
    /** What came of it, for the IDE's log, and for the user when the window didn't show. */
    val description: String

    data object Shown : CloydCommandOutcome {
        override val description = "Cloyd shows the project's window."
    }

    /** The [program] of Cloyt's UI isn't installed. */
    data class NotInstalled(val program: CloytUisProgram) : CloydCommandOutcome {
        override val description get() = "Cloyd isn't installed: there is no $program."
    }

    /** The command failed, and said why in [output]. */
    data class Failed(val exitCode: Int, val output: String) : CloydCommandOutcome {
        override val description get() = "cloyt-ui.exe --project failed with exit code $exitCode: $output"
    }

    /** The command didn't end [within] the time it may take, and was ended. */
    data class DidNotEnd(val within: Duration) : CloydCommandOutcome {
        override val description get() = "cloyt-ui.exe --project didn't end within $within, and was ended."
    }
}
