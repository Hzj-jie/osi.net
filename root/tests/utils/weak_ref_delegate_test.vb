
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class weak_ref_delegate_test
    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_value(ByVal default_value As Int32) As Func(Of Int32)
        Dim o As New Object()
        Dim f As Func(Of Int32) = weak_ref_delegate.bind(o,
                                                         Function(ByVal i As Object) As Int32
                                                             Return 100
                                                         End Function,
                                                         default_value)
        assertion.equal(f(), 100)
        GC.KeepAlive(o)
        Return f
    End Function

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_ref(ByVal default_value As String) As Func(Of String)
        Dim o As New Object()
        Dim f As Func(Of String) = weak_ref_delegate.bind(o,
                                                          Function(ByVal i As Object) As String
                                                              Return "alive"
                                                          End Function,
                                                          default_value)
        assertion.equal(f(), "alive")
        GC.KeepAlive(o)
        Return f
    End Function

    <test>
    Private Shared Sub action_bind()
        Dim r As Boolean = False
        Dim o As New Object()
        weak_ref_delegate.bind(o, Sub(ByVal i As Object)
                                      assertion.reference_equal(i, o)
                                      r = True
                                  End Sub)()
        assertion.is_true(r)
    End Sub

    <test>
    Private Shared Sub func_bind()
        Dim r As Boolean = False
        Dim o As New Object()
        Dim j As Object = weak_ref_delegate.bind(o, Function(ByVal i As Object) As Object
                                                        assertion.reference_equal(i, o)
                                                        r = True
                                                        Return i
                                                    End Function)()
        assertion.is_true(r)
        assertion.reference_equal(o, j)
    End Sub

    <test>
    Private Shared Sub func_bind_returns_default_value_after_gc()
        Dim fv As Func(Of Int32) = bind_temp_value(42)
        Dim fr As Func(Of String) = bind_temp_ref("fallback")
        garbage_collector.waitfor_collect()
        assertion.equal(fv(), 42)
        assertion.equal(fr(), "fallback")
    End Sub

    Private Structure sample_value
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Structure

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_action(ByVal calls As ref(Of Int32)) As Action
        Dim o As New Object()
        Dim a As Action = weak_ref_delegate.bind(o, Sub(ByVal i As Object)
                                                        assertion.is_not_null(i)
                                                        calls.set((+calls) + 1)
                                                    End Sub)
        a()
        assertion.equal(+calls, 1)
        GC.KeepAlive(o)
        Return a
    End Function

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_int_func(ByVal default_value As Int32, ByVal calls As ref(Of Int32)) As Func(Of Int32)
        Return weak_ref_delegate.bind(123,
                                      Function(ByVal i As Int32) As Int32
                                          calls.set((+calls) + 1)
                                          Return i + 1
                                      End Function,
                                      default_value)
    End Function

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_int_action(ByVal calls As ref(Of Int32)) As Action
        Return weak_ref_delegate.bind(123,
                                      Sub(ByVal i As Int32)
                                          calls.set((+calls) + i)
                                      End Sub)
    End Function

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_struct_func(ByVal default_value As Int32,
                                                  ByVal calls As ref(Of Int32)) As Func(Of Int32)
        Return weak_ref_delegate.bind(New sample_value(77),
                                      Function(ByVal i As sample_value) As Int32
                                          calls.set((+calls) + 1)
                                          Return i.v
                                      End Function,
                                      default_value)
    End Function

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_struct_action(ByVal calls As ref(Of Int32)) As Action
        Return weak_ref_delegate.bind(New sample_value(77),
                                      Sub(ByVal i As sample_value)
                                          calls.set((+calls) + i.v)
                                      End Sub)
    End Function

    <test>
    Private Shared Sub action_bind_skips_after_gc()
        Dim calls As New ref(Of Int32)(0)
        Dim a As Action = bind_temp_action(calls)
        garbage_collector.waitfor_collect()
        a()
        assertion.equal(+calls, 1)
    End Sub

    <test>
    Private Shared Sub value_type_bind_stops_invoking_after_gc()
        Dim int_func_calls As New ref(Of Int32)(0)
        Dim int_action_calls As New ref(Of Int32)(0)
        Dim struct_func_calls As New ref(Of Int32)(0)
        Dim struct_action_calls As New ref(Of Int32)(0)

        Dim fi As Func(Of Int32) = bind_temp_int_func(99, int_func_calls)
        Dim ai As Action = bind_temp_int_action(int_action_calls)
        Dim fs As Func(Of Int32) = bind_temp_struct_func(88, struct_func_calls)
        Dim [as] As Action = bind_temp_struct_action(struct_action_calls)

        garbage_collector.waitfor_collect()

        assertion.equal(fi(), 99)
        assertion.equal(+int_func_calls, 0)
        ai()
        assertion.equal(+int_action_calls, 0)
        assertion.equal(fs(), 88)
        assertion.equal(+struct_func_calls, 0)
        [as]()
        assertion.equal(+struct_action_calls, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
