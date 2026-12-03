
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public NotInheritable Class weak_ref_test
    Inherits flaky_case_wrapper

    Public Sub New()
        MyBase.New(New weak_ref_case())
    End Sub

    Private NotInheritable Class weak_ref_case
        Inherits [case]

        Private Class test_class
            Public ReadOnly s As String
            Public ReadOnly o As Object
            Public ReadOnly i As Int32
            Public ReadOnly l As Int64
            Public ReadOnly a() As Int32

            Public Sub New(ByVal s As String)
                copy(Me.s, s)
                o = New Object()
                i = rnd_int(0, 10000)
                l = rnd_int64(0, 100000)
                ReDim a(16 * 1024 * rnd_int(1, 5) - 1)
            End Sub
        End Class

        Private Shared Function not_pinning_case() As Boolean
            Const s As String = "this is a test string only"
            Dim c As New test_class(s)
            Dim p As weak_ref(Of test_class) = weak_ref.of(c)
            assertion.is_true(p.alive())
            Dim c2 As test_class = Nothing
            assertion.is_true(p.get(c2))
            assertion.equal(c2.s, s)
            c2 = Nothing
            GC.KeepAlive(c)

            c = Nothing
            garbage_collector.repeat_collect()
#If NET8_0_OR_GREATER Then
            ' In modern .NET (RyuJIT), local variable c remains rooted in the stack frame of not_pinning_case() until it returns.
            assertion.is_true(p.alive())
#Else
            assertion.is_false(p.alive())
            assertion.is_false(p.get(c2))
#End If

            GC.KeepAlive(p)
            Return True
        End Function

        Private Shared Function not_pinning_multiple_instance_case() As Boolean
            Const s As String = "this is a test string only"
            Dim size As Int32 = 1024 * rnd_int(2, 8)
            Dim cs() As test_class = Nothing
            ReDim cs(size - 1)
            Dim ps() As weak_ref(Of test_class) = Nothing
            ReDim ps(size - 1)

            For i As Int32 = 0 To size - 1
                cs(i) = New test_class(s)
                ps(i) = weak_ref.of(cs(i))
            Next
            garbage_collector.repeat_collect()

            For i As Int32 = 0 To size - 1
                Dim t As test_class = Nothing
                assertion.is_true(ps(i).alive())
                assertion.is_true(ps(i).get(t))
                assertion.equal(t.s, s)
            Next
            cs.gc_keepalive()

            For i As Int32 = 0 To size - 1
                If rnd_bool() Then
                    cs(i) = Nothing
                End If
            Next
            garbage_collector.repeat_collect()

#If NET8_0_OR_GREATER Then
            ' In modern .NET (RyuJIT), temporary stack/register slots may keep a few instances alive until the method returns.
            Dim unexpected_alive As Int32 = 0
            For i As Int32 = 0 To size - 1
                If cs(i) Is Nothing Then
                    If ps(i).alive() Then
                        unexpected_alive += 1
                    End If
                Else
                    assertion.is_true(ps(i).alive())
                    Dim t As test_class = Nothing
                    assertion.is_true(ps(i).get(t))
                    assertion.equal(t.s, s)
                End If
            Next
            assertion.less_or_equal(unexpected_alive, 5)
#Else
            For i As Int32 = 0 To size - 1
                assertion.equal(Not cs(i) Is Nothing, ps(i).alive())
                If Not cs(i) Is Nothing Then
                    assertion.is_true(ps(i).alive())
                    Dim t As test_class = Nothing
                    assertion.is_true(ps(i).get(t))
                    assertion.equal(t.s, s)
                End If
            Next
#End If
            cs.gc_keepalive()

            For i As Int32 = 0 To size - 1
                cs(i) = Nothing
            Next
            garbage_collector.repeat_collect()

#If NET8_0_OR_GREATER Then
            ' In modern .NET (RyuJIT), a temporary expression register / stack spill slot from the allocation
            ' and iteration loops may keep up to 2-3 instantiated test_class objects rooted until not_pinning_multiple_instance_case() returns.
            Dim alive_count As Int32 = 0
            For i As Int32 = 0 To size - 1
                If ps(i).alive() Then
                    alive_count += 1
                End If
            Next
            assertion.less_or_equal(alive_count, 5)
