package dev.magnus.claudesessions.cloytui

import kotlin.time.Duration

/** What came of a [CloytUiCommand]: the project's window shows in Cloyt, or why not. */
sealed interface CloytUiCommandOutcome {
    /** What came of it, for the IDE's log, and for the user when the window didn't show. */
    val description: String

    data object Shown : CloytUiCommandOutcome {
        override val description = "Cloyt shows the project's window."
    }

    /** The [program] of Cloyt's UI isn't installed. */
    data class NotInstalled(val program: CloytUisProgram) : CloytUiCommandOutcome {
        override val description get() = "Cloyt's UI isn't installed: there is no $program."
    }

    /** The command failed, and said why in [output]. */
    data class Failed(val exitCode: Int, val output: String) : CloytUiCommandOutcome {
        override val description get() = "cloyt-ui.exe --project failed with exit code $exitCode: $output"
    }

    /** The command didn't end [within] the time it may take, and was ended. */
    data class DidNotEnd(val within: Duration) : CloytUiCommandOutcome {
        override val description get() = "cloyt-ui.exe --project didn't end within $within, and was ended."
    }
}
