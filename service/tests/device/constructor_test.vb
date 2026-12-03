
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.utt
Imports osi.service.argument
Imports osi.service.device

Public Class constructor_test
    Inherits [case]

    Private Class protector1
        Private Sub New()
        End Sub
    End Class

    Private Class protector2
        Private Sub New()
        End Sub
    End Class

    Private Shared ReadOnly t1 As String
    Private Shared ReadOnly t2 As String

    Shared Sub New()
        t1 = GetType(protector1).AssemblyQualifiedName()
        t2 = GetType(protector2).AssemblyQualifiedName()
        assert(Not t1.null_or_empty())
        assert(Not t2.null_or_empty())
    End Sub

    Public Overrides Function prepare() As Boolean
        garbage_collector.repeat_collect()
        mock_dev(Of protector1).reset()
        mock_dev(Of protector2).reset()
        Return assertion.is_true(constructor(Of mock_dev_interface).register(
                               t1,
                               osi.service.selector.make_allocator(Function(s As var) As mock_dev_interface
                                                                       Return New mock_dev(Of protector1)()
                                                                   End Function))) AndAlso
               assertion.is_true(constructor(Of mock_dev_interface).register(
                               t2,
                               osi.service.selector.make_allocator(Function(s As var) As mock_dev_interface
                                                                       Return New mock_dev(Of protector2)()
                                                                   End Function))) AndAlso
               MyBase.prepare()
    End Function

    Private Class default_item
    End Class

    Private Class var_ref_item
    End Class

    Private Shared Sub distinct_value_equal_vars_preserve_reference_case()
        constructor(Of var_ref_item).clear()
        Try
            Dim last_default_var As var = Nothing
            assertion.is_true(constructor(Of var_ref_item).register(
                osi.service.selector.make_allocator(Function(s As var) As var_ref_item
                                                        last_default_var = s
                                                        s.bind("bound-key")
                                                        Return New var_ref_item()
                                                    End Function)))
            Dim v1 As New var()
            Dim v2 As New var()
            Dim r As var_ref_item = Nothing
            assertion.is_true(constructor(Of var_ref_item).resolve(v1, r))
            assertion.reference_equal(last_default_var, v1)
            assertion.is_true(constructor(Of var_ref_item).resolve(v2, r))
            assertion.reference_equal(last_default_var, v2)
            assertion.not_reference_equal(v1, v2)

            Dim v3 As New var({"positional-val"})
            Dim v4 As New var({"positional-val"})
            assertion.is_true(constructor(Of var_ref_item).resolve(v3, r))
            assertion.reference_equal(last_default_var, v3)
            assertion.is_true(constructor(Of var_ref_item).resolve(v4, r))
            assertion.reference_equal(last_default_var, v4)

            Dim typed_name As String = guid_str()
            Dim last_typed_var As var = Nothing
            assertion.is_true(constructor(Of var_ref_item).register(
                typed_name,
                osi.service.selector.make_allocator(Function(s As var) As var_ref_item
                                                        last_typed_var = s
                                                        s.bind("typed-bound-key")
                                                        Return New var_ref_item()
                                                    End Function)))
            Dim tv1 As New var({strcat("--type=", typed_name), "positional-val"})
            Dim tv2 As New var({strcat("--type=", typed_name), "positional-val"})
            assertion.is_true(constructor(Of var_ref_item).resolve(tv1, r))
            assertion.reference_equal(last_typed_var, tv1)
            assertion.is_true(constructor(Of var_ref_item).resolve(tv2, r))
            assertion.reference_equal(last_typed_var, tv2)
            assertion.not_reference_equal(tv1, tv2)
        Finally
            constructor(Of var_ref_item).clear()
        End Try
    End Sub

    Private Shared Sub null_var_case()
        Dim r As mock_dev_interface = Nothing
        assertion.is_false(constructor(Of mock_dev_interface).resolve(DirectCast(Nothing, var), r))
        assertion.is_null(r)
        assertion.is_false(constructor(Of mock_dev_interface).resolve("type", DirectCast(Nothing, var), r))
        assertion.is_null(r)
    End Sub

    Private Shared Sub concurrent_default_register_erase_resolve_case()
        constructor(Of default_item).clear()
        Try
            Const thread_count As Int32 = 4
            Const iterations As Int32 = 2000
            Dim registered_count As New atomic_int()
            Dim erased_count As New atomic_int()
            Dim allocator As osi.service.selector.allocator(Of default_item, var) =
                osi.service.selector.make_allocator(Function(s As var) As default_item
                                                        Return New default_item()
                                                    End Function)
            Dim threads(thread_count - 1) As Thread
            For i As Int32 = 0 To thread_count - 1
                threads(i) = New Thread(Sub()
                                            Dim empty_var As New var()
                                            For j As Int32 = 0 To iterations - 1
                                                If constructor(Of default_item).register(allocator) Then
                                                    registered_count.increment()
                                                End If
                                                Dim item As default_item = Nothing
                                                If constructor(Of default_item).resolve(empty_var, item) Then
                                                    assertion.is_not_null(item)
                                                End If
                                                If constructor(Of default_item).erase() Then
                                                    erased_count.increment()
                                                End If
                                            Next
                                        End Sub)
                threads(i).Start()
            Next
            For i As Int32 = 0 To thread_count - 1
                threads(i).Join()
            Next
            If constructor(Of default_item).erase() Then
                erased_count.increment()
            End If
            assertion.is_true(constructor(Of default_item).empty())
            assertion.more(+registered_count, 0)
            assertion.equal(+registered_count, +erased_count)
        Finally
            constructor(Of default_item).clear()
        End Try
    End Sub

    Public Overrides Function run() As Boolean
        null_var_case()
        distinct_value_equal_vars_preserve_reference_case()
        concurrent_default_register_erase_resolve_case()
        resolve_preserves_output_on_wrapper_failure_case()
        Dim r As mock_dev_interface = Nothing
        assertion.is_true(constructor(Of mock_dev_interface).resolve(New var({strcat("--type=", t1)}), r))
        assertion.is_not_null(r)
        assertion.is_true(r.GetType().is(GetType(mock_dev(Of protector1))))
        assertion.equal(mock_dev(Of protector1).constructed(), uint32_1)
        assertion.equal(mock_dev(Of protector1).closed_instance_count(), uint32_0)
        assertion.equal(mock_dev(Of protector1).destructed(), uint32_0)
        GC.KeepAlive(r)

        Dim name As String = strcat("mock_dev_interface + ", guid_str())
        r = Nothing
        assertion.is_true(constructor(Of mock_dev_interface).resolve(
                        New var({strcat("--type=", t2), strcat("--name=", name)}),
                        r))
        assertion.is_not_null(r)
        assertion.is_true(r.GetType().is(GetType(mock_dev(Of protector2))))
        assertion.equal(mock_dev(Of protector2).constructed(), uint32_1)
        assertion.equal(mock_dev(Of protector2).closed_instance_count(), uint32_0)
        assertion.equal(mock_dev(Of protector2).destructed(), uint32_0)
        GC.KeepAlive(r)
        If assertion.is_true(device_pool_manager.register(name, singleton_device_pool.[New](r.make_device()))) Then
            Dim p As singleton_device_pool(Of mock_dev_interface) = Nothing
            assertion.is_true(
                device_pool_manager.get(Of mock_dev_interface, singleton_device_pool(Of mock_dev_interface))(name, p))
            If assertion.is_not_null(p) Then
                Dim i As idevice(Of mock_dev_interface) = Nothing
                assertion.is_true(p.get(i))
                assertion.reference_equal(i.get(), r)
            End If
            assertion.is_true(device_pool_manager.retire(Of mock_dev_interface)(name))
        End If
        Return True
    End Function

    Public Overrides Function finish() As Boolean
        Return assertion.is_true(constructor(Of mock_dev_interface).erase(t1)) And
               assertion.is_true(constructor(Of mock_dev_interface).erase(t2)) And
               MyBase.finish()
    End Function

    Private NotInheritable Class resolve_wrap_item
        Public ReadOnly tag As String

        Public Sub New(ByVal tag As String)
            Me.tag = tag
        End Sub
    End Class

    Private Shared Sub resolve_preserves_output_on_wrapper_failure_case()
        constructor(Of resolve_wrap_item).clear()
        wrapper(Of resolve_wrap_item).clear()
        Try
            Dim typed_name As String = guid_str()
            Dim ok_wrap As String = guid_str()
            Dim fail_wrap As String = guid_str()
            Dim unknown_wrap As String = guid_str()

            assertion.is_true(constructor(Of resolve_wrap_item).register(
                              typed_name,
                              Function(ByVal v As var) As resolve_wrap_item
                                  Return New resolve_wrap_item("typed")
                              End Function))
            assertion.is_true(constructor(Of resolve_wrap_item).register(
                              Function(ByVal v As var) As resolve_wrap_item
                                  Return New resolve_wrap_item("default")
                              End Function))
            assertion.is_true(wrapper(Of resolve_wrap_item).register(
                              ok_wrap,
                              Function(ByVal v As var, ByVal i As resolve_wrap_item, ByRef r As resolve_wrap_item) As Boolean
                                  r = New resolve_wrap_item(strcat("wrapped:", i.tag))
                                  Return True
                              End Function))
            assertion.is_true(wrapper(Of resolve_wrap_item).register(
                              fail_wrap,
                              Function(ByVal v As var, ByVal i As resolve_wrap_item, ByRef r As resolve_wrap_item) As Boolean
                                  Return False
                              End Function))

            Dim sentinel As New resolve_wrap_item("sentinel")
            Dim o As resolve_wrap_item = sentinel

            assertion.is_false(constructor(Of resolve_wrap_item).resolve(
                               New var({strcat("--type=", typed_name), strcat("--wrapper=", unknown_wrap)}), o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false(constructor(Of resolve_wrap_item).resolve(
                               New var({strcat("--type=", typed_name), strcat("--wrapper=", fail_wrap)}), o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false(constructor(Of resolve_wrap_item).resolve(
                               New var({strcat("--wrapper=", unknown_wrap)}), o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false(constructor(Of resolve_wrap_item).resolve(
                               New var({strcat("--wrapper=", fail_wrap)}), o))
            assertion.reference_equal(o, sentinel)

            assertion.is_true(constructor(Of resolve_wrap_item).resolve(
                              New var({strcat("--type=", typed_name), strcat("--wrapper=", ok_wrap)}), o))
            assertion.equal(o.tag, "wrapped:typed")

            o = sentinel
            assertion.is_true(constructor(Of resolve_wrap_item).resolve(
                              New var({strcat("--wrapper=", ok_wrap)}), o))
            assertion.equal(o.tag, "wrapped:default")
        Finally
            wrapper(Of resolve_wrap_item).clear()
            constructor(Of resolve_wrap_item).clear()
        End Try
    End Sub
End Class
