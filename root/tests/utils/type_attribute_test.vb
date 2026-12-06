
Imports osi.root.utils
Imports osi.root.utt

Public Class type_attribute_test
    Inherits [case]

    <type_attribute()>
    Private Class C1(Of T)
        Shared Sub New()
            type_attribute.of(Of C1(Of T)).set(GetType(T).FullName())
        End Sub
    End Class

    Private Shared Function run_case(Of T)() As Boolean
        Dim x As New C1(Of T)()
        assertion.is_true(type_attribute.has(Of C1(Of T))())
        assertion.equal(type_attribute.of(Of C1(Of T)).get(Of String)(), GetType(T).FullName())
        Dim y As Object = x
        assertion.is_true(type_attribute.has(y))
        assertion.equal(type_attribute.of(y).get(Of String)(), GetType(T).FullName())
        Return True
    End Function

    Private Class C2
    End Class

    <type_attribute()>
    Private Class C3
    End Class

    <type_attribute()>
    Private NotInheritable Class uninited_has_class
        Shared Sub New()
            type_attribute.of(Of uninited_has_class)().set("has_val")
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class uninited_of_class
        Shared Sub New()
            type_attribute.of(Of uninited_of_class)().set("of_val")
        End Sub
    End Class

    Private Shared Function runtime_type_init_cases() As Boolean
        assertion.is_true(type_attribute.has(GetType(uninited_has_class)))
        assertion.equal(type_attribute.of(GetType(uninited_has_class)).get(Of String)(), "has_val")
        assertion.equal(type_attribute.of(GetType(uninited_of_class)).get(Of String)(), "of_val")
        assertion.is_true(type_attribute.has(GetType(uninited_of_class)))
        assertion.is_false(type_attribute.has(GetType(C1(Of ))))
        Return True
    End Function

    Private Shared Function no_attribute_cases() As Boolean
        assertion.is_false(type_attribute.has(Of String)())
        assertion.is_false(type_attribute.has(Of Int32)())
        assertion.is_false(type_attribute.has(Of Int64)())
        assertion.is_false(type_attribute.has(Of Boolean)())
        assertion.is_false(type_attribute.has(Of Char)())
        assertion.is_false(type_attribute.has(Of C2)())
        assertion.is_false(type_attribute.has(Of C3)())
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return run_case(Of Int32)() AndAlso
               run_case(Of Int64)() AndAlso
               run_case(Of String)() AndAlso
               run_case(Of C1(Of Boolean))() AndAlso
               run_case(Of type_attribute_test)() AndAlso
               runtime_type_init_cases() AndAlso
               no_attribute_cases()
    End Function
End Class
