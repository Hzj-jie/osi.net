
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.constants
Imports lock_t = osi.root.lock.slimlock.monitorlock

Public NotInheritable Class collectionless(Of T)
    Private ReadOnly f As New free_list(Of T)()
    Private l As lock_t

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Sub clear()
        l.wait()
        Try
            f.clear()
        Finally
            l.release()
        End Try
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function free_pool_size() As UInt32
        l.wait()
        Try
            Return f.free_pool_size()
        Finally
            l.release()
        End Try
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function pool_size() As UInt32
        l.wait()
        Try
            Return f.pool_size()
        Finally
            l.release()
        End Try
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function emplace(ByVal v As T) As UInt32
        l.wait()
        Try
            Return f.emplace(v)
        Finally
            l.release()
        End Try
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function push(ByVal v As T) As UInt32
        l.wait()
        Try
            Return f.push(v)
        Finally
            l.release()
        End Try
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Sub [erase](ByVal p As UInt32)
        l.wait()
        Try
            f.erase(p)
        Finally
            l.release()
        End Try
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function size() As UInt32
        l.wait()
        Try
            Return f.size()
        Finally
            l.release()
        End Try
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function empty() As Boolean
        l.wait()
        Try
            Return f.empty()
        Finally
            l.release()
        End Try
    End Function

    Default Public ReadOnly Property at(ByVal p As UInt32) As T
        <MethodImpl(method_impl_options.aggressive_inlining)>
        Get
            l.wait()
            Try
                Return f(p)
            Finally
                l.release()
            End Try
        End Get
    End Property

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function has(ByVal p As UInt32) As Boolean
        l.wait()
        Try
            Return f.has(p)
        Finally
            l.release()
        End Try
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function [optional](ByVal p As UInt32) As [optional](Of T)
        l.wait()
        Try
            Return f.optional(p)
        Finally
            l.release()
        End Try
    End Function
End Class
