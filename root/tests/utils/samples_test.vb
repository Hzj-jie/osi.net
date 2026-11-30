
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class samples_test
    <test>
    Private Shared Sub next_starts_at_first_element_and_wraps()
        Dim s As New samples(Of Int32)(vector.of(10, 20, 30))
        assertion.equal(s.next(), 10)
        assertion.equal(s.next(), 20)
        assertion.equal(s.next(), 30)
        assertion.equal(s.next(), 10)
        assertion.equal(s.next(), 20)
        assertion.equal(s.next(), 30)
    End Sub

    <test>
    Private Shared Sub reset_restarts_at_first_element()
        Dim s As New samples(Of Int32)(vector.of(10, 20, 30))
        assertion.equal(s.next(), 10)
        s.reset()
        assertion.equal(s.next(), 10)
        assertion.equal(s.next(), 20)
        s.reset()
        assertion.equal(s.next(), 10)
    End Sub

    <test>
    Private Shared Sub single_element_repeats()
        Dim s As New samples(Of String)(vector.of("only"))
        assertion.equal(s.next(), "only")
        assertion.equal(s.next(), "only")
        s.reset()
        assertion.equal(s.next(), "only")
    End Sub

    <test>
    Private Shared Sub factory_and_map_preserve_order()
        Dim cur As Int32 = 0
        Dim s As samples(Of Int32) = samples.of(Function() As Int32
                                                    cur += 1
                                                    Return cur
                                                End Function,
                                                4)
        Dim mapped As samples(Of Int32) = s.map(Function(ByVal x As Int32) As Int32
                                                    Return x * 10
                                                End Function)
        assertion.equal(s.next(), 1)
        assertion.equal(s.next(), 2)
        assertion.equal(s.next(), 3)
        assertion.equal(s.next(), 4)
        assertion.equal(s.next(), 1)

        assertion.equal(mapped.next(), 10)
        assertion.equal(mapped.next(), 20)
        assertion.equal(mapped.next(), 30)
        assertion.equal(mapped.next(), 40)
        assertion.equal(mapped.next(), 10)
    End Sub

    Private Sub New()
    End Sub
End Class
