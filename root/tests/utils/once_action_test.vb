
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class once_action_test
    Private Const thread_count As UInt32 = 16
    Private Const repeat_size As UInt32 = 1000

    Private ReadOnly vs As vector(Of once_action)
    Private ReadOnly c As atomic_int
    Private ReadOnly run_hits As atomic_int

    Private Sub New()
        vs = New vector(Of once_action)()
        c = New atomic_int()
        run_hits = New atomic_int()
    End Sub

    <prepare>
    Private Sub clear()
        c.set(0)
        run_hits.set(0)
        vs.clear()
        For i As UInt32 = 0 To repeat_size - uint32_1
            vs.emplace_back(New once_action(Sub()
                                                c.increment()
                                            End Sub))
        Next
    End Sub

    <test>
    <multi_threading(thread_count)>
    <repeat(repeat_size)>
    Private Sub run()
        Dim i As UInt32 = rnd_uint(0, vs.size())
        If vs(i).run() Then
            run_hits.increment()
        End If
        assertion.is_true(Not vs(i))
        assertion.is_false(vs(i).has())
        assertion.is_false(vs(i).run())
    End Sub

    <finish>
    Private Sub verify()
        assertion.more(+c, 0)
        assertion.equal(+run_hits, +c)
        For i As UInt32 = 0 To vs.size() - uint32_1
            If vs(i).run() Then
                run_hits.increment()
            End If
        Next
        assertion.equal(CUInt(+c), vs.size())
        assertion.equal(CUInt(+run_hits), vs.size())
    End Sub
End Class

<test>
Public NotInheritable Class once_action_generic_test
    Private Const thread_count As UInt32 = 16
    Private Const repeat_size As UInt32 = 1000

    Private ReadOnly vs As vector(Of once_action(Of Int32))
    Private ReadOnly c As atomic_int
    Private ReadOnly run_hits As atomic_int

    Private Sub New()
        vs = New vector(Of once_action(Of Int32))()
        c = New atomic_int()
        run_hits = New atomic_int()
    End Sub

    <prepare>
    Private Sub clear()
        c.set(0)
        run_hits.set(0)
        vs.clear()
        For i As UInt32 = 0 To repeat_size - uint32_1
            vs.emplace_back(once_action.[New](Of Int32)(Sub(ByRef p As Int32)
                                                            c.increment()
                                                            p += 1
                                                        End Sub))
        Next
    End Sub

    <test>
    <multi_threading(thread_count)>
    <repeat(repeat_size)>
    Private Sub run()
        Dim i As UInt32 = rnd_uint(0, vs.size())
        Dim v As Int32 = 10
        If vs(i).run(v) Then
            run_hits.increment()
            assertion.equal(v, 11)
        Else
            assertion.equal(v, 10)
        End If
        assertion.is_true(Not vs(i))
        assertion.is_false(vs(i).has())
        assertion.is_false(vs(i).run(v))
    End Sub

    <finish>
    Private Sub verify()
        assertion.more(+c, 0)
        assertion.equal(+run_hits, +c)
        For i As UInt32 = 0 To vs.size() - uint32_1
            If vs(i).run() Then
                run_hits.increment()
            End If
        Next
        assertion.equal(CUInt(+c), vs.size())
        assertion.equal(CUInt(+run_hits), vs.size())
    End Sub
End Class

<test>
Public NotInheritable Class once_action_api_test
    <test>
    Private Shared Sub factory_and_generic_semantics()
        Dim null_a As once_action = Nothing
        assertion.is_false(CBool(null_a))
        assertion.is_true(Not null_a)

        Dim hits As Int32 = 0
        Dim a As once_action = once_action.[New](Sub()
                                                     hits += 1
                                                 End Sub)
        assertion.is_true(a.has())
        assertion.is_true(CBool(a))
        assertion.is_false(Not a)
        assertion.is_true(a.run())
        assertion.equal(hits, 1)
        assertion.is_false(a.has())
        assertion.is_false(CBool(a))
        assertion.is_true(Not a)
        assertion.is_false(a.run())
        assertion.equal(hits, 1)

        Dim null_g As once_action(Of String) = Nothing
        assertion.is_false(CBool(null_g))
        assertion.is_true(Not null_g)

        Dim g_hits As Int32 = 0
        Dim g As once_action(Of Int32) = once_action.[New](Of Int32)(Sub(ByRef p As Int32)
                                                                         g_hits += 1
                                                                         p *= 2
                                                                     End Sub)
        assertion.is_true(g.has())
        assertion.is_true(CBool(g))
        assertion.is_false(Not g)
        Dim arg As Int32 = 21
        assertion.is_true(g.run(arg))
        assertion.equal(arg, 42)
        assertion.equal(g_hits, 1)
        assertion.is_false(g.has())
        assertion.is_false(CBool(g))
        assertion.is_true(Not g)
        assertion.is_false(g.run(arg))
        assertion.equal(arg, 42)
        assertion.equal(g_hits, 1)

        Dim seen As String = "unset"
        Dim g_default As New once_action(Of String)(Sub(ByRef p As String)
                                                        seen = p
                                                    End Sub)
        assertion.is_true(g_default.has())
        assertion.is_true(g_default.run())
        assertion.is_null(seen)
        assertion.is_false(g_default.has())
        assertion.is_false(g_default.run())
    End Sub

    Private Sub New()
    End Sub
End Class
