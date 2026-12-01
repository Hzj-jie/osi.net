
Option Explicit On
Option Infer Off
Option Strict On

Public NotInheritable Class match_any
    Implements IEquatable(Of match_any), IComparable, IComparable(Of match_any)

    Public Shared ReadOnly instance As match_any = New match_any()

    Private Sub New()
    End Sub

    Public Function CompareTo(ByVal other As match_any) As Int32 Implements IComparable(Of match_any).CompareTo
        Dim cmp As Int32 = object_compare(Me, other)
        assert(cmp <> object_compare_undetermined)
        Return cmp
    End Function

    Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
        Dim cmp As Int32 = object_compare(Me, obj)
        If cmp <> object_compare_undetermined Then
            Return cmp
        End If
        Return CompareTo(cast(Of match_any)(obj, False))
    End Function

    Public Overloads Function Equals(ByVal other As match_any) As Boolean Implements IEquatable(Of match_any).Equals
        Return object_compare(Me, other) = 0
    End Function

    Public Overrides Function Equals(ByVal obj As Object) As Boolean
        Return object_compare(obj, instance) = 0
    End Function
End Class
