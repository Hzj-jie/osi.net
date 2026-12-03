
Imports System.Reflection
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

Public Class weak_ref_ref_test
    Inherits [case]

    Public Overrides Function prepare() As Boolean
        If MyBase.prepare() Then
            cd_object(Of weak_ref_ref_test).reset()
            Return True
        Else
            Return False
        End If
    End Function

    Private Shared Function wont_pin_objects() As Boolean
        Dim p As weak_ref_ref(Of cd_object(Of weak_ref_ref_test)) = weak_ref_ref.of(New cd_object(Of weak_ref_ref_test)())
        For i As Int32 = 0 To 1000
            p.set(New cd_object(Of weak_ref_ref_test)())
            garbage_collector.repeat_collect()
        Next
        assertion.more(cd_object(Of weak_ref_ref_test).destructed(), uint32_0)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return wont_pin_objects()
    End Function
End Class

<test>
Public NotInheritable Class weak_ref_ref_null_test
    ' weak_ref_ref(Of T).set(T) stores an unrooted ref(Of T) wrapper in WeakReference, so pin the
    ' wrapper locally across assertions to avoid racing with concurrent GC (e.g. weak_ref_ref_test).
    Private Shared Function set_and_pin(Of T)(ByVal create_or_set As Func(Of weak_ref_ref(Of T)),
                                              ByRef w As weak_ref_ref(Of T)) As Object
        Dim field As FieldInfo = GetType(weak_ref_ref(Of T)).GetField(
            "p", BindingFlags.NonPublic Or BindingFlags.Instance)
        assert(Not field Is Nothing)
        For i As Int32 = 0 To 63
            w = create_or_set()
            Dim wr As WeakReference = DirectCast(field.GetValue(w), WeakReference)
            If Not wr Is Nothing Then
                Dim target As Object = wr.Target()
                If Not target Is Nothing Then
                    Return target
                End If
            End If
        Next
        Return Nothing
    End Function

    <test>
    Private Shared Sub null_reference_is_empty_and_not_alive()
        Dim w As New weak_ref_ref(Of String)(CType(Nothing, String))
        Dim s As String = Nothing
        assertion.is_true(w.empty())
        assertion.is_false(w.alive())
        assertion.is_false(w.get(s))

        Dim pinned_str As Object = set_and_pin(Function() As weak_ref_ref(Of String)
                                                   w.set("hello")
                                                   Return w
                                               End Function,
                                               w)
        If assertion.is_not_null(pinned_str) Then
            assertion.is_false(w.empty())
            assertion.is_true(w.alive())
            assertion.is_true(w.get(s))
            assertion.equal(s, "hello")
            GC.KeepAlive(pinned_str)
        End If

        w.set(CType(Nothing, String))
        s = Nothing
        assertion.is_true(w.empty())
        assertion.is_false(w.alive())
        assertion.is_false(w.get(s))

        Dim wi As weak_ref_ref(Of Int32) = Nothing
        Dim v As Int32 = -1
        Dim pinned_zero As Object = set_and_pin(Function() New weak_ref_ref(Of Int32)(0), wi)
        If assertion.is_not_null(pinned_zero) Then
            assertion.is_false(wi.empty())
            assertion.is_true(wi.alive())
            assertion.is_true(wi.get(v))
            assertion.equal(v, 0)
            GC.KeepAlive(pinned_zero)
        End If

        Dim pinned_val As Object = set_and_pin(Function() As weak_ref_ref(Of Int32)
                                                   wi.set(42)
                                                   Return wi
                                               End Function,
                                               wi)
        If assertion.is_not_null(pinned_val) Then
            assertion.is_true(wi.get(v))
            assertion.equal(v, 42)
            GC.KeepAlive(pinned_val)
        End If
    End Sub

    <test>
    Private Shared Sub get_preserves_sentinel_when_empty_or_null()
        Dim sentinel As String = New String("s"c, 8)
        Dim s As String = sentinel

        Dim empty_w As New weak_ref_ref(Of String)()
        assertion.is_false(empty_w.get(s))
        assertion.reference_equal(s, sentinel)

        Dim w As New weak_ref_ref(Of String)(CType(Nothing, String))
        assertion.is_false(w.get(s))
        assertion.reference_equal(s, sentinel)

        Dim pinned As Object = set_and_pin(Function() As weak_ref_ref(Of String)
                                               w.set("alive")
                                               Return w
                                           End Function,
                                           w)
        If assertion.is_not_null(pinned) Then
            assertion.is_true(w.get(s))
            assertion.equal(s, "alive")
            GC.KeepAlive(pinned)
        End If

        w.set(CType(Nothing, String))
        s = sentinel
        assertion.is_false(w.get(s))
        assertion.reference_equal(s, sentinel)
    End Sub

    Private Sub New()
    End Sub
End Class
