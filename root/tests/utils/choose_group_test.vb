
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class choose_group_test
    <test>
    Private Shared Sub returns_distinct_combinations()
        Dim r As vector(Of Int32()) = choose_group({1, 2, 3, 4}, 2)
        assertion.is_not_null(r)
        assertion.equal(r.size(), CUInt(6))
        assertion.array_equal(r(0), {1, 2})
        assertion.array_equal(r(1), {1, 3})
        assertion.array_equal(r(2), {1, 4})
        assertion.array_equal(r(3), {2, 3})
        assertion.array_equal(r(4), {2, 4})
        assertion.array_equal(r(5), {3, 4})
    End Sub

    Private Sub New()
    End Sub
End Class
