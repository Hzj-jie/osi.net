
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class getter_test
    Private NotInheritable Class stub_getter(Of T)
        Implements getter(Of T)

        Private ReadOnly result As Boolean
        Private ReadOnly value As T

        Public Sub New(ByVal result As Boolean, ByVal value As T)
            Me.result = result
            Me.value = value
        End Sub

        Public Function [get](ByRef k As T) As Boolean Implements getter(Of T).get
            k = value
            Return result
        End Function
    End Class

    <test>
    Private Shared Sub not_null_getter_preserves_output_on_failure_and_accepts_value_types()
        Dim sentinel As String = "keep"
        Dim s As String = sentinel

        assertion.is_false(not_null_getter.[New](New stub_getter(Of String)(True, Nothing)).get(s))
        assertion.reference_equal(s, sentinel)

        assertion.is_false(not_null_getter.[New](New stub_getter(Of String)(False, "overwrite")).get(s))
        assertion.reference_equal(s, sentinel)

        assertion.is_true(not_null_getter.[New](New stub_getter(Of String)(True, "ok")).get(s))
        assertion.equal(s, "ok")

        Dim n As Int32 = 99
        assertion.is_false(not_null_getter.[New](New stub_getter(Of Int32)(False, 7)).get(n))
        assertion.equal(n, 99)

        assertion.is_true(not_null_getter.[New](New stub_getter(Of Int32)(True, 0)).get(n))
        assertion.equal(n, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
