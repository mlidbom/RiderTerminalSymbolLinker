package dev.magnus.claudesessions.cloytui

import com.intellij.openapi.project.Project
import com.intellij.openapi.startup.ProjectActivity
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.runInterruptible

/** As a project opens, has Cloyt show its window, unless its Projects Dashboard is open: [ProjectWindowInCloyt]. */
class ShowTheProjectInCloyt : ProjectActivity {
    override suspend fun execute(project: Project) = runInterruptible(Dispatchers.IO) { ProjectWindowInCloyt(project).show(WhyTheWindowIsAskedFor.IDE_OPENED_THE_PROJECT) }
}
