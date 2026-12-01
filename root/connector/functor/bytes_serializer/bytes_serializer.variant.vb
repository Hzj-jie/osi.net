
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.constants
Imports osi.root.delegates

Partial Public Class bytes_serializer(Of T)
    Public NotInheritable Class [variant]
        Public Shared Sub register(ByVal append_to As Func(Of T, MemoryStream, Boolean),
                                   ByVal write_to As Func(Of T, MemoryStream, Boolean),
                                   ByVal consume_from As _do_val_ref(Of MemoryStream, T, Boolean),
                                   ByVal read_from As _do_val_ref(Of MemoryStream, T, Boolean))
            default_functor.register.append_to(append_to)
            default_functor.register.write_to(write_to)
            default_functor.register.consume_from(consume_from)
            default_functor.register.read_from(read_from)
        End Sub

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class byte_size
        Public Shared Sub register(ByVal sizeof As Func(Of T, UInt32),
                                   ByVal write_to As Func(Of T, MemoryStream, Boolean),
                                   ByVal read_from As _do_val_val_ref(Of UInt32, MemoryStream, T, Boolean))
            assert(Not sizeof Is Nothing)
            assert(Not write_to Is Nothing)
            assert(Not read_from Is Nothing)
            [variant].register(Function(ByVal i As T, ByVal o As MemoryStream) As Boolean
                                   If Not bytes_serializer.append_to(sizeof(i), o) Then
                                       Return False
                                   End If
                                   Return write_to(i, o)
                               End Function,
                               write_to,
                               Function(ByVal i As MemoryStream, ByRef o As T) As Boolean
                                   Dim l As UInt32 = 0
                                   If Not bytes_serializer.consume_from(i, l) OrElse l > i.unread_length() Then
                                       Return False
                                   End If
                                   Return read_from(l, i, o)
                               End Function,
                               Function(ByVal i As MemoryStream, ByRef o As T) As Boolean
                                   Return read_from(i.unread_length(), i, o)
                               End Function)
        End Sub

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class container(Of ELEMENT)
        Private Shared Function write_to(ByVal i As T, ByVal o As MemoryStream) As Boolean
            assert(Not o Is Nothing)
            Dim it As container_operator(Of ELEMENT).enumerator = container_operator(Of T, ELEMENT).r.enumerate(i)
            If it Is Nothing Then
                Return True
            End If

            While Not it.end()
                If Not bytes_serializer.append_to(it.current(), o) Then
                    Return False
                End If
                it.next()
            End While

            Return True
        End Function

        Public Shared Sub register(ByVal op As container_operator(Of T, ELEMENT))
            [variant].register(Function(ByVal i As T, ByVal o As MemoryStream) As Boolean
                                   assert(Not o Is Nothing)
                                   Dim l As UInt32 = container_operator(Of T, ELEMENT).r.size(i)
                                   If Not bytes_serializer.append_to(l, o) Then
                                       Return False
                                   End If

                                   Return write_to(i, o)
                               End Function,
                               Function(ByVal i As T, ByVal o As MemoryStream) As Boolean
                                   Return write_to(i, o)
                               End Function,
                               Function(ByVal i As MemoryStream, ByRef o As T) As Boolean
                                   assert(Not i Is Nothing)
                                   Dim l As UInt32 = 0
                                   If Not bytes_serializer.consume_from(i, l) Then
                                       Return False
                                   End If
                                   Dim r As T = alloc(Of T)()
                                   While l > uint32_0
                                       Dim c As ELEMENT = Nothing
                                       If Not bytes_serializer.consume_from(i, c) Then
                                           Return False
                                       End If
                                       If Not container_operator.emplace(r, c) Then
                                           Return False
                                       End If
                                       l -= uint32_1
                                   End While
                                   o = r
                                   Return True
                               End Function,
                               Function(ByVal i As MemoryStream, ByRef o As T) As Boolean
                                   assert(Not i Is Nothing)
                                   Dim r As T = alloc(Of T)()
                                   While Not i.eos()
                                       Dim pos As Int64 = i.Position()
                                       Dim c As ELEMENT = Nothing
                                       If Not bytes_serializer.consume_from(i, c) OrElse i.Position() = pos Then
                                           Return False
                                       End If
                                       If Not container_operator.emplace(r, c) Then
                                           Return False
                                       End If
                                   End While
                                   o = r
                                   Return True
                               End Function)
        End Sub

        Public Shared Sub register()
            register(Nothing)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Class
