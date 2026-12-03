
Imports osi.service.cache
Imports osi.root.formation
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils

Partial Friend Class cached_ikeyvalue
    Private Class caches
        Private ReadOnly v As islimcache2(Of array_ref(Of Byte), Byte())
        Private ReadOnly h As islimcache2(Of array_ref(Of Byte), Boolean)
        Private ReadOnly s As islimcache2(Of array_ref(Of Byte), Int64)
        Private ReadOnly max_value_size As UInt64

        Public Sub New(ByVal cached_count As UInt64,
                       ByVal max_value_size As UInt64)
            mapheap_slimecache2(Me.v, cached_count)
            mapheap_slimecache2(Me.h, cached_count)
            mapheap_slimecache2(Me.s, cached_count)
            Me.max_value_size = max_value_size
        End Sub

        Public Function read_get(ByVal key() As Byte, ByRef value() As Byte) As Boolean
            If v.get(array_ref.of(key), value) Then
                value = copy(value)
                Return True
            ElseIf havenot(key) Then
                value = Nothing
                Return True
            Else
                Return False
            End If
        End Function

        Public Function seek_get(ByVal key() As Byte, ByRef result As Boolean) As Boolean
            Dim h As Boolean = False
            Dim hn As Boolean = False
            h = have(key)
            hn = havenot(key)
            assert(Not (h AndAlso hn))
            If h Then
                result = True
                Return True
            ElseIf hn Then
                result = False
                Return True
            Else
                Return False
            End If
        End Function

        Public Function sizeof_get(ByVal key() As Byte, ByRef result As Int64) As Boolean
            Dim b() As Byte = Nothing
            If s.get(array_ref.of(key), result) Then
                Return True
            ElseIf v.get(array_ref.of(key), b) Then
                result = If(b Is Nothing, npos, array_size(b))
                Return True
            ElseIf havenot(key) Then
                result = npos
                Return True
            Else
                Return False
            End If
        End Function

        Public Function havenot(ByVal key() As Byte) As Boolean
            Dim v1() As Byte = Nothing
            Dim v2 As Boolean = False
            Dim v3 As Int64 = 0
            Return (v.get(array_ref.of(key), v1) AndAlso
                    v1 Is Nothing) OrElse
                   (h.get(array_ref.of(key), v2) AndAlso
                    Not v2) OrElse
                   (s.get(array_ref.of(key), v3) AndAlso
                    v3 = npos)
        End Function

        Public Function have(ByVal key() As Byte) As Boolean
            Dim v1() As Byte = Nothing
            Dim v2 As Boolean = False
            Dim v3 As Int64 = 0
            Return (v.get(array_ref.of(key), v1) AndAlso
                    Not v1 Is Nothing) OrElse
                   (h.get(array_ref.of(key), v2) AndAlso
                    v2) OrElse
                   (s.get(array_ref.of(key), v3) AndAlso
                    v3 >= 0)
        End Function

        Public Sub read_set(ByVal key() As Byte, ByVal result() As Byte)
            Dim k As array_ref(Of Byte) = array_ref.of(copy(key))
            If result Is Nothing OrElse array_size(result) < max_value_size Then
                v.set(k, copy(result))
            Else
                v.erase(array_ref.of(key))
            End If
            h.set(k, Not result Is Nothing)
            s.set(k, If(result Is Nothing, npos, array_size(result)))
        End Sub

        Public Sub append_set(ByVal key() As Byte, ByVal value() As Byte, ByVal result As Boolean)
            If result Then
                h.set(array_ref.of(copy(key)), True)
                s.erase(array_ref.of(key))
                v.erase(array_ref.of(key))
            End If
        End Sub

        Public Sub delete_set(ByVal key() As Byte, ByVal result As Boolean)
            Dim k As array_ref(Of Byte) = array_ref.of(copy(key))
            h.set(k, False)
            s.set(k, npos)
            v.set(k, Nothing)
        End Sub

        Public Sub seek_set(ByVal key() As Byte, ByVal result As Boolean)
            Dim k As array_ref(Of Byte) = array_ref.of(copy(key))
            h.set(k, result)
            If Not result Then
                v.set(k, Nothing)
                s.set(k, npos)
            End If
        End Sub

        Public Sub modify_set(ByVal key() As Byte, ByVal value() As Byte, ByVal result As Boolean)
            If result Then
                read_set(key, If(value Is Nothing, New Byte() {}, value))
            End If
        End Sub

        Public Sub sizeof_set(ByVal key() As Byte, ByVal result As Int64)
            Dim k As array_ref(Of Byte) = array_ref.of(copy(key))
            h.set(k, result >= 0)
            s.set(k, result)
            If result = npos Then
                v.set(k, Nothing)
            End If
        End Sub

        Public Sub retire_set()
            h.clear()
            v.clear()
            s.clear()
        End Sub

        Public Sub heartbeat_set()
            retire_set()
        End Sub
    End Class
End Class
