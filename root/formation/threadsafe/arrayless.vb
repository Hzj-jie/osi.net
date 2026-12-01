
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.lock
Imports lock_t = osi.root.lock.slimlock.monitorlock

Public NotInheritable Class arrayless
    Public Shared Function [New](Of T)(ByVal n As Func(Of UInt32, T), ByVal size As UInt32) As arrayless(Of T)
        Return New arrayless(Of T)(n, size)
    End Function

    Public Shared Function [New](Of T)(ByVal n As Func(Of T), ByVal size As UInt32) As arrayless(Of T)
        Return New arrayless(Of T)(n, size)
    End Function

    Private Sub New()
    End Sub
End Class

Public Class arrayless(Of T)
    Private Structure slot
        Public d As Int32
        Public l As lock_t
        Public v As T
    End Structure

    Private ReadOnly c As Func(Of UInt32, T)
    Private ReadOnly a() As slot

    Private Shared Function remove_parameter(ByVal i As Func(Of T)) As Func(Of UInt32, T)
        If i Is Nothing Then
            Return Nothing
        Else
            Return Function(ByVal id As UInt32) As T
                       Return i()
                   End Function
        End If
    End Function

    Public Sub New(ByVal [New] As Func(Of UInt32, T), ByVal size As UInt32)
        If [New] Is Nothing Then
            Me.c = remove_parameter(AddressOf alloc(Of T))
        Else
            Me.c = [New]
        End If
        ReDim Me.a(CInt(size) - 1)
    End Sub

    Public Sub New(ByVal [New] As Func(Of T), ByVal size As UInt32)
        Me.New(remove_parameter([New]), size)
    End Sub

    Public Sub New(ByVal size As UInt32)
        Me.New([default](Of Func(Of UInt32, T)).null, size)
    End Sub

    Public Sub clear()
        For i As Int32 = 0 To CInt(size()) - 1
            a(i).l.wait()
            atomic.eva(a(i).d, 0)
            a(i).v = Nothing
            a(i).l.release()
        Next
    End Sub

    Public Function size() As UInt32
        Return array_size(a)
    End Function

    Public Function created_count() As UInt32
        Dim r As UInt32 = 0
        For i As Int32 = 0 To CInt(size()) - 1
            If atomic.read(a(i).d) <> 0 Then
                r += uint32_1
            End If
        Next
        Return r
    End Function

    ' Create a new instance in an empty slot by using @c, and set the new @id and @o. If there is no empty slot, this
    ' function returns false.
    Public Function [next](ByVal c As Func(Of UInt32, T), ByRef id As UInt32, ByRef o As T) As Boolean
        For i As Int32 = 0 To CInt(size()) - 1
            If atomic.read(a(i).d) = 0 Then
                Dim found As Boolean = False
                a(i).l.wait()
                If atomic.read(a(i).d) = 0 Then
                    assert(Not c Is Nothing)
                    Dim v As T = nothrow(c, CUInt(i))
                    ' We expect the [New] function returns a valid instance, otherwise it means the allocation failed.
                    ' Note, if T is a value type, 'Not v Is Nothing' always returns true. Refer to nothing_test.
                    If Not v Is Nothing Then
                        a(i).v = v
                        atomic.eva(a(i).d, 1)
                        id = CUInt(i)
                        o = v
                        found = True
                    End If
                End If
                a(i).l.release()
                If found Then
                    Return True
                End If
            End If
        Next
        Return False
    End Function

    Public Function [next](ByVal c As Func(Of T), ByRef id As UInt32, ByRef o As T) As Boolean
        Return [next](remove_parameter(c), id, o)
    End Function

    Public Function [next](ByVal c As Func(Of UInt32, T), ByRef id As UInt32) As T
        Dim o As T = Nothing
        assert([next](c, id, o))
        Return o
    End Function

    Public Function [next](ByVal c As Func(Of T), ByRef id As UInt32) As T
        Return [next](remove_parameter(c), id)
    End Function

    Public Function [next](ByRef id As UInt32, ByRef o As T) As Boolean
        Return [next](c, id, o)
    End Function

    Public Function [next](ByRef id As UInt32) As T
        Dim o As T = Nothing
        assert([next](id, o))
        Return o
    End Function

    ' Create or return the data at @id to @o. If the slot is empty, use @c to create a new instance of @T. If @id is not
    ' in the range [0, #size()), this function returns false.
    Public Function [New](ByVal id As UInt32, ByVal c As Func(Of UInt32, T), ByRef o As T) As Boolean
        If id < size() Then
            Dim idx As Int32 = CInt(id)
            a(idx).l.wait()
            If atomic.read(a(idx).d) = 0 Then
                assert(Not c Is Nothing)
                Dim v As T = nothrow(c, id)
                ' We expect the [New] function returns a valid instance, otherwise it means the allocation failed.
                ' Note, if T is a value type, 'v Is Nothing' always returns false. Refer to nothing_test.
                If v Is Nothing Then
                    a(idx).l.release()
                    Return False
                End If
                a(idx).v = v
                atomic.eva(a(idx).d, 1)
            End If
            o = a(idx).v
            a(idx).l.release()
            Return True
        Else
            Return False
        End If
    End Function

    Public Function [New](ByVal id As UInt32, ByVal c As Func(Of T), ByRef o As T) As Boolean
        Return [New](id, remove_parameter(c), o)
    End Function

    Public Function [New](ByVal id As UInt32, ByVal c As Func(Of UInt32, T)) As T
        Dim o As T = Nothing
        assert([New](id, c, o))
        Return o
    End Function

    Public Function [New](ByVal id As UInt32, ByVal c As Func(Of T)) As T
        Return [New](id, remove_parameter(c))
    End Function

    Public Function [New](ByVal id As UInt32, ByRef o As T) As Boolean
        Return [New](id, c, o)
    End Function

    Public Function [New](ByVal id As UInt32) As T
        Dim o As T = Nothing
        assert([New](id, o))
        Return o
    End Function

    Public Function has(ByVal id As UInt32, ByRef o As Boolean) As Boolean
        If id < size() Then
            o = (atomic.read(a(CInt(id)).d) <> 0)
            Return True
        Else
            Return False
        End If
    End Function

    Public Function has(ByVal id As UInt32) As Boolean
        Dim o As Boolean = False
        assert(has(id, o))
        Return o
    End Function

    ' Returns true if id < size() and a(id) has been created.
    Public Function [get](ByVal id As UInt32, ByRef o As T) As Boolean
        If id < size() Then
            Dim idx As Int32 = CInt(id)
            If atomic.read(a(idx).d) = 0 Then
                Return False
            Else
                Dim r As Boolean = False
                a(idx).l.wait()
                If atomic.read(a(idx).d) <> 0 Then
                    o = a(idx).v
                    r = True
                Else
                    r = False
                End If
                a(idx).l.release()
                Return r
            End If
        Else
            Return False
        End If
    End Function

    Default Public ReadOnly Property data(ByVal id As UInt32) As T
        Get
            Dim o As T = Nothing
            assert([get](id, o))
            Return o
        End Get
    End Property

    Public Function [erase](ByVal id As UInt32) As Boolean
        If id < size() Then
            Dim idx As Int32 = CInt(id)
            If atomic.read(a(idx).d) = 0 Then
                Return False
            Else
                Dim r As Boolean = False
                a(idx).l.wait()
                If atomic.read(a(idx).d) <> 0 Then
                    atomic.eva(a(idx).d, 0)
                    a(idx).v = Nothing
                    r = True
                Else
                    r = False
                End If
                a(idx).l.release()
                Return r
            End If
        Else
            Return False
        End If
    End Function
End Class
