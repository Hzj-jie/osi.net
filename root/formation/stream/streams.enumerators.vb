
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants

Partial Public NotInheritable Class streams
    Public NotInheritable Class enumerators
        Public Shared Function map(Of T, R)(ByVal i As container_operator(Of T).enumerator,
                                            ByVal f As Func(Of T, R)) As container_operator(Of R).enumerator
            Return New mapper(Of T, R)(i, f)
        End Function

        Public Shared Function limit_count(Of T)(ByVal i As container_operator(Of T).enumerator,
                                                 ByVal c As UInt32) As container_operator(Of T).enumerator
            Return New limiter(Of T)(c, i)
        End Function

        Public Shared Function filter(Of T)(ByVal i As container_operator(Of T).enumerator,
                                            ByVal f As Func(Of T, Boolean)) As container_operator(Of T).enumerator
            Return New filterer(Of T)(i, f)
        End Function

        Public Shared Function concat(Of T)(ByVal ParamArray e() As container_operator(Of T).enumerator) _
                                           As container_operator(Of T).enumerator
            Return New concator(Of T)(e)
        End Function

        Public Shared Function from_array(Of T)(ByVal e() As T) As container_operator(Of T).enumerator
            Return New array_wrapper(Of T)(e)
        End Function

        Public Shared Function repeat(Of T)(ByVal e As T, ByVal count As UInt32) As container_operator(Of T).enumerator
            Return New repeater(Of T)(e, count)
        End Function

        Public Shared Function range(ByVal start As Int32,
                                     ByVal [end] As Int32) As container_operator(Of Int32).enumerator
            Return New ranger(start, [end])
        End Function

        Public Shared Function range(ByVal start As UInt32,
                                     ByVal [end] As UInt32) As container_operator(Of Int32).enumerator
            assert(start <= max_int32)
            assert([end] <= max_int32)
            Return New ranger(CInt(start), CInt([end]))
        End Function

        Public Shared Function range_closed(ByVal start As Int32,
                                            ByVal [end] As Int32) As container_operator(Of Int32).enumerator
            assert(start <= [end])
            Return New ranger(start, CLng([end]) + 1L)
        End Function

        Public Shared Function range_closed(ByVal start As UInt32,
                                            ByVal [end] As UInt32) As container_operator(Of Int32).enumerator
            assert(start <= max_int32)
            assert([end] <= max_int32)
            assert(start <= [end])
            Return New ranger(start, CLng([end]) + 1L)
        End Function

        Private Structure filterer(Of T)
            Implements container_operator(Of T).enumerator

            Private ReadOnly i As container_operator(Of T).enumerator
            Private ReadOnly f As Func(Of T, Boolean)
            Private positioned As Boolean
            Private cur As T

            Public Sub New(ByVal i As container_operator(Of T).enumerator, ByVal f As Func(Of T, Boolean))
                assert(Not i Is Nothing)
                assert(Not f Is Nothing)
                Me.i = i
                Me.f = f
                Me.positioned = False
                Me.cur = Nothing
            End Sub

            Private Sub ignore_filtered()
                If positioned Then
                    Return
                End If
                While Not i.end()
                    Dim c As T = i.current()
                    If f(c) Then
                        cur = c
                        Exit While
                    End If
                    i.next()
                End While
                positioned = True
            End Sub

            Public Sub [next]() Implements container_operator(Of T).enumerator.next
                ignore_filtered()
                i.next()
                cur = Nothing
                positioned = False
            End Sub

            Public Function current() As T Implements container_operator(Of T).enumerator.current
                ignore_filtered()
                assert(Not i.end())
                Return cur
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of T).enumerator.end
                ignore_filtered()
                Return i.end()
            End Function
        End Structure

        Private Structure mapper(Of T, R)
            Implements container_operator(Of R).enumerator

            Private ReadOnly i As container_operator(Of T).enumerator
            Private ReadOnly f As Func(Of T, R)
            Private evaluated As Boolean
            Private cur As R

            Public Sub New(ByVal i As container_operator(Of T).enumerator, ByVal f As Func(Of T, R))
                assert(Not GetType(R).generic_type_is(GetType(container_operator(Of ))))

                assert(Not i Is Nothing)
                assert(Not f Is Nothing)
                Me.i = i
                Me.f = f
                Me.evaluated = False
                Me.cur = Nothing
            End Sub

            Public Sub [next]() Implements container_operator(Of R).enumerator.next
                evaluated = False
                cur = Nothing
                i.next()
            End Sub

            Public Function current() As R Implements container_operator(Of R).enumerator.current
                If Not evaluated Then
                    cur = f(i.current())
                    evaluated = True
                End If
                Return cur
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of R).enumerator.end
                Return i.end()
            End Function
        End Structure

        Private Structure limiter(Of T)
            Implements container_operator(Of T).enumerator

            Private ReadOnly c As UInt32
            Private ReadOnly e As container_operator(Of T).enumerator
            Private v As UInt32

            Public Sub New(ByVal c As UInt32, ByVal e As container_operator(Of T).enumerator)
                assert(Not e Is Nothing)
                Me.c = c
                Me.e = e
                Me.v = uint32_0
            End Sub

            Public Sub [next]() Implements container_operator(Of T).enumerator.next
                assert(v < c)
                v += uint32_1
                e.next()
            End Sub

            Public Function current() As T Implements container_operator(Of T).enumerator.current
                Return e.current()
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of T).enumerator.end
                Return v = c OrElse e.end()
            End Function
        End Structure

        Private Structure concator(Of T)
            Implements container_operator(Of T).enumerator

            Private ReadOnly e() As container_operator(Of T).enumerator
            Private i As Int32

            Public Sub New(ByVal e() As container_operator(Of T).enumerator)
                Me.e = e
            End Sub

            Private Sub next_available()
                While i < array_size_i(e) AndAlso e(i).end()
                    i += 1
                End While
            End Sub

            Public Sub [next]() Implements container_operator(Of T).enumerator.next
                next_available()
                assert(i < array_size_i(e))
                e(i).next()
                next_available()
            End Sub

            Public Function current() As T Implements container_operator(Of T).enumerator.current
                next_available()
                assert(i < array_size_i(e))
                Return e(i).current()
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of T).enumerator.end
                next_available()
                Return i = array_size_i(e)
            End Function
        End Structure

        Private Structure array_wrapper(Of T)
            Implements container_operator(Of T).enumerator

            Private ReadOnly e() As T
            Private i As Int32

            Public Sub New(ByVal e() As T)
                Me.e = e
                Me.i = 0
            End Sub

            Public Sub [next]() Implements container_operator(Of T).enumerator.next
                i += 1
            End Sub

            Public Function current() As T Implements container_operator(Of T).enumerator.current
                Return e(i)
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of T).enumerator.end
                Return i >= array_size_i(e)
            End Function
        End Structure

        Private Structure repeater(Of T)
            Implements container_operator(Of T).enumerator

            Private ReadOnly e As T
            Private count As UInt32

            Public Sub New(ByVal e As T, ByVal count As UInt32)
                Me.e = e
                Me.count = count
            End Sub

            Public Sub [next]() Implements container_operator(Of T).enumerator.next
                If Not [end]() Then
                    count -= uint32_1
                End If
            End Sub

            Public Function current() As T Implements container_operator(Of T).enumerator.current
                assert(Not [end]())
                Return e
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of T).enumerator.end
                Return count = 0
            End Function
        End Structure

        Private Structure ranger
            Implements container_operator(Of Int32).enumerator

            Private ReadOnly e As Int64
            Private i As Int64

            Public Sub New(ByVal start As Int64, ByVal [end] As Int64)
                assert(start <= [end])
                assert(start >= min_int32 AndAlso [end] <= CLng(max_int32) + 1L)
                e = [end]
                i = start
            End Sub

            Public Sub [next]() Implements container_operator(Of Int32).enumerator.next
                i += 1
            End Sub

            Public Function current() As Int32 Implements container_operator(Of Int32).enumerator.current
                assert(Not [end]())
                Return CInt(i)
            End Function

            Public Function [end]() As Boolean Implements container_operator(Of Int32).enumerator.end
                Return i = e
            End Function
        End Structure

        Private Sub New()
        End Sub
    End Class
End Class