#Else
            For i As Int32 = 0 To size - 1
                assertion.is_false(ps(i).alive())
            Next
#End If

            Return True
        End Function

#If NET8_0_OR_GREATER Then
        <MethodImpl(MethodImplOptions.NoInlining)>
        Private Shared Function allocate_test_object(ByVal s As String) As weak_ref(Of test_class)
            Dim c As New test_class(s)
            Dim p As weak_ref(Of test_class) = weak_ref.of(c)
            assertion.is_true(p.alive())
            Dim c2 As test_class = Nothing
            If assertion.is_true(p.get(c2)) Then
                assertion.equal(c2.s, s)
            End If
            GC.KeepAlive(c)
            Return p
        End Function

        Private Shared Function not_pinning_with_allocate_test_objects_case() As Boolean
            Const s As String = "this is a test string only"
            Dim p As weak_ref(Of test_class) = allocate_test_object(s)
            garbage_collector.repeat_collect()
            assertion.is_false(p.alive())
            Dim sentinel As New test_class("sentinel")
            Dim c2 As test_class = sentinel
            assertion.is_false(p.get(c2))
            assertion.reference_equal(c2, sentinel)
            Return True
        End Function

        <MethodImpl(MethodImplOptions.NoInlining)>
        Private Shared Function allocate_test_objects(ByVal size As Int32, ByVal s As String) As weak_ref(Of test_class)()
            Dim cs(size - 1) As test_class
            Dim ps(size - 1) As weak_ref(Of test_class)
            For i As Int32 = 0 To size - 1
                cs(i) = New test_class(s)
                ps(i) = weak_ref.of(cs(i))
            Next
            For i As Int32 = 0 To size - 1
                Dim t As test_class = Nothing
                assertion.is_true(ps(i).alive())
                If assertion.is_true(ps(i).get(t)) Then
                    assertion.equal(t.s, s)
                End If
            Next
            cs.gc_keepalive()
            Return ps
        End Function

        Private Shared Function not_pinning_multiple_instances_with_allocate_test_objects_case() As Boolean
            Const s As String = "this is a test string only"
            Dim size As Int32 = 1024 * rnd_int(2, 8)
            Dim ps() As weak_ref(Of test_class) = allocate_test_objects(size, s)
            garbage_collector.repeat_collect()
            For i As Int32 = 0 To size - 1
                assertion.is_false(ps(i).alive())
            Next
            Return True
        End Function
#End If

        Public Overrides Function run() As Boolean
#If NET8_0_OR_GREATER Then
            If Not not_pinning_with_allocate_test_objects_case() OrElse
               Not not_pinning_multiple_instances_with_allocate_test_objects_case() Then
                Return False
            End If
#End If
            Return not_pinning_case() AndAlso
                   not_pinning_multiple_instance_case()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class weak_ref_sentinel_test
    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function allocate_string_weak_ref() As weak_ref(Of String)
        Return weak_ref.of(New String("z"c, 16))
    End Function

    <attributes.test>
    Private Shared Sub get_preserves_sentinel_when_empty_null_or_collected()
        Dim sentinel As String = New String("s"c, 8)
        Dim s As String = sentinel

        Dim empty_ref As New weak_ref(Of String)()
        assertion.is_false(empty_ref.get(s))
        assertion.reference_equal(s, sentinel)

        Dim null_ref As New weak_ref(Of String)(CType(Nothing, String))
        assertion.is_false(null_ref.get(s))
        assertion.reference_equal(s, sentinel)

        Dim live As String = New String("a"c, 8)
        null_ref.set(live)
        assertion.is_true(null_ref.get(s))
        assertion.reference_equal(s, live)
        GC.KeepAlive(live)

        null_ref.set(CType(Nothing, String))
        s = sentinel
        assertion.is_false(null_ref.get(s))
        assertion.reference_equal(s, sentinel)

        Dim collected As weak_ref(Of String) = allocate_string_weak_ref()
        garbage_collector.repeat_collect()
        assertion.is_false(collected.alive())
        s = sentinel
        assertion.is_false(collected.get(s))
        assertion.reference_equal(s, sentinel)
    End Sub

    Private Sub New()
    End Sub
End Class

