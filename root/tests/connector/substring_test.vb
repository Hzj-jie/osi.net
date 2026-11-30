
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class substring_test
    <test>
    Private Shared Sub strmid_avoids_uint32_overflow()
        assertion.equal(strmid("hello", CUInt(2), max_uint32 - uint32_1), "llo")
        assertion.equal(strmid("hello", CUInt(2), max_uint32), "llo")
        assertion.equal(strmid("hello", CUInt(2), CUInt(2)), "ll")
        assertion.equal(strmid("hello", CUInt(5), uint32_1), "")
        assertion.is_null(strmid("hello", CUInt(6), uint32_1))

        Dim sb As New StringBuilder("hello")
        assertion.equal(strmid(sb, CUInt(2), max_uint32 - uint32_1), "llo")
        assertion.equal(strmid(sb, CUInt(2), max_uint32), "llo")
        assertion.equal(strmid(sb, CUInt(2), CUInt(2)), "ll")
        assertion.equal(strmid(sb, CUInt(5), uint32_1), "")
        assertion.is_null(strmid(sb, CUInt(6), uint32_1))
    End Sub

    Private Sub New()
    End Sub
End Class
