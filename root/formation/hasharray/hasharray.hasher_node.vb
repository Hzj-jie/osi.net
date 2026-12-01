
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.template

Partial Public Class hasharray(Of T,
                                  _UNIQUE As _boolean,
                                  _HASHER As _to_uint32(Of T),
                                  _EQUALER As _equaler(Of T))
    Public NotInheritable Class hasher_node
        Inherits hasher_node(Of T, _HASHER, _EQUALER, unimplemented_comparer(Of T))
        Implements ICloneable, ICloneable(Of hasher_node)

        <MethodImpl(method_impl_options.aggressive_inlining)>
        Private Sub New(ByVal v As T, ByVal hash_value As UInt32)
            MyBase.New(v, hash_value)
        End Sub

        <MethodImpl(method_impl_options.aggressive_inlining)>
        Public Sub New(ByVal v As T)
            MyBase.New(v)
        End Sub

        <MethodImpl(method_impl_options.aggressive_inlining)>
        Public Shadows Function Clone() As Object Implements ICloneable.Clone
            Return CloneT()
        End Function

        <MethodImpl(method_impl_options.aggressive_inlining)>
        Public Shadows Function CloneT() As hasher_node Implements ICloneable(Of hasher_node).Clone
            Return New hasher_node(copy_no_error([get]()), raw_hash_value())
        End Function
    End Class
End Class
