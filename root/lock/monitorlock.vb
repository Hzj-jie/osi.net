
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants

Public Structure monitorlock
    Implements ilock

    Private obj As Object
    Private in_use As Int32

    Public Sub New(ByVal i As Object)
        assert(Not i Is Nothing)
        Me.obj = i
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Sub wait() Implements ilock.wait
        atomic.create_if_nothing(obj)
        Monitor.Enter(atomic.read(obj))
        Interlocked.Increment(in_use)
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Sub release() Implements ilock.release
#If DEBUG Then
        assert(Interlocked.Decrement(in_use) >= 0)
#Else
        Interlocked.Decrement(in_use)
#End If
        Monitor.Exit(atomic.read(obj))
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function can_thread_owned() As Boolean Implements ilock.can_thread_owned
        Return True
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function can_cross_thread() As Boolean Implements ilock.can_cross_thread
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function held() As Boolean Implements ilock.held
        Return atomic.read(in_use) > 0
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function held_in_thread() As Boolean Implements ilock.held_in_thread
        Dim o As Object = atomic.read(obj)
        If o Is Nothing Then
            Return False
        End If
#If NET8_0_OR_GREATER Then
        Return Monitor.IsEntered(o)
#Else
        If Not held() Then
            Return False
        End If
        If Not Monitor.TryEnter(o) Then
            Return False
        End If
        Dim rtn As Boolean = held()
        Monitor.Exit(o)
        Return rtn
#End If
    End Function
End Structure
