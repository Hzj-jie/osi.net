
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class range_int_test
    <test>
    Private Shared Sub wrap_around_and_reset()
        Dim r As New range_int(10, 13)
        assertion.equal(r.increment(), 11)
        assertion.equal(r.increment(), 12)
        assertion.equal(r.increment(), 10)
        assertion.equal(r.increment(), 11)

        r.reset()
        assertion.equal(r.increment(), 11)

        r.reset()
        assertion.equal(r.decrement(), 12)
        assertion.equal(r.decrement(), 11)
        assertion.equal(r.decrement(), 10)
        assertion.equal(r.decrement(), 12)

        Dim single_val As New range_int(5, 6)
        assertion.equal(single_val.increment(), 5)
        assertion.equal(single_val.decrement(), 5)
        single_val.reset()
        assertion.equal(single_val.increment(), 5)
    End Sub

    <test>
    Private Shared Sub concurrent_increment_decrement_and_reset()
        Const min_v As Int32 = -5
        Const max_v As Int32 = 10
        Dim r As New range_int(min_v, max_v)
        Dim threads(5) As Thread
        For i As Int32 = 0 To threads.Length - 1
            Dim mode As Int32 = i Mod 3
            threads(i) = New Thread(Sub()
                                        For iter As Int32 = 0 To 10000
                                            If mode = 0 Then
                                                Dim v As Int32 = r.increment()
                                                assertion.more_or_equal(v, min_v)
                                                assertion.less(v, max_v)
                                            ElseIf mode = 1 Then
                                                Dim v As Int32 = r.decrement()
                                                assertion.more_or_equal(v, min_v)
                                                assertion.less(v, max_v)
                                            Else
                                                r.reset()
                                            End If
                                        Next
                                    End Sub)
            threads(i).Start()
        Next
        For i As Int32 = 0 To threads.Length - 1
            threads(i).Join()
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
