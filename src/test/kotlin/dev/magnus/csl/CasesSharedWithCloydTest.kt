package dev.magnus.csl

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assumptions.assumeTrue
import org.junit.jupiter.api.Test
import java.io.File

/**
 * Whether the cases shared with Cloyd's specifications ([CasesSharedWithCloyd]) are a true copy of Cloyd's, the
 * original, where Cloyt's checkout is: on Magnus's machine, not in CI, where it's skipped. A change to the cases is
 * made to Cloyd's, in Cloyt's checkout, and copied here.
 */
class CasesSharedWithCloydTest {

    @Test
    fun `the copy has Cloyd's files, as they are`() {
        assumeTrue(CasesSharedWithCloyd.isCloytsCheckoutHere, "No Cloyt's checkout here, to compare the copy with")
        val originals = CasesSharedWithCloyd.originalsFolders
        assertEquals(
            1,
            originals.size,
            "Cloyt's checkout, ${CasesSharedWithCloyd.CLOYTS_CHECKOUT}, should have one folder of the original cases, " +
                "named ${CasesSharedWithCloyd.ORIGINALS_FOLDER_NAME}, and has ${originals.size}: $originals",
        )
        val original = originals.single()
        assertEquals(
            textsIn(original),
            textsIn(CasesSharedWithCloyd.copy),
            "The copy of the cases differs from Cloyd's, the original, in $original: copy them over",
        )
    }

    /** The JSON files in [folder], by their names, each with its text, its lines ended alike wherever it was checked out. */
    private fun textsIn(folder: File): Map<String, String> =
        folder.listFiles { file -> file.extension == "json" }.orEmpty().associate { it.name to it.readText().replace("\r\n", "\n") }
}
