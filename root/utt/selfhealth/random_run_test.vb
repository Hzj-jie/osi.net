
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt.attributes

<test>
Public NotInheritable Class random_run_test
    <test>
    Private Shared Sub select_handles_ieee754_rounding_weights()
        Dim r1 As New random_run(Of Int32)()
        r1.insert_call(0.1, Function() 1)
        r1.insert_call(0.2, Function() 2)
        r1.insert_call(0.7, Function() 3)
        Dim c1(3) As Int32
        For i As Int32 = 0 To 9999
            Dim v As Int32 = r1.select()
            assertion.more_or_equal(v, 1)
            assertion.less_or_equal(v, 3)
            c1(v) += 1
        Next
        assertion.more(c1(1), 0)
        assertion.more(c1(2), 0)
        assertion.more(c1(3), 0)

        Dim r2 As New random_run(Of Int32)()
        For k As Int32 = 1 To 10
            Dim val As Int32 = k
            r2.insert_call(0.1, Function() val)
        Next
        Dim c2(10) As Int32
        For i As Int32 = 0 To 9999
            Dim v As Int32 = r2.select()
            assertion.more_or_equal(v, 1)
            assertion.less_or_equal(v, 10)
            c2(v) += 1
        Next
        For k As Int32 = 1 To 10
            assertion.more(c2(k), 0)
        Next
    End Sub

    <test>
    Private Shared Sub select_handles_sub_unit_weight_sum()
        Dim r1 As New random_run(Of Int32)()
        r1.insert_call(0.25, Function() 1)
        r1.insert_call(0.25, Function() 2)
        Dim c1(2) As Int32
        For i As Int32 = 0 To 1999
            Dim v As Int32 = r1.select()
            assertion.more_or_equal(v, 1)
            assertion.less_or_equal(v, 2)
            c1(v) += 1
        Next
        assertion.more(c1(1), 0)
        assertion.more(c1(2), 0)

        Dim r2 As New random_run(Of Int32)()
        r2.insert_call(0.001, Function() 1)
        r2.insert_call(0.001, Function() 2)
        Dim c2(2) As Int32
        For i As Int32 = 0 To 1999
            Dim v As Int32 = r2.select()
            assertion.more_or_equal(v, 1)
            assertion.less_or_equal(v, 2)
            c2(v) += 1
        Next
        assertion.more(c2(1), 0)
        assertion.more(c2(2), 0)
    End Sub

    Private Sub New()
    End Sub
End Class
