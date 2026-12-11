package dev.magnus.csl

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assumptions.assumeTrue
import org.junit.jupiter.api.Test
import java.io.File

/**
 * Whether the cases shared with the specifications of Cloyt's UI ([CasesSharedWithCloyt]) are a true copy of Cloyt's,
 * the original, where Cloyt's checkout is: on Magnus's machine, not in CI, where it's skipped. A change to the cases
 * is made to Cloyt's, in its checkout, and copied here.
 */
class CasesSharedWithCloytTest {

    @Test
    fun `the copy has Cloyt's files, as they are`() {
        assumeTrue(CasesSharedWithCloyt.isCloytsCheckoutHere, "No Cloyt's checkout here, to compare the copy with")
        val originals = CasesSharedWithCloyt.originalsFolders
        assertEquals(
            1,
            originals.size,
            "Cloyt's checkout, ${CasesSharedWithCloyt.CLOYTS_CHECKOUT}, should have one folder of the original cases, " +
                "named ${CasesSharedWithCloyt.ORIGINALS_FOLDER_NAME}, and has ${originals.size}: $originals",
        )
        val original = originals.single()
        assertEquals(
            textsIn(original),
            textsIn(CasesSharedWithCloyt.copy),
            "The copy of the cases differs from Cloyt's, the original, in $original: copy them over",
        )
    }

    /** The JSON files in [folder], by their names, each with its text, its lines ended alike wherever it was checked out. */
    private fun textsIn(folder: File): Map<String, String> =
        folder.listFiles { file -> file.extension == "json" }.orEmpty().associate { it.name to it.readText().replace("\r\n", "\n") }
}
