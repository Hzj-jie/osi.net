
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.constants

Public NotInheritable Class comparer
    Public Shared Sub register(Of T, T2)(ByVal c As Func(Of T, T2, Int32))
        comparer(Of T, T2).register(c)
    End Sub

    Public Shared Function compare(Of T, T2)(ByVal i As T, ByVal j As T2) As Int32
        Return comparer(Of T, T2).compare(i, j)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Shared Function reverse(ByVal i As Int32) As Int32
        If i = min_int32 Then
            Return max_int32
        End If
        Return -i
    End Function

    Private Sub New()
    End Sub
End Class

' Implementations can assume i and j are not null. Users should not use this class directly except for the registration.
Public NotInheritable Class comparer(Of T, T2)
    Public Shared Sub register(ByVal c As Func(Of T, T2, Int32))
        assert(Not c Is Nothing)
        register(Of T, T2)(c)
        If Not type_info(Of T, type_info_operators.equal, T2).v Then
            register(Of T2, T)(Function(i As T2, j As T) As Int32
                                   Return comparer.reverse(c(j, i))
                               End Function)
        End If
    End Sub

    Private Shared Sub register(Of IT, IT2)(ByVal c As Func(Of IT, IT2, Int32))
        global_resolver(Of Func(Of IT, IT2, Int32), comparer(Of IT, IT2)).assert_first_register(c)
        type_resolver(Of Func(Of Object, Object, Int32)).default.assert_first_register(
            GetType(joint_type(Of IT, IT2, comparer)),
            comparer_object(c))
    End Sub

    Public Shared Sub unregister()
        unregister(Of T, T2)()
        If Not type_info(Of T, type_info_operators.equal, T2).v Then
            unregister(Of T2, T)()
        End If
    End Sub

    Private Shared Sub unregister(Of IT, IT2)()
        global_resolver(Of Func(Of IT, IT2, Int32), comparer(Of IT, IT2)).assert_unregister()
        type_resolver(Of Func(Of Object, Object, Int32)).default.
            assert_unregister(GetType(joint_type(Of IT, IT2, comparer)))
    End Sub

    Private Shared initialized As Boolean

    Private Shared Sub ensure_initialized()
        If initialized Then
            Return
        End If
        static_constructor(Of T).execute()
        If Not type_info(Of T, type_info_operators.equal, T2).v Then
            static_constructor(Of T2).execute()
        End If
        Threading.Thread.MemoryBarrier()
        initialized = True
    End Sub

    Public Shared Function defined() As Boolean
        If global_resolver(Of Func(Of T, T2, Int32), comparer(Of T, T2)).registered() Then
            Return True
        End If
        ensure_initialized()
        Return global_resolver(Of Func(Of T, T2, Int32), comparer(Of T, T2)).registered()
    End Function

    Public Shared Function ref() As Func(Of T, T2, Int32)
        Dim f As Func(Of T, T2, Int32) = global_resolver(Of Func(Of T, T2, Int32), comparer(Of T, T2)).resolve_or_null()
        If Not f Is Nothing Then
            Return f
        End If
        ensure_initialized()
        Return global_resolver(Of Func(Of T, T2, Int32), comparer(Of T, T2)).resolve_or_null()
    End Function

    Public Shared Function compare(ByVal i As T, ByVal j As T2) As Int32
        Dim f As Func(Of T, T2, Int32) = ref()
        assert(Not f Is Nothing)
        Return f(i, j)
    End Function

    Private Sub New()
    End Sub
End Class
