package dev.magnus.claudesessions.cloytui

/**
 * Why Claude Sessions asks Cloyt for a project's window, which it tells Cloyt's UI with `cloyt-ui.exe --project <folder>
 * --because <why>`: the UI's log tells it, and while Cloyt's Projects Dashboard is open, Cloyt opens no window
 * [IDE_OPENED_THE_PROJECT] asks for, since the dashboard shows the project. A UI from before 2026-11-24 ignores it.
 *
 * @property inTheRequest How the local API of Cloyt's UI names it, in `POST /windows/show`'s `because`.
 */
enum class WhyTheWindowIsAskedFor(val inTheRequest: String) {
    /** The IDE opened the project, with no word from the user: [ShowTheProjectInCloyt]. */
    IDE_OPENED_THE_PROJECT("ideOpenedTheProject"),

    /** The user asked, with Tools > Show the Project in Cloyt: [ShowTheProjectInCloytAction]. */
    THE_USER_ASKED("magnusAsked"),
}
