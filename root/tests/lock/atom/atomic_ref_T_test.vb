
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class atomic_ref_T_test
    <test>
    Private Shared Sub can_exchange()
        Dim r As New atomic_ref(Of String)()
        assertion.is_null(r.exchange("abc"))
        assertion.reference_equal(r.exchange("def"), "abc")
        assertion.reference_equal(r.get(), "def")
    End Sub

    <test>
    Private Shared Sub can_compare_exchange()
        Dim r As New atomic_ref(Of String)()
        assertion.is_null(r.compare_exchange("abc", Nothing))
        assertion.reference_equal(r.compare_exchange("def", "abc"), "abc")
        assertion.reference_equal(r.get(), "def")
    End Sub

    <test>
    Private Shared Sub has_reference_type_generic_constraint()
        Dim attrs As GenericParameterAttributes =
            GetType(atomic_ref(Of )).GetGenericArguments()(0).GenericParameterAttributes()
        assertion.not_equal(attrs And GenericParameterAttributes.ReferenceTypeConstraint,
                            GenericParameterAttributes.None)
    End Sub

    Private Sub New()
    End Sub
End Class
