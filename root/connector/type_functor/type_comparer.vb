
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants

Public NotInheritable Class type_comparer
    Private Shared ReadOnly ss As type_resolver(Of Func(Of Object, Object, Int32)) =
        type_resolver(Of Func(Of Object, Object, Int32)).default

    Private Shared Function is_valid_type(ByVal t As Type) As Boolean
        Return Not t Is Nothing AndAlso
               Not t.ContainsGenericParameters() AndAlso
               Not t.IsByRef() AndAlso
               Not t.IsPointer() AndAlso
               Not Object.ReferenceEquals(t, GetType(System.Void))
    End Function

    Private Shared Function resolve(ByVal i As Type,
                                    ByVal j As Type,
                                    ByRef f As Func(Of Object, Object, Int32)) As Boolean
        If Not is_valid_type(i) OrElse Not is_valid_type(j) Then
            Return False
        End If
        Dim t As Type = typed(i, j)
        If ss.from_type(t, f) Then
            Return True
        End If
        static_constructor.once_execute(i)
        If Not Object.ReferenceEquals(i, j) Then
            static_constructor.once_execute(j)
        End If
        Return ss.from_type(t, f)
    End Function

    Public Shared Function defined(ByVal i As Type, ByVal j As Type) As Boolean
        Dim f As Func(Of Object, Object, Int32) = Nothing
        Return resolve(i, j, f)
    End Function

    Public Shared Function ref(ByVal i As Type, ByVal j As Type) As Func(Of Object, Object, Int32)
        Dim f As Func(Of Object, Object, Int32) = Nothing
        If Not resolve(i, j, f) Then
            Return Nothing
        End If
        Return f
    End Function

    Public Shared Function compare(ByVal i As Type,
                                   ByVal j As Type,
                                   ByVal x As Object,
                                   ByVal y As Object,
                                   ByRef o As Int32) As Boolean
        Dim f As Func(Of Object, Object, Int32) = Nothing
        If Not resolve(i, j, f) Then
            Return False
        End If
        If object_compare(x, y, o) Then
            Return True
        End If
        o = f(x, y)
        Return True
    End Function

    Public Shared Function compare(ByVal i As Type, ByVal j As Type, ByVal x As Object, ByVal y As Object) As Int32
        Dim o As Int32 = 0
        If object_compare(x, y, o) Then
            Return o
        End If
        If compare(i, j, x, y, o) Then
            Return o
        End If
        Return runtime_compare(x, y)
    End Function

    Public Shared Function infer_compare(ByVal x As Object, ByVal y As Object) As Int32
        assert(Not x Is Nothing)
        assert(Not y Is Nothing)
        Return compare(x.GetType(), y.GetType(), x, y)
    End Function

    Private Shared Function typed(ByVal i As Type, ByVal j As Type) As Type
        Return joint_type.of(i, j, GetType(comparer))
    End Function

    Private Sub New()
    End Sub
End Class
