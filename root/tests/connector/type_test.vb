
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_test
    Private Shared Sub run_case(ByVal name As String)
        Dim t As Type = Nothing
        assertion.is_true(t.[New](name))
        assertion.is_not_null(t)
        assertion.equal(t, GetType(type_test))
    End Sub

    Private Shared Sub run_case(ByVal type_name As String, ByVal assembly_name As String)
        Dim t As Type = Nothing
        assertion.is_true(t.[New](type_name, assembly_name))
        assertion.is_not_null(t)
        assertion.equal(t, GetType(type_test))
    End Sub

    Private Shared Sub run_failed_case(ByVal name As String)
        Dim t As Type = Nothing
        assertion.is_false(t.[New](name))
        assertion.is_null(t)
    End Sub

    Private Shared Sub run_failed_case(ByVal type_name As String, ByVal assembly_name As String)
        Dim t As Type = Nothing
        assertion.is_false(t.[New](type_name, assembly_name))
        assertion.is_null(t)
    End Sub

    Private Class c
    End Class

    <test>
    Private Shared Sub new_tests()
        ' osi.tests.root.connector.type_test, osi.tests.root.connector, version ...
        run_case(GetType(type_test).AssemblyQualifiedName())
        run_case(GetType(type_test).AssemblyQualifiedName(), default_str)
        run_case(GetType(type_test).AssemblyQualifiedName(), default_string)

        ' osi.tests.root.connector.type_test, osi.tests.root.connector
        run_case(strcat(GetType(type_test).full_name(),
                        character.comma,
                        character.blank,
                        GetType(type_test).Assembly().GetName().Name()))
        run_case(strcat(GetType(type_test).full_name(),
                        character.comma,
                        character.blank,
                        GetType(type_test).Assembly().GetName().Name()),
                 default_str)
        run_case(strcat(GetType(type_test).full_name(),
                        character.comma,
                        character.blank,
                        GetType(type_test).Assembly().GetName().Name()),
                 default_string)

        ' osi.tests.root.connector.type_test
        run_case(GetType(type_test).full_name())
        run_case(GetType(type_test).full_name(), default_str)
        run_case(GetType(type_test).full_name(), default_string)

        run_case(GetType(type_test).full_name(), GetType(type_test).Assembly().GetName().FullName())
        run_case(GetType(type_test).full_name(), GetType(type_test).Assembly().GetName().Name())
        run_case(".type_test", GetType(type_test).Assembly().GetName().FullName())
        run_case(".type_test", GetType(type_test).Assembly().GetName().Name())

        run_failed_case(strcat(GetType(type_test).AssemblyQualifiedName(), "..."))
        run_failed_case(strcat(GetType(type_test).full_name(),
                               GetType(type_test).Assembly().GetName().Name()))
        run_failed_case(strcat(GetType(type_test).full_name(), "..."))
        run_failed_case(strcat(".", GetType(type_test).full_name()), GetType(type_test).Assembly().GetName().FullName())
        run_failed_case(strcat(".", GetType(type_test).full_name()), GetType(type_test).Assembly().GetName().Name())
        run_failed_case("..type_test", GetType(type_test).Assembly().GetName().FullName())
        run_failed_case("..type_test", GetType(type_test).Assembly().GetName().Name())
        run_failed_case("type_test", GetType(type_test).Assembly().GetName().FullName())
        run_failed_case("type_test", GetType(type_test).Assembly().GetName().Name())
    End Sub

    <test>
    Private Shared Sub nested_classes_news_test()
        Dim t As Type = Nothing
        assertion.is_true(t.[New](GetType(c).full_name()))
        assertion.equal(t, GetType(c))
        assertion.is_true(t.[New](".type_test+c", GetType(type_test).Assembly().GetName().FullName()))
        assertion.equal(t, GetType(c))
    End Sub

    <test>
    Private Shared Sub assembly_overload_new_tests()
        Dim asm As Assembly = GetType(type_test).Assembly()
        Dim t As Type = Nothing

        assertion.is_true(t.[New](asm, GetType(type_test).full_name()))
        assertion.equal(t, GetType(type_test))

        t = Nothing
        assertion.is_true(t.[New](asm, GetType(c).full_name()))
        assertion.equal(t, GetType(c))

        t = Nothing
        assertion.is_false(t.[New](asm, "nonexistent.type"))
        assertion.is_null(t)

        t = Nothing
        assertion.is_true(t.[New](asm, GetType(type_test).full_name(), asm.GetName().Name()))
        assertion.equal(t, GetType(type_test))

        t = Nothing
        assertion.is_true(t.[New](asm, GetType(type_test).full_name(), asm.GetName().FullName()))
        assertion.equal(t, GetType(type_test))

        t = Nothing
        assertion.is_true(t.[New](asm, ".type_test", asm.GetName().Name()))
        assertion.equal(t, GetType(type_test))

        t = Nothing
        assertion.is_true(t.[New](asm, ".type_test", asm.GetName().FullName()))
        assertion.equal(t, GetType(type_test))

        t = Nothing
        assertion.is_true(t.[New](asm, ".type_test+c", asm.GetName().FullName()))
        assertion.equal(t, GetType(c))

        t = Nothing
        assertion.is_true(t.[New](asm, GetType(type_test).full_name(), default_str))
        assertion.equal(t, GetType(type_test))

        t = Nothing
        assertion.is_false(t.[New](asm, "type_test", asm.GetName().Name()))
        assertion.is_null(t)
    End Sub

    Private Interface i1(Of T)
    End Interface

    Private Interface i2(Of T, T2)
    End Interface

    Private Class c1(Of T)
        Implements i1(Of T)
    End Class

    Private Class c2(Of T, T2)
        Implements i2(Of T, T2)
    End Class

    Private Class c3(Of T)
        Inherits c1(Of T)
    End Class

    <test>
    Private Shared Sub generic_type_is_tests()
        assertion.is_true(GetType(i1(Of Int32)).generic_type_is(GetType(i1(Of ))))
        assertion.is_true(GetType(c1(Of Int32)).generic_type_is(GetType(c1(Of ))))
        assertion.is_false(GetType(i1(Of Int32)).generic_type_is(GetType(c1(Of ))))
        assertion.is_false(GetType(c1(Of Int32)).generic_type_is(GetType(i1(Of ))))

        assertion.is_false(GetType(i1(Of Int32)).generic_type_is(GetType(i1(Of Int32))))
        assertion.is_false(GetType(c1(Of Int32)).generic_type_is(GetType(c1(Of Int32))))

        assertion.is_true(GetType(i2(Of Int32, UInt32)).generic_type_is(GetType(i2(Of ,))))
        assertion.is_true(GetType(c2(Of Int32, UInt32)).generic_type_is(GetType(c2(Of ,))))
        assertion.is_false(GetType(i2(Of Int32, UInt32)).generic_type_is(GetType(c2(Of ,))))
        assertion.is_false(GetType(c2(Of Int32, UInt32)).generic_type_is(GetType(i2(Of ,))))

        assertion.is_false(GetType(i2(Of Int32, UInt32)).generic_type_is(GetType(i2(Of Int32, UInt32))))
        assertion.is_false(GetType(c2(Of Int32, UInt32)).generic_type_is(GetType(c2(Of Int32, UInt32))))

        assertion.is_true(GetType(c3(Of Int32)).generic_type_is(GetType(c3(Of ))))
        assertion.is_false(GetType(c3(Of Int32)).generic_type_is(GetType(c1(Of ))))
    End Sub

    <test>
    Private Shared Sub new_preserves_output_on_failed_lookups()
        Dim sentinel As Type = GetType(type_test)
        Dim asm As System.Reflection.Assembly = sentinel.Assembly
        Dim t As Type = sentinel

        For Each bad As String In {"", Nothing, "osi.nonexistent.missing_type"}
            assertion.is_false(t.[New](bad))
            assertion.reference_equal(t, sentinel)
            assertion.is_false(t.[New](asm, bad))
            assertion.reference_equal(t, sentinel)
            assertion.is_false(t.[New](bad, asm.GetName().Name))
            assertion.reference_equal(t, sentinel)
            assertion.is_false(t.[New](asm, bad, asm.GetName().Name))
            assertion.reference_equal(t, sentinel)
        Next
    End Sub

    <test>
    Private Shared Sub null_type_constructor_and_alloc_helpers_return_null_or_false()
        Dim null_type As Type = Nothing
        assertion.is_null(null_type.constructors())
        assertion.is_null(null_type.first_constructor())

        Dim sentinel As New Object()
        Dim o As Object = sentinel
        assertion.is_false(null_type.alloc_with_parameterless_constructor(o))
        assertion.reference_equal(o, sentinel)
        assertion.is_false(null_type.alloc_with_public_parameterless_constructor(o))
        assertion.reference_equal(o, sentinel)
        assertion.is_null(null_type.alloc_with_parameterless_constructor())
        assertion.is_null(null_type.alloc_with_public_parameterless_constructor())
    End Sub

    <test>
    Private Shared Sub new_resolves_corelib_types_and_rejects_leading_dot_without_warning()
        Dim t As Type = Nothing
        assertion.is_true(t.[New]("System.Int32"))
        assertion.equal(t, GetType(Int32))
        assertion.is_true(t.[New]("System.Text.StringBuilder"))
        assertion.equal(t, GetType(System.Text.StringBuilder))
        assertion.is_true(t.[New]("System.IO.MemoryStream"))
        assertion.equal(t, GetType(System.IO.MemoryStream))
        assertion.is_true(t.[New]("System.Collections.Generic.List`1"))
        assertion.equal(t, GetType(System.Collections.Generic.List(Of )))
        assertion.is_true(t.[New](GetType(type_test).FullName))
        assertion.equal(t, GetType(type_test))

        Dim sentinel As Type = GetType(type_test)
        t = sentinel
        Dim warn_log As String = error_event.capture_log(
            error_type.warning,
            Sub()
                assertion.is_false(t.[New](".type_test"))
                assertion.reference_equal(t, sentinel)
            End Sub)
        assertion.is_true(warn_log.null_or_empty(), warn_log)
    End Sub

    Private Sub New()
    End Sub
End Class
