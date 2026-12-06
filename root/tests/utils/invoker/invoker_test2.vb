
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

    Private NotInheritable Class stateful_instance
        Private ReadOnly tag As String

        Public Sub New(ByVal tag As String)
            Me.tag = tag
        End Sub

        Public Function echo(ByVal x As Int32) As String
            Return strcat(tag, ":", x)
        End Function
    End Class

    Private NotInheritable Class private_ctor_static
        Private Sub New()
        End Sub

        Public Shared Function greet(ByVal x As Int32) As String
            Return strcat("static:", x)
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

    <test>
    Private Shared Sub pre_bound_instance_and_static_invoke_only_invokers()
        Dim r As Object = Nothing
        Dim bound_obj As Func(Of Object(), Object) = Nothing
        Dim bound_str As Func(Of Object(), String) = Nothing

        Dim f_inst As invoker = Nothing
        assertion.is_true(invoker.of(f_inst).
                          with_object(New stateful_instance("inst1")).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(f_inst))
        assertion.is_true(f_inst.pre_binding())
        assertion.is_false(f_inst.post_alloc_invoke(r, 7))
        assertion.is_true(f_inst.pre_or_post_alloc_invoke(r, 7))
        assertion.equal(direct_cast(Of String)(r), "inst1:7")
        assertion.is_true(f_inst.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({8})), "inst1:8")
        assertion.is_true(f_inst.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({9}), "inst1:9")

        Dim ft_inst As invoker(Of Func(Of Int32, String)) = Nothing
        assertion.is_true(invoker.of(ft_inst).
                          with_object(New stateful_instance("inst2")).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(ft_inst))
        assertion.is_true(ft_inst.pre_binding())
        assertion.is_false(ft_inst.post_alloc_invoke(r, 10))
        assertion.is_true(ft_inst.pre_or_post_alloc_invoke(r, 10))
        assertion.equal(direct_cast(Of String)(r), "inst2:10")
        assertion.is_true(ft_inst.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({11})), "inst2:11")
        assertion.is_true(ft_inst.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({12}), "inst2:12")

        Dim fs_invoke_only As invoker(Of Func(Of Boolean)) = Nothing
        assertion.is_true(invoker.of(fs_invoke_only).
                          with_type(Of private_ctor_static)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("greet").
                          build(fs_invoke_only))
        assertion.is_true(fs_invoke_only.static())
        assertion.is_false(fs_invoke_only.pre_binding())
        assertion.is_false(fs_invoke_only.post_binding())
        assertion.is_true(fs_invoke_only.invoke_only())
        assertion.is_false(fs_invoke_only.post_alloc_invoke(r, 13))
        assertion.is_true(fs_invoke_only.pre_or_post_alloc_invoke(r, 13))
        assertion.equal(direct_cast(Of String)(r), "static:13")

        Dim fs_typed As invoker(Of Func(Of Int32, String)) = Nothing
        assertion.is_true(invoker.of(fs_typed).
                          with_type(Of private_ctor_static)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("greet").
                          build(fs_typed))
        assertion.is_true(fs_typed.pre_binding())
        assertion.is_true(fs_typed.pre_or_post_alloc_invoke(r, 14))
        assertion.equal(direct_cast(Of String)(r), "static:14")
        assertion.is_true(fs_typed.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({15}), "static:15")
    End Sub

    <test>
    Private Shared Sub raw_bind_supports_invoke_only_instance_and_static_invokers()
        Dim bound_obj As Func(Of Object(), Object) = Nothing
        Dim bound_str As Func(Of Object(), String) = Nothing
        Dim bound_int As Func(Of Object(), Int32) = Nothing

        Dim f_inst_io As invoker(Of Func(Of Int32)) = Nothing
        assertion.is_true(invoker.of(f_inst_io).
                          with_type(Of return_types)().
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("get_str").
                          build(f_inst_io))
        assertion.is_true(f_inst_io.invoke_only())
        assertion.is_false(f_inst_io.pre_binding())
        assertion.is_false(f_inst_io.post_binding())
        assertion.is_false(f_inst_io.static())
        assertion.is_true(f_inst_io.post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "hello")
        assertion.is_true(f_inst_io.post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({}), "hello")
        assertion.is_false(f_inst_io.post_alloc_raw_bind(bound_int))
        assertion.is_true(f_inst_io.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({})), "hello")
        assertion.is_true(f_inst_io.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({}), "hello")
        assertion.is_false(f_inst_io.pre_or_post_alloc_raw_bind(bound_int))

        Dim fs_invoke_only As invoker(Of Func(Of Boolean)) = Nothing
        assertion.is_true(invoker.of(fs_invoke_only).
                          with_type(Of private_ctor_static)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("greet").
                          build(fs_invoke_only))
        assertion.is_true(fs_invoke_only.static())
        assertion.is_false(fs_invoke_only.pre_binding())
        assertion.is_false(fs_invoke_only.post_binding())
        assertion.is_true(fs_invoke_only.invoke_only())
        assertion.is_false(fs_invoke_only.post_alloc_raw_bind(bound_obj))
        assertion.is_false(fs_invoke_only.post_alloc_raw_bind(bound_str))
        assertion.is_true(fs_invoke_only.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({21})), "static:21")
        assertion.is_true(fs_invoke_only.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({22}), "static:22")
        assertion.is_false(fs_invoke_only.pre_or_post_alloc_raw_bind(bound_int))

        Dim f_pre As invoker = Nothing
        assertion.is_true(invoker.of(f_pre).
                          with_object(New stateful_instance("pre")).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(f_pre))
        assertion.is_true(f_pre.pre_binding())
        assertion.is_false(f_pre.post_alloc_raw_bind(bound_obj))
        assertion.is_false(f_pre.post_alloc_raw_bind(bound_str))

        Dim fs_pre As invoker(Of Func(Of Int32, String)) = Nothing
        assertion.is_true(invoker.of(fs_pre).
                          with_type(Of private_ctor_static)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("greet").
                          build(fs_pre))
        assertion.is_true(fs_pre.pre_binding())
        assertion.is_false(fs_pre.post_alloc_raw_bind(bound_obj))
        assertion.is_false(fs_pre.post_alloc_raw_bind(bound_str))
    End Sub

    <test>
    Private Shared Sub typed_invoke_only_with_bound_object_uses_instance_invoke()
        Dim r As Object = Nothing
        Dim rs As String = Nothing
        Dim bound_obj As Func(Of Object(), Object) = Nothing
        Dim bound_str As Func(Of Object(), String) = Nothing
        Dim bound_int As Func(Of Object(), Int32) = Nothing

        Dim f As invoker(Of Func(Of Boolean)) = Nothing
        assertion.is_true(invoker.of(f).
                          with_object(New stateful_instance("bound")).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(f))
        assertion.is_true(f.invoke_only())
        assertion.is_false(f.pre_binding())
        assertion.is_false(f.post_binding())
        assertion.is_true(f.instance_invocable())

        assertion.is_false(f.post_alloc_invoke(r, 41))
        assertion.is_false(f.post_alloc_invoke(rs, 41))
        assertion.is_false(f.post_alloc_raw_bind(bound_obj))
        assertion.is_false(f.post_alloc_raw_bind(bound_str))

        assertion.is_true(f.pre_or_post_alloc_invoke(r, 41))
        assertion.equal(direct_cast(Of String)(r), "bound:41")
        assertion.is_true(f.pre_or_post_alloc_invoke(rs, 42))
        assertion.equal(rs, "bound:42")
        assertion.is_true(f.pre_or_post_alloc_raw_bind(bound_obj))
        assertion.equal(direct_cast(Of String)(bound_obj({43})), "bound:43")
        assertion.is_true(f.pre_or_post_alloc_raw_bind(bound_str))
        assertion.equal(bound_str({44}), "bound:44")
        assertion.is_false(f.pre_or_post_alloc_raw_bind(bound_int))

        Dim f_default_ctor As invoker(Of Func(Of Int32)) = Nothing
        assertion.is_true(invoker.of(f_default_ctor).
                          with_object(New return_types()).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("get_str").
                          build(f_default_ctor))
        assertion.is_true(f_default_ctor.instance_invocable())
        assertion.is_false(f_default_ctor.post_alloc_invoke(r))
        assertion.is_false(f_default_ctor.post_alloc_raw_bind(bound_obj))
        assertion.is_true(f_default_ctor.pre_or_post_alloc_invoke(rs))
        assertion.equal(rs, "hello")
    End Sub

    <test>
    Private Shared Sub undefined_delegate_post_bind_rejects_null_object()
        Dim f As invoker = Nothing
        assertion.is_true(invoker.of(f).
                          with_type(Of stateful_instance)().
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(f))
        assertion.is_true(f.post_binding())
        Dim sentinel As Func(Of Object(), Object) = Function(ByVal params() As Object) As Object
                                                        Return "sentinel"
                                                    End Function
        Dim d As Func(Of Object(), Object) = sentinel
        assertion.is_false(f.post_bind(Nothing, d))
        assertion.reference_equal(d, sentinel)

        assertion.is_true(f.post_bind(New stateful_instance("ok"), d))
        assertion.equal(direct_cast(Of String)(d({5})), "ok:5")
    End Sub

    <test>
    Private Shared Sub undefined_delegate_identity_reports_target_method()
        Dim s1 As invoker = Nothing
        assertion.is_true(invoker.of(s1).
                          with_type(Of return_types)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("static_str").
                          build(s1))
        Dim s2 As invoker = Nothing
        assertion.is_true(invoker.of(s2).
                          with_type(Of private_ctor_static)().
                          with_binding_flags(binding_flags.static_public_method).
                          with_name("greet").
                          build(s2))
        assertion.is_true(s1.pre_binding())
        assertion.is_true(s2.pre_binding())
        assertion.equal(s1.identity(), s1.method_info().full_name())
        assertion.equal(s2.identity(), s2.method_info().full_name())
        assertion.not_equal(s1.identity(), s2.identity())
        assertion.is_false(s1.identity().Contains("static_invoke"))
        assertion.is_false(s2.identity().Contains("static_invoke"))

        Dim i1 As invoker = Nothing
        assertion.is_true(invoker.of(i1).
                          with_object(New stateful_instance("a")).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(i1))
        Dim i2 As invoker = Nothing
        assertion.is_true(invoker.of(i2).
                          with_object(New return_types()).
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("get_str").
                          build(i2))
        assertion.is_true(i1.pre_binding())
        assertion.is_true(i2.pre_binding())
        assertion.equal(i1.identity(), i1.method_info().full_name())
        assertion.equal(i2.identity(), i2.method_info().full_name())
        assertion.not_equal(i1.identity(), i2.identity())
        assertion.is_false(i1.identity().Contains("instance_invoke"))
        assertion.is_false(i2.identity().Contains("instance_invoke"))

        Dim p1 As invoker = Nothing
        assertion.is_true(invoker.of(p1).
                          with_type(Of stateful_instance)().
                          with_binding_flags(binding_flags.instance_public_method).
                          with_name("echo").
                          build(p1))
        assertion.is_true(p1.post_binding())
        assertion.equal(p1.identity(), p1.method_info().full_name())
        assertion.equal(p1.identity(), i1.identity())
        assertion.is_false(p1.identity().Contains("instance_invoke"))
    End Sub

    Private Sub New()
    End Sub
End Class
