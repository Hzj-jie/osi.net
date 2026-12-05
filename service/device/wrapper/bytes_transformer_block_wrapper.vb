
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.convertor
Imports osi.service.transmitter

Public Class bytes_transformer_block_wrapper
    Implements block

    Public ReadOnly block_dev As block
    Private ReadOnly st As bytes_transformer_collection
    Private ReadOnly rt As bytes_transformer_collection

    Public Sub New(ByVal impl As block)
        assert(Not impl Is Nothing)
        Me.block_dev = impl
        Me.st = New bytes_transformer_collection()
        Me.rt = New bytes_transformer_collection()
    End Sub

    Public Shared Function create(ByVal i As block,
                                  ByVal f As bytes_transformer,
                                  ByVal s As bytes_transformer,
                                  ByRef o As bytes_transformer_block_wrapper) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Dim r As bytes_transformer_block_wrapper = Nothing
        If Not direct_cast(Of bytes_transformer_block_wrapper)(i, r) Then
            r = New bytes_transformer_block_wrapper(i)
        End If
        assert(Not r Is Nothing)
        If Not r.chain(f, s) Then
            Return False
        End If
        o = r
        Return True
    End Function

    Public Sub clear()
        st.clear()
        rt.clear()
    End Sub

    Public Function empty() As Boolean
        If st.empty() Then
            Return assert(rt.empty())
        Else
            assert(Not rt.empty())
            Return False
        End If
    End Function

    Public Function size() As UInt32
        assert(st.size() = rt.size())
        Return st.size()
    End Function

    Public Function chain(ByVal f As bytes_transformer, ByVal s As bytes_transformer) As Boolean
        If f Is Nothing OrElse s Is Nothing Then
            Return False
        End If
        Return assert(st.chain(f)) AndAlso
               assert(rt.chain(s))
    End Function

    Public Function chain(ByVal v As pair(Of bytes_transformer, bytes_transformer)) As Boolean
        Return Not v Is Nothing AndAlso
               chain(v.first, v.second)
    End Function

    Public Function chain(ByVal ParamArray v() As pair(Of bytes_transformer, bytes_transformer)) As Boolean
        For i As Int32 = 0 To array_size_i(v) - 1
            If v(i) Is Nothing OrElse v(i).first Is Nothing OrElse v(i).second Is Nothing Then
                Return False
            End If
        Next
        For i As Int32 = 0 To array_size_i(v) - 1
            assert(chain(v(i)))
        Next
        Return True
    End Function

    'test only
    Public Function send_transformer() As bytes_transformer_collection
        Return st
    End Function

    'test only
    Public Function receive_transformer() As bytes_transformer_collection
        Return rt
    End Function

    Private NotInheritable Class wrapper_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Public Function send(ByVal buff() As Byte,
                         ByVal offset As UInt32,
                         ByVal count As UInt32) As event_comb Implements block.send
        Dim ec As event_comb = Nothing
        Return New wrapper_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If Not st.transform_forward(buff, offset, count) Then
                        Return False
                    Else
                        ec = block_dev.send(buff, offset, count)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block.receive
        Dim ec As event_comb = Nothing
        Dim raw As ref(Of Byte()) = Nothing
        Return New wrapper_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    raw = New ref(Of Byte())()
                    ec = block_dev.receive(raw)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If ec.end_result() Then
                        Dim o() As Byte = Nothing
                        Return rt.transform_backward(+raw, o) AndAlso
                               eva(result, o) AndAlso
                               goto_end()
                    Else
                        Return False
                    End If
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function sense(ByVal pending As ref(Of Boolean),
                          ByVal timeout_ms As Int64) As event_comb Implements block.sense
        Return block_dev.sense(pending, timeout_ms)
    End Function
End Class
