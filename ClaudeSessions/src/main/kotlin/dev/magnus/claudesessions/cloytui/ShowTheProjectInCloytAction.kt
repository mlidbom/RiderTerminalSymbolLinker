package dev.magnus.claudesessions.cloytui

import com.intellij.openapi.actionSystem.ActionUpdateThread
import com.intellij.openapi.actionSystem.AnActionEvent
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.DumbAwareAction

/**
 * Tools > Show the Project in Cloyt, Ctrl+Alt+Shift+Y: the way from the IDE to the project's window in Cloyt, which
 * brings it forward, or opens it when it was closed, as opening the project does ([ProjectWindowInCloyt]).
 */
class ShowTheProjectInCloytAction : DumbAwareAction() {
    override fun getActionUpdateThread() = ActionUpdateThread.BGT

    override fun update(event: AnActionEvent) {
        event.presentation.isEnabled = event.project?.basePath != null
    }

    override fun actionPerformed(event: AnActionEvent) {
        val project = event.project ?: return
        ApplicationManager.getApplication().executeOnPooledThread { ProjectWindowInCloyt(project).show(WhyTheWindowIsAskedFor.THE_USER_ASKED) }
    }
}
