
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class simhash_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        For k As Int32 = 0 To 31
            Dim bit As UInt32 = uint32_1 << k
            assertion.equal(hamming_dist(uint32_0, bit), 1, k)
            assertion.equal(hamming_dist(bit, uint32_0), 1, k)
            assertion.equal(hamming_dist(bit, bit), 0, k)
        Next
        assertion.equal(hamming_dist(uint32_0, max_uint32), 32)
        assertion.equal(hamming_dist(&HAAAAAAAAUI, &H55555555UI), 32)
        assertion.equal(hamming_dist(&HF0F0F0F0UI, &HF0F0F0F0UI), 0)

        assertion.not_equal(simhash("ABC") And Not uint32_1, uint32_0)
        assertion.more(hamming_dist("ABC", "DEF"), 1)
        assertion.equal(similarity("ABC", "ABC"), 1)
        assertion.more_or_equal_and_less(similarity("ABC", "DEF"), 0, 1)
        Return True
    End Function
End Class
