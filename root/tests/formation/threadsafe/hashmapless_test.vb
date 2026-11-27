
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class hashmapless_test
    <test>
    Private Shared Sub insert_factory_skips_existing_key()
        Dim m As New hashmapless(Of Int32, String)(15)
        Dim calls As Int32 = 0
        Dim r1 As pair(Of String, Boolean) = m.insert(42, Function() As String
                                                              calls += 1
                                                              Return "first"
                                                          End Function)
        assertion.is_true(r1.second)
        assertion.equal(r1.first, "first")
        assertion.equal(calls, 1)

        Dim r2 As pair(Of String, Boolean) = m.insert(42, Function() As String
                                                              calls += 1
                                                              Return "second"
                                                          End Function)
        assertion.is_false(r2.second)
        assertion.equal(r2.first, "first")
        assertion.equal(calls, 1)
    End Sub

    <test>
    Private Shared Sub concurrent_bidirectional_insert_and_clear()
        Dim a As New hashmapless(Of Int32, Int32)(7)
        Dim b As New hashmapless(Of Int32, Int32)(7)
        Dim c As New hashmapless(Of Int32, Int32)(11)
        For i As Int32 = 0 To 63
            a.emplace(i, i)
            b.emplace(i + 100, i + 100)
            c.emplace(i + 200, i + 200)
        Next
        assertion.is_true(a.insert(a))

        Dim t1 As New Thread(Sub()
                                 For i As Int32 = 0 To 200
                                     assertion.is_true(a.insert(b))
                                     assertion.is_true(a.insert(c))
                                 Next
                             End Sub)
        Dim t2 As New Thread(Sub()
                                 For i As Int32 = 0 To 200
                                     assertion.is_true(b.insert(a))
                                     assertion.is_true(c.insert(a))
                                 Next
                             End Sub)
        t1.Start()
        t2.Start()
        assertion.is_true(t1.Join(10000))
        assertion.is_true(t2.Join(10000))

        Dim v As Int32 = 0
        assertion.is_true(a.get(100, v))
        assertion.equal(v, 100)
        assertion.is_true(a.get(200, v))
        assertion.equal(v, 200)
        a.clear()
        assertion.is_true(a.empty())
    End Sub
End Class
