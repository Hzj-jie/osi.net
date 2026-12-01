
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

Public Class rnd_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New rnd_test_case(), If(isreleasebuild(), 2000000, 100000))
    End Sub

    Private Class rnd_test_case
        Inherits [case]

        Private Shared Function rnd_case() As Boolean
            Const i As Double = 10
            Const j As Double = 1000
            assertion.is_int(rnd(i, j, True))
            'there is a chance to return an integer, 
            'but seems totally impossible to return two integers
            assertion.is_not_int(rnd(i, j, False) + rnd(-j, -i, False))
            assertion.less(rnd(i, j, True), j)
            assertion.more_or_equal(rnd(i, j, True), i)
            assertion.less(rnd(i, j, False), j)
            assertion.more_or_equal(rnd(i, j, False), i)
            Return True
        End Function

        Private Shared Function rnd_int_case() As Boolean
            Const i As Int32 = 10
            Const j As Int32 = 1000
            assertion.less(rnd_int(i, j), j)
            assertion.more_or_equal(rnd_int(i, j), i)
            Return True
        End Function

        Private Shared Function rnd_uint_case() As Boolean
            Const i As UInt32 = 10
            Const j As UInt32 = 1000
            assertion.less(rnd_uint(i, j), j)
            assertion.more_or_equal(rnd_uint(i, j), i)
            Return True
        End Function

        Private Shared Function rnd_double_case() As Boolean
            Const i As Double = 10
            Const j As Double = 1000
            assertion.less(rnd_double(i, j), j)
            assertion.more_or_equal(rnd_double(i, j), i)
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Return rnd_case() AndAlso
                   rnd_int_case() AndAlso
                   rnd_uint_case() AndAlso
                   rnd_double_case()
        End Function
    End Class
End Class

<test>
Public NotInheritable Class rnd_ops_test
    <test>
    Private Shared Sub rnd_bool_trues_uses_caller_random()
        Dim r1 As New System.Random(123456)
        Dim r2 As New System.Random(123456)
        Dim true_count As Int32 = 0
        Dim false_count As Int32 = 0
        For i As Int32 = 0 To 255
            Dim times As Int32 = (i Mod 4) + 1
            Dim a As Boolean = rnd_bool_trues(r1, times)
            ' Perturb thread-local Random state between calls.
            rnd_bool()
            rnd_bool()
            Dim b As Boolean = rnd_bool_trues(r2, times)
            assertion.equal(a, b)
            If a Then
                true_count += 1
            Else
                false_count += 1
            End If
        Next
        assertion.more(true_count, 0)
        assertion.more(false_count, 0)
        assertion.equal(r1.Next(), r2.Next())
        assertion.is_true(rnd_bool_trues(r1, 0))
        assertion.equal(r1.Next(), r2.Next())
    End Sub

    Private Sub New()
    End Sub
End Class
