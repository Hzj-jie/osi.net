
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class invoker_test2
    Private Class b
        Public Function a() As Boolean
            Return False
        End Function
    End Class

    Private Class c
        Inherits b
    End Class

    Private NotInheritable Class return_types
        Public Function get_str() As String
            Return "hello"
        End Function

        Public Function get_obj() As Object
            Return CObj("world")
        End Function

        Public Shared Function static_str() As String
            Return "s_hello"
        End Function

        Public Shared Function static_obj() As Object
            Return CObj("s_world")
        End Function
    End Class

    <test>
    Private Shared Sub with_object_without_type()
        Dim f As invoker(Of Func(Of Boolean)) = Nothing
        assertion.is_true(invoker.of(f).
                        with_object(New b()).
                        with_binding_flags(binding_flags.instance_public_method).
                        with_name("a").
                        build(f))
        assertion.is_true(invoker.of(f).
                        with_object(New c()).
                        with_binding_flags(binding_flags.instance_public_method).
                        with_name("a").
                        build(f))
    End Sub

    <test>
    Private Shared Sub with_object_with_type()
        Dim f As invoker(Of Func(Of Boolean)) = Nothing
        assertion.is_true(invoker.of(f).
                        with_object(New b()).
                        with_type(Of b)().
                        with_binding_flags(binding_flags.instance_public_method Or BindingFlags.DeclaredOnly).
                        with_name("a").
                        build(f))
        assertion.is_false(invoker.of(f).
                         with_object(New c()).
                         with_binding_flags(binding_flags.instance_public_method Or BindingFlags.DeclaredOnly).
                         with_name("a").
                         build(f))
    End Sub

    <test>
    Private Shared Sub without_object_with_not_resolved_delegate()
        Dim f As invoker = Nothing
        Dim r As Object = Nothing
        assertion.is_true(invoker.of(f).
                        with_type(Of b)().
                        with_binding_flags(binding_flags.instance_public_method).
                        with_name("a").
                        build(f))
        assertion.is_true(f.post_binding())
        assertion.is_false(f.pre_binding())
        assertion.is_true(f.post_alloc_invoke(r))
        assertion.is_false(direct_cast(Of Boolean)(r))

        assertion.is_true(invoker.of(f).
                        with_type(Of c)().
                        with_binding_flags(binding_flags.instance_public_method).
                        with_name("a").
                        build(f))
        assertion.is_true(f.post_binding())
        assertion.is_false(f.pre_binding())
        assertion.is_true(f.post_alloc_invoke(r))
        assertion.is_false(direct_cast(Of Boolean)(r))
    End Sub

    <test>
    Private Shared Sub with_object_with_not_resolved_delegate()
        Dim f As invoker = Nothing
        assertion.is_true(invoker.of(f).
                        with_binding_flags(binding_flags.instance_public_method).
                        with_name("a").
                        with_object(New b()).
                        build(f))
        If assertion.is_true(f.pre_binding()) Then
            assertion.is_false(direct_cast(Of Boolean)(f.pre_bind()({})))
        End If
        assertion.is_false(f.post_binding())
    End Sub

    <test>
    Private Shared Sub with_object_with_unmatch_signature()
        Dim f As invoker(Of Func(Of Int32)) = Nothing
        Dim r As Object = Nothing
        assertion.is_true(invoker.of(f).
                        with_type(Of b)().
                        with_binding_flags(binding_flags.instance_public_method).
                        with_name("a").
                        build(f))
        assertion.is_false(f.post_binding())
        assertion.is_false(f.pre_binding())
        assertion.is_true(f.invoke_only())
        assertion.is_true(f.post_alloc_invoke(r))
        assertion.is_false(direct_cast(Of Boolean)(r))
    End Sub

    <test>
    Private Shared Sub raw_bind_checks_covariant_return_type()
        Dim f_str As invoker = Nothing
        assertion.is_true(invoker.of(f_str).
                          with_type(Of return_types)().
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("get_str").
                          build(f_str))

        Dim bound_obj As Func(Of Object(), Object) = Nothing
        Dim bound_str As Func(Of Object(), String) = Nothing
        assertion.is_true(f_str.post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "hello")
        assertion.is_true(f_str.post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({}), "hello")
        assertion.is_true(f_str.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "hello")

        Dim f_obj As invoker = Nothing
        assertion.is_true(invoker.of(f_obj).
                          with_type(Of return_types)().
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("get_obj").
                          build(f_obj))
        assertion.is_true(f_obj.post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "world")
        assertion.is_false(f_obj.post_alloc_raw_bind(bound_str))
        assertion.is_false(f_obj.pre_or_post_alloc_raw_bind(bound_str))

        Dim fs_str As invoker = Nothing
        assertion.is_true(invoker.of(fs_str).
                          with_type(Of return_types)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("static_str").
                          build(fs_str))
        assertion.is_true(fs_str.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "s_hello")
        assertion.is_true(fs_str.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({}), "s_hello")

        Dim fs_obj As invoker = Nothing
        assertion.is_true(invoker.of(fs_obj).
                          with_type(Of return_types)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("static_obj").
                          build(fs_obj))
        assertion.is_true(fs_obj.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "s_world")
        assertion.is_false(fs_obj.pre_or_post_alloc_raw_bind(bound_str))
    End Sub

    Private Sub New()
    End Sub
End Class
