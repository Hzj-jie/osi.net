
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class delegate_info_test
    Private Interface i1
    End Interface

    Private Interface i2
    End Interface

    Private Class b
        Implements i1
    End Class

    Private Class c
        Inherits b
        Implements i2
    End Class

    Private Shared Function f(ByVal i As b) As b
        Return Nothing
    End Function

    Private Shared Sub void_no_arg()
    End Sub

    Private Shared Function ret_int() As Int32
        Return 0
    End Function

    Private Shared Sub take_obj(ByVal x As Object)
    End Sub

    Private Shared Sub take_comparable(ByVal x As IComparable)
    End Sub

    Private Shared Sub open_generic(Of U)(ByVal x As U)
    End Sub

    Private Shared Function can_create_delegate(Of D)(ByVal mi As MethodInfo) As Boolean
        Try
            Return Not [Delegate].CreateDelegate(GetType(D), mi, False) Is Nothing
        Catch ex As ArgumentException
            Return False
        End Try
    End Function

    Private Shared Sub assert_matches_runtime(Of D)(ByVal mi As MethodInfo, ByVal expected As Boolean)
        assertion.equal(can_create_delegate(Of D)(mi), expected)
        assertion.equal(delegate_info(Of D).match(mi), expected)
    End Sub

    <test>
    Private Shared Sub value_type_void_and_open_generic_cases()
        Dim void_mi As MethodInfo = GetType(delegate_info_test).GetMethod("void_no_arg",
                                                                          binding_flags.static_private_method)
        assert_matches_runtime(Of Action)(void_mi, True)
        assert_matches_runtime(Of Func(Of Object))(void_mi, False)

        Dim ret_int_mi As MethodInfo = GetType(delegate_info_test).GetMethod("ret_int",
                                                                             binding_flags.static_private_method)
        assert_matches_runtime(Of Func(Of Int32))(ret_int_mi, True)
        assert_matches_runtime(Of Func(Of Object))(ret_int_mi, False)
        assert_matches_runtime(Of Func(Of IComparable))(ret_int_mi, False)
        assert_matches_runtime(Of Action)(ret_int_mi, False)

        Dim take_obj_mi As MethodInfo = GetType(delegate_info_test).GetMethod("take_obj",
                                                                              binding_flags.static_private_method)
        assert_matches_runtime(Of Action(Of Object))(take_obj_mi, True)
        assert_matches_runtime(Of Action(Of String))(take_obj_mi, True)
        assert_matches_runtime(Of Action(Of Int32))(take_obj_mi, False)

        Dim take_cmp_mi As MethodInfo = GetType(delegate_info_test).GetMethod("take_comparable",
                                                                              binding_flags.static_private_method)
        assert_matches_runtime(Of Action(Of String))(take_cmp_mi, True)
        assert_matches_runtime(Of Action(Of Int32))(take_cmp_mi, False)

        Dim open_gen_mi As MethodInfo = GetType(delegate_info_test).GetMethod("open_generic",
                                                                              binding_flags.static_private_method)
        assert_matches_runtime(Of Action(Of Object))(open_gen_mi, False)
        assert_matches_runtime(Of Action(Of Int32))(open_gen_mi, False)
        assert_matches_runtime(Of Action(Of Int32))(open_gen_mi.MakeGenericMethod(GetType(Int32)), True)
        assert_matches_runtime(Of Action(Of Object))(open_gen_mi.MakeGenericMethod(GetType(Int32)), False)
        assert_matches_runtime(Of Action(Of String))(open_gen_mi.MakeGenericMethod(GetType(Object)), True)
        assert_matches_runtime(Of Action(Of Int32))(open_gen_mi.MakeGenericMethod(GetType(Object)), False)
    End Sub

    <test>
    Private Shared Sub run()
        success(Of b, b)()
        success(Of b, i1)()
        success(Of c, b)()
        success(Of c, i1)()

        fail(Of i1, b)()
        fail(Of i2, b)()
        fail(Of b, c)()
        fail(Of b, i2)()
        fail(Of i1, c)()
        fail(Of i2, c)()
        fail(Of i1, i2)()
        fail(Of i2, i2)()
    End Sub

    Private Shared Sub success(Of IT, OT)()
        assertion.is_true(delegate_info(Of Func(Of IT, OT)).match(method_info()))
    End Sub

    Private Shared Sub fail(Of IT, OT)()
        assertion.is_false(delegate_info(Of Func(Of IT, OT)).match(method_info()))
    End Sub

    Private Shared Function method_info() As MethodInfo
        Return GetType(delegate_info_test).GetMethod("f", binding_flags.static_private_method)
    End Function

    Private Sub New()
    End Sub
End Class
