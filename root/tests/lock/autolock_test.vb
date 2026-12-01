
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.delegates
Imports osi.root.lock
Imports osi.root.utt

Public NotInheritable Class autolock_test
    Inherits chained_case_wrapper

    Private Shared ReadOnly size As Int64
    Private Shared ReadOnly thread_count As Int32

    Shared Sub New()
        size = 524288 * If(isdebugbuild(), 1, 8)
        thread_count = 4 * If(isdebugbuild(), 1, 4)
    End Sub

    Public Sub New()
        MyBase.New(r(New autolock_case(Of ref(Of slimlock.simplelock))(
                             AddressOf make_autolock(Of slimlock.simplelock))),
                   r(New autolock_case(Of ref(Of monitorlock))(
                             AddressOf make_autolock(Of monitorlock))),
                   r(New autolock_case(Of ref(Of slimlock.monitorlock))(
                             AddressOf make_autolock(Of slimlock.monitorlock))),
                   multithreading(repeat(New autolock_case(Of ref(Of slimlock.eventlock))(
                                                 AddressOf make_autolock(Of slimlock.eventlock)), 1024), 4))
    End Sub

    Private Shared Function r(ByVal i As [case]) As [case]
        Return multithreading(repeat(i, size), thread_count)
    End Function

    Private NotInheritable Class autolock_case(Of T)
        Inherits [case]

        Private ReadOnly run_times As atomic_int
        Private ReadOnly make_autolock As _do(Of T, IDisposable)
        Private i As Int32
        Private l As T

        Public Sub New(ByVal ma As _do(Of T, IDisposable))
            assert(Not ma Is Nothing)
            Me.make_autolock = ma
            run_times = New atomic_int()
            If GetType(T).IsClass() Then
                l = alloc(Of T)()
            End If
        End Sub

        Public Overrides Function run() As Boolean
            run_times.increment()
            Using make_autolock(l)
                i += 1
            End Using
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            raise_error("finished islimlock_test case ",
                        Me.GetType().Name(),
                        ", run_times ",
                        +run_times,
                        ", trigger_times ",
                        i)
            assertion.equal(i, +run_times)
            Return MyBase.finish()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class autolock_idempotent_dispose_test
    Private NotInheritable Class counting_lock
        Implements slimlock.islimlock

        Public waits As Int32
        Public releases As Int32

        Public Sub wait() Implements slimlock.islimlock.wait
            waits += 1
        End Sub

        Public Sub release() Implements slimlock.islimlock.release
            releases += 1
        End Sub

        Public Function can_thread_owned() As Boolean Implements slimlock.islimlock.can_thread_owned
            Return True
        End Function

        Public Function can_cross_thread() As Boolean Implements slimlock.islimlock.can_cross_thread
            Return True
        End Function
    End Class

    <attributes.test>
    Private Shared Sub double_dispose_releases_once()
        Dim cl As New counting_lock()
        Dim d1 As IDisposable = make_autolock(cl)
        assertion.equal(cl.waits, 1)
        assertion.equal(cl.releases, 0)
        d1.Dispose()
        d1.Dispose()
        assertion.equal(cl.releases, 1)

        Dim sl As New ref(Of lock(Of slimlock.spinlock))()
        Dim d2 As IDisposable = make_autolock(sl)
        d2.Dispose()
        Dim d3 As IDisposable = make_autolock(sl)
        ' A second Dispose on the already-disposed d2 must not release d3's lock.
        d2.Dispose()
        assertion.is_true(sl.p.held())
        d3.Dispose()
        assertion.is_false(sl.p.held())
    End Sub

    Private Sub New()
    End Sub
End Class
