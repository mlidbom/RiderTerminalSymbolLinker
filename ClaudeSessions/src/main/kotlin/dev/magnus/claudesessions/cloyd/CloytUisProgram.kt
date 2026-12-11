package dev.magnus.claudesessions.cloyd

import java.nio.file.Files
import java.nio.file.Path

/**
 * The program of Cloyt's UI, `cloyt-ui.exe`, which runs the [CloydCommand] and is the Cloyd application, beside the IDEs,
 * that shows the projects' Claude Code sessions. Cloyt installs it in `%LOCALAPPDATA%\Cloyt\bin\ui`. The folder that
 * `CLOYT_UI_PROGRAM_FOLDER` names takes its place, as the sandbox IDE's environment does, for a stand-in of its own.
 */
data class CloytUisProgram(val path: Path) {
    /** Whether the program is there to run. */
    val isInstalled: Boolean get() = Files.exists(path)

    override fun toString(): String = path.toString()

    companion object {
        private const val FILE_NAME = "cloyt-ui.exe"

        /**
         * Names the folder of a program to run in place of the installed one. A variable of the plugin's own: Cloyt's
         * programs know their installation from where they run, and Cloyt's `CLOYT_UI_FOLDER` names the UI's data.
         */
        private const val VARIABLE_NAMING_ANOTHER_FOLDER = "CLOYT_UI_PROGRAM_FOLDER"

        /** The program the IDE's environment names: see [CloytUisProgram]. */
        fun ofTheIdesEnvironment(): CloytUisProgram = CloytUisProgram(folderOfTheIdesEnvironment().resolve(FILE_NAME))

        private fun folderOfTheIdesEnvironment(): Path =
            System.getenv(VARIABLE_NAMING_ANOTHER_FOLDER)?.takeIf { it.isNotEmpty() }?.let(Path::of)
                ?: Path.of(System.getenv("LOCALAPPDATA"), "Cloyt", "bin", "ui")
    }
}
