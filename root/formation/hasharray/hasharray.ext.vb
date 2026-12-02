
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.template

Public Module _hasharray_ext
    Private Function insert(Of T, UNIQUE As _boolean) _
                           (ByVal this As hasharray(Of T, UNIQUE),
                            ByVal that As hasharray(Of T, UNIQUE),
                            ByVal f As Func(Of T, tuple(Of hasharray(Of T, UNIQUE).iterator, Boolean))) As Boolean
        assert(Not f Is Nothing)
        assert(Not this Is Nothing)
        assert(Not that Is Nothing)
        If object_compare(this, that) = 0 Then
            If this.empty() OrElse +(alloc(Of UNIQUE)()) Then
                Return True
            End If
            Dim snap As New vector(Of T)()
            Dim sit As hasharray(Of T, UNIQUE).iterator = that.begin()
            While sit <> that.end()
                snap.emplace_back(+sit)
                sit += 1
            End While
            For i As UInt32 = 0 To snap.size() - uint32_1
                assert(f(snap(i)).first <> this.end())
            Next
            Return True
        End If
        Dim it As hasharray(Of T, UNIQUE).iterator = that.begin()
        While it <> that.end()
            assert(f(+it).first <> this.end())
            it += 1
        End While
        Return True
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function insert(Of T, UNIQUE As _boolean)(ByVal this As hasharray(Of T, UNIQUE),
                                                                   ByVal that As hasharray(Of T, UNIQUE)) As Boolean
        If this Is Nothing OrElse that Is Nothing Then
            Return False
        End If
        Return insert(this, that, AddressOf this.insert)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function emplace(Of T, UNIQUE As _boolean)(ByVal this As hasharray(Of T, UNIQUE),
                                                                    ByVal that As hasharray(Of T, UNIQUE)) As Boolean
        If this Is Nothing OrElse that Is Nothing Then
            Return False
        End If
        Return insert(this, that, AddressOf this.emplace)
    End Function
End Module
