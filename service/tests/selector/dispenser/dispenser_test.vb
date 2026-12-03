
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.selector

Partial Public NotInheritable Class dispenser_test
    Inherits [case]

    Public Overrides Function reserved_processors() As Int16
        Return 2
    End Function

    Public Overrides Function run() As Boolean
        Const accepter_count As Int32 = 10
        Const data_size As Int32 = 1000
        Dim q As New qless2(Of pair(Of Int32, Int32))()
        Dim d As New dispenser(Of Int32, Int32)(New receiver(q))
        Dim accepters() As accepter = Nothing
        ReDim accepters(accepter_count - 1)
        For i As Int32 = 0 To accepter_count - 1
            accepters(i) = New accepter(i)
            assertion.is_true(d.attach(accepters(i)))
        Next

        For i As Int32 = 0 To data_size - 1
            For j As Int32 = 0 To accepter_count
                q.emplace(pair.emplace_of(i, j))
            Next
        Next

        Dim timeout_ms As UInt32 = CUInt(seconds_to_milliseconds(If(os.is_nix, 30, 10)))
        For i As Int32 = 0 To accepter_count - 1
            Dim j As Int32 = i
            If Not assertion.happening_in(Function() accepters(j).q.size() = data_size,
                                          timeout_ms) Then
                Return False
            End If
        Next

        For i As Int32 = 0 To accepter_count - 1
            For j As Int32 = 0 To data_size - 1
                Dim k As Int32 = 0
                assertion.is_true(accepters(i).q.pop(k))
                assertion.equal(k, j)
            Next
        Next

        For i As Int32 = 0 To accepter_count - 1
            assertion.is_true(d.detach(accepters(i)))
        Next

        assertion.is_true(d.expired())
        assertion.is_true(d.wait_for_stop(constants.default_sense_timeout_ms))
        assertion.is_true(d.stopped())
        Return detach_and_attach_inside_received_do_not_deadlock()
    End Function

    Private Shared Function detach_and_attach_inside_received_do_not_deadlock() As Boolean
        Dim q As New qless2(Of pair(Of Int32, Int32))()
        Dim d As New dispenser(Of Int32, Int32)(New receiver(q))
        Dim first As New accepter(7)
        Dim second As New accepter(8)
        Dim attached_second As Boolean = False
        Dim detached_first As Boolean = False
        Dim detached_second As Boolean = False
        Dim done As New signal_event()
        AddHandler first.received,
            Sub(ByVal data As Int32, ByVal remote As Int32)
                attached_second = d.attach(second)
                detached_first = d.detach(first)
            End Sub
        AddHandler second.received,
            Sub(ByVal data As Int32, ByVal remote As Int32)
                detached_second = d.detach(second)
                done.mark()
            End Sub

        assertion.is_true(d.attach(first))
        q.emplace(pair.emplace_of(42, 7))
        q.emplace(pair.emplace_of(99, 8))

        Dim timeout_ms As UInt32 = CUInt(seconds_to_milliseconds(If(os.is_nix, 30, 10)))
        If Not assertion.happening_in(Function() done.marked(), timeout_ms) Then
            Return False
        End If
        assertion.is_true(attached_second)
        assertion.is_true(detached_first)
        assertion.is_true(detached_second)

        Dim v As Int32 = 0
        assertion.is_true(first.q.pop(v))
        assertion.equal(v, 42)
        assertion.is_true(first.q.empty())
        assertion.is_true(second.q.pop(v))
        assertion.equal(v, 99)
        assertion.is_true(second.q.empty())

        assertion.is_false(d.detach(first))
        assertion.is_false(d.detach(second))
        assertion.is_true(d.expired())
        assertion.is_true(d.wait_for_stop(constants.default_sense_timeout_ms))
        assertion.is_true(d.stopped())
        Return True
    End Function

    Public Overrides Function finish() As Boolean
        ' Ensure event_combs are correctly finished.
        sleep(constants.default_sense_timeout_ms)
        Return MyBase.finish()
    End Function
End Class

<attributes.test>
Public NotInheritable Class dispenser_multiple_accepter_test
    Private NotInheritable Class non_comparable_id
        Implements IEquatable(Of non_comparable_id)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As non_comparable_id) As Boolean Implements IEquatable(Of non_comparable_id).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, non_comparable_id))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return v
        End Function
    End Class

    <attributes.test>
    Private Shared Sub matches_non_comparable_id_type()
        Dim acc As New dispenser(Of Int32, non_comparable_id).multiple_accepter(
            const_array.elements(New non_comparable_id(1), New non_comparable_id(2)))
        assertion.is_true(acc.accept(New non_comparable_id(1)))
        assertion.is_true(acc.accept(New non_comparable_id(2)))
        assertion.is_false(acc.accept(New non_comparable_id(3)))
        assertion.is_false(acc.accept(Nothing))

        Dim first As non_comparable_id = Nothing
        assertion.is_true(acc.first_source(first))
        assertion.is_true(first.Equals(New non_comparable_id(1)))

        For Each wildcard As const_array(Of non_comparable_id) In {Nothing, const_array.elements(Of non_comparable_id)()}
            Dim w As New dispenser(Of Int32, non_comparable_id).multiple_accepter(wildcard)
            assertion.is_true(w.accept(New non_comparable_id(99)))
            assertion.is_true(w.accept(Nothing))
            assertion.is_false(w.first_source(first))
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
