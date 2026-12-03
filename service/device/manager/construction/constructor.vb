
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utils
Imports osi.service.argument
Imports osi.service.configuration
Imports osi.service.selector

Partial Public Class constructor(Of T)
    Private Shared ReadOnly lt As unique_strong_map(Of String, allocator(Of T, var))
    Private Shared l As allocator(Of T, var)

    Shared Sub New()
        lt = New unique_strong_map(Of String, allocator(Of T, var))()
        static_constructor(Of registry(Of T)).execute()
    End Sub

    Protected Sub New()
    End Sub

    Public Shared Function empty() As Boolean
        Return lt.empty() AndAlso atomic.read(l) Is Nothing
    End Function

    Public Shared Function register(ByVal allocator As allocator(Of T, var)) As Boolean
        If allocator Is Nothing Then
            Return False
        End If
        Return atomic.set_if_nothing(l, allocator)
    End Function

    Public Shared Function [erase]() As Boolean
        Return atomic.clear_if_not_nothing(l)
    End Function

    Public Shared Function register(ByVal type As String,
                                    ByVal allocator As allocator(Of T, var)) As Boolean
        If allocator Is Nothing Then
            Return False
        End If
        Return lt.set(type, allocator)
    End Function

    Public Shared Function [erase](ByVal type As String) As Boolean
        Return lt.erase(type)
    End Function

    Public Shared Sub clear()
        [erase]()
        lt.clear()
    End Sub

    Private Shared Function resolve(ByVal type_key As String,
                                    ByVal type As String,
                                    ByVal v As var,
                                    ByRef o As T) As Boolean
        Dim r As T = Nothing
        Dim a As allocator(Of T, var) = Nothing
        If lt.get(type, a) Then
            assert(Not a Is Nothing)
            If Not a.allocate(v, r) Then
                Return False
            End If
        Else
            Dim default_a As allocator(Of T, var) = atomic.read(l)
            If default_a Is Nothing OrElse Not default_a.allocate(v, r) Then
                Return False
            End If
        End If
        Dim w As T = Nothing
        If Not wrapper(Of T).wrap(type_key, v, r, w) Then
            Return False
        End If
        o = w
        Return True
    End Function

    Public Shared Function resolve(ByVal type_key As String, ByVal v As var, ByRef o As T) As Boolean
        If v Is Nothing Then
            Return False
        End If
        Return resolve(type_key, v(type_key), v, o)
    End Function

    Public Shared Function resolve(ByVal v As var, ByRef o As T) As Boolean
        If v Is Nothing Then
            Return False
        End If
        Return resolve(default_string, v("type"), v, o)
    End Function

    Public Shared Function resolve(ByVal type_key As String, ByVal v As section, ByRef o As T) As Boolean
        Return resolve(type_key, New var(v.values_or_null()), o)
    End Function

    Public Shared Function resolve(ByVal v As section, ByRef o As T) As Boolean
        Return resolve(New var(v.values_or_null()), o)
    End Function
End Class
