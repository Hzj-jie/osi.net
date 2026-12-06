
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.constants
Imports osi.root.delegates

' TODO: Move to type_info.
' Use following order to compare two unknown types
' - object_compare
' - comparer(Of T, T2)
' (cached) {
'   - T.IComparable(T2) OR
'   - T2.IComparable(T) OR
'   - T.IComparable OR
'   - T2.IComparable OR
'   - Special treatments (Nullable(Of )) OR
'   if T == object {
'     - GetType(T).IComparable(T2) AND
'     - GetType(T).IComparable AND
'   }
'   if T2 == object {
'     - GetType(T2).IComparable(T) AND
'     - GetType(T2).IComparable AND
'   }
' }
Public Module _compare
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Sub compare_error(Of T, T2)(ByVal ex As Exception)
        If Not is_suppressed.compare_error() Then
            raise_error(error_type.exclamation,
                        "caught exception when comparing ",
                        type_info(Of T).fullname,
                        " with ",
                        type_info(Of T2).fullname,
                        ", ex ",
                        ex)
        End If
    End Sub

    Private Interface inullable_comparer
        Function compare(ByVal this As Object, ByVal that As Object) As Int32
    End Interface

    Private NotInheritable Class nullable_this_to_t2(Of U)
        Implements inullable_comparer

        Public Sub New()
        End Sub

        Public Function compare(ByVal this As Object, ByVal that As Object) As Int32 _
            Implements inullable_comparer.compare
            Return direct_cast(Of IComparable(Of U))(this).CompareTo(direct_cast(Of U)(that))
        End Function
    End Class

    Private NotInheritable Class nullable_that_to_t(Of U)
        Implements inullable_comparer

        Public Sub New()
        End Sub

        Public Function compare(ByVal this As Object, ByVal that As Object) As Int32 _
            Implements inullable_comparer.compare
            Return comparer.reverse(direct_cast(Of IComparable(Of U))(that).CompareTo(direct_cast(Of U)(this)))
        End Function
    End Class

    Private NotInheritable Class compare_cache(Of T, T2)
        Private Shared ReadOnly c As _do_val_val_ref(Of T, T2, Int32, Boolean) =
            Function() As _do_val_val_ref(Of T, T2, Int32, Boolean)
                Dim c As _do_val_val_ref(Of T, T2, Int32, Boolean) = Nothing
                If comparer_for_specific_types(c) Then
                    Return c
                End If
                If type_info(Of T, type_info_operators.is, IComparable(Of T2)).v Then
                    Return always_succeed(AddressOf this_to_t2(Of T2))
                End If
                If type_info(Of T2, type_info_operators.is, IComparable(Of T)).v Then
                    Return always_succeed(AddressOf that_to_t(Of T))
                End If
                If type_info(Of T, type_info_operators.is, IComparable).v AndAlso
                   Not use_restricted_compare_to_object(Of T)() Then
                    Return always_succeed(AddressOf this_to_object)
                End If
                If type_info(Of T2, type_info_operators.is, IComparable).v AndAlso
                   Not use_restricted_compare_to_object(Of T2)() Then
                    Return always_succeed(AddressOf that_to_object)
                End If
                If type_info(Of T, type_info_operators.is, IComparable).v Then
                    assert(use_restricted_compare_to_object(Of T)())
                    If type_info(Of T2).is_object Then
                        Return Function(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
                                   Return this_to_object_with_same_type(Of T)(this, that, o) OrElse
                                          runtime_that_to_t(this, that, o) OrElse
                                          runtime_that_to_object(this, that, o)
                               End Function
                    End If
                    Return AddressOf this_to_object_with_same_type(Of T)
                End If
                If type_info(Of T2, type_info_operators.is, IComparable).v Then
                    assert(use_restricted_compare_to_object(Of T2)())
                    If type_info(Of T).is_object Then
                        Return Function(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
                                   Return that_to_object_with_same_type(Of T2)(this, that, o) OrElse
                                          runtime_this_to_t2(this, that, o) OrElse
                                          runtime_this_to_object(this, that, o)
                               End Function
                    End If
                    Return AddressOf that_to_object_with_same_type(Of T2)
                End If
                If type_info(Of T).is_object OrElse type_info(Of T2).is_object Then
                    raise_error(error_type.performance,
                                "compare_cache(Of *, Object) or compare_cache(Of Object, *) ",
                                "impact performance seriously.")
                    If type_info(Of T).is_object AndAlso type_info(Of T2).is_object Then
                        Return AddressOf runtime_object_compare
                    End If
                    If type_info(Of T).is_object Then
                        Return AddressOf runtime_this_compare(Of T2)
                    End If
                    assert(type_info(Of T2).is_object)
                    Return AddressOf runtime_that_compare(Of T)
                End If
                If Not is_suppressed.compare_error() Then
                    raise_error(error_type.exclamation,
                                "caught types do not have IComparable implement, unable to compare ",
                                type_info(Of T).fullname,
                                " with ",
                                type_info(Of T2).fullname)
                End If
                Return Nothing
            End Function()

        Private Shared Function always_succeed(ByVal i As Func(Of T, T2, Int32)) _
                                              As _do_val_val_ref(Of T, T2, Int32, Boolean)
            assert(Not i Is Nothing)
            Return Function(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
                       o = i(this, that)
                       Return True
                   End Function
        End Function

        Private Shared Function comparer_for_specific_types(
                                    ByRef o As _do_val_val_ref(Of T, T2, Int32, Boolean)) As Boolean
            If Not type_info(Of T).is_nullable AndAlso Not type_info(Of T2).is_nullable Then
                Return False
            End If
            Dim u1 As Type = If(type_info(Of T).is_nullable, Nullable.GetUnderlyingType(GetType(T)), GetType(T))
            Dim u2 As Type = If(type_info(Of T2).is_nullable, Nullable.GetUnderlyingType(GetType(T2)), GetType(T2))
            If u1.is(GetType(IComparable(Of T2))) Then
                o = always_succeed(AddressOf this_to_t2(Of T2))
                Return True
            End If
            If u2.is(GetType(IComparable(Of T))) Then
                o = always_succeed(AddressOf that_to_t(Of T))
                Return True
            End If
            If type_info(Of T2).is_nullable AndAlso u1.is(GetType(IComparable(Of )).MakeGenericType(u2)) Then
                Dim ic As inullable_comparer =
                    allocate(Of inullable_comparer)(GetType(nullable_this_to_t2(Of )).MakeGenericType(u2))
                o = always_succeed(AddressOf ic.compare)
                Return True
            End If
            If type_info(Of T).is_nullable AndAlso u2.is(GetType(IComparable(Of )).MakeGenericType(u1)) Then
                Dim ic As inullable_comparer =
                    allocate(Of inullable_comparer)(GetType(nullable_that_to_t(Of )).MakeGenericType(u1))
                o = always_succeed(AddressOf ic.compare)
                Return True
            End If
            If u1.is(GetType(IComparable)) AndAlso Not use_restricted_compare_to_object(u1) Then
                o = always_succeed(AddressOf this_to_object)
                Return True
            End If
            If u2.is(GetType(IComparable)) AndAlso Not use_restricted_compare_to_object(u2) Then
                o = always_succeed(AddressOf that_to_object)
                Return True
            End If
            If u1.is(GetType(IComparable)) AndAlso Object.ReferenceEquals(u1, u2) Then
                o = always_succeed(AddressOf this_to_object)
                Return True
            End If
            If u2.is(GetType(IComparable)) AndAlso Object.ReferenceEquals(u1, u2) Then
                o = always_succeed(AddressOf that_to_object)
                Return True
            End If
            If type_info(Of T).is_object OrElse type_info(Of T2).is_object Then
                Return False
            End If
            o = Nothing
            Return True
        End Function

        <MethodImpl(method_impl_options.aggressive_inlining)>
        Public Shared Function compare(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
            If c Is Nothing Then
                Return False
            End If
#If DEBUG Then
            Dim msg As String = strcat("Comparing ",
                         type_info(Of T).fullname,
                         " with ",
                         type_info(Of T2).fullname,
                         " needs to be specifically handled.")
            Dim o2 As Int32 = 0
            Dim r As Boolean = c(this, that, o)
            If Not r Then
                assert(r = runtime_compare(this, that, o2), msg)
            End If
            Return r
#Else
            Return c(this, that, o)
#End If
        End Function

        <MethodImpl(method_impl_options.aggressive_inlining)>
        Public Shared Function comparable() As Boolean
            Return Not c Is Nothing
        End Function
    End Class

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function use_restricted_compare_to_object(ByVal t As Type) As Boolean
        Return t.IsPrimitive() OrElse t.IsEnum() OrElse Object.ReferenceEquals(t, GetType(String))
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function use_restricted_compare_to_object(Of T)() As Boolean
        Dim result As Boolean = type_info(Of T).is_primitive OrElse
                                type_info(Of T).is_enum OrElse
                                type_info(Of T, type_info_operators.is, String).v
        If result Then
            assert(type_info(Of T, type_info_operators.is, IComparable).v)
        End If
        Return result
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function this_to_t2(Of T)(ByVal this As Object, ByVal that As T) As Int32
        Return direct_cast(Of IComparable(Of T))(this).CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function this_to_object(ByVal this As Object, ByVal that As Object) As Int32
        Return direct_cast(Of IComparable)(this).CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function this_to_object_with_same_type(Of T) _
                                                  (ByVal this As T, ByVal that As Object, ByRef o As Int32) As Boolean
        If that.GetType().is(Of T)() Then
            o = this_to_object(this, that)
            Return True
        End If
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function that_to_t(Of T)(ByVal this As T, ByVal that As Object) As Int32
        Return comparer.reverse(direct_cast(Of IComparable(Of T))(that).CompareTo(this))
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function that_to_object(ByVal this As Object, ByVal that As Object) As Int32
        Return comparer.reverse(direct_cast(Of IComparable)(that).CompareTo(this))
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function that_to_object_with_same_type(Of T) _
                                                  (ByVal this As Object, ByVal that As T, ByRef o As Int32) As Boolean
        If this.GetType().is(Of T)() Then
            o = that_to_object(this, that)
            Return True
        End If
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_this_to_t2(Of T)(ByVal this As Object, ByVal that As T, ByRef o As Int32) As Boolean
        If TypeOf this Is IComparable(Of T) Then
            o = this_to_t2(this, that)
            Return True
        End If
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_this_to_object(ByVal this As Object, ByVal that As Object, ByRef o As Int32) As Boolean
        If TypeOf this Is IComparable Then
            If Not use_restricted_compare_to_object(this.GetType()) OrElse
               Object.ReferenceEquals(this.GetType(), that.GetType()) Then
                o = this_to_object(this, that)
                Return True
            End If
        End If
        If TypeOf this Is IComparable(Of Object) Then
            o = this_to_t2(this, that)
            Return True
        End If
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_that_to_t(Of T)(ByVal this As T, ByVal that As Object, ByRef o As Int32) As Boolean
        If TypeOf that Is IComparable(Of T) Then
            o = that_to_t(this, that)
            Return True
        End If
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_that_to_object(ByVal this As Object, ByVal that As Object, ByRef o As Int32) As Boolean
        If TypeOf that Is IComparable Then
            If Not use_restricted_compare_to_object(that.GetType()) OrElse
               Object.ReferenceEquals(this.GetType(), that.GetType()) Then
                o = that_to_object(this, that)
                Return True
            End If
        End If
        If TypeOf that Is IComparable(Of Object) Then
            o = that_to_t(this, that)
            Return True
        End If
        Return False
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_this_compare(Of T)(ByVal this As Object, ByVal that As T, ByRef o As Int32) As Boolean
        assert(Not this Is Nothing)
        assert(Not that Is Nothing)
        Dim t2 As Type = that.GetType()
        Return type_comparer.compare(this.GetType(), t2, this, that, o) OrElse
               (Not Object.ReferenceEquals(t2, GetType(T)) AndAlso
                type_comparer.compare(this.GetType(), GetType(T), this, that, o)) OrElse
               runtime_this_to_t2(this, that, o) OrElse
               runtime_this_to_object(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_that_compare(Of T)(ByVal this As T, ByVal that As Object, ByRef o As Int32) As Boolean
        assert(Not this Is Nothing)
        assert(Not that Is Nothing)
        Dim t1 As Type = this.GetType()
        Return type_comparer.compare(t1, that.GetType(), this, that, o) OrElse
               (Not Object.ReferenceEquals(t1, GetType(T)) AndAlso
                type_comparer.compare(GetType(T), that.GetType(), this, that, o)) OrElse
               runtime_that_to_t(this, that, o) OrElse
               runtime_that_to_object(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_object_compare(ByVal this As Object, ByVal that As Object, ByRef o As Int32) As Boolean
        assert(Not this Is Nothing)
        assert(Not that Is Nothing)
        Return type_comparer.compare(this.GetType(), that.GetType(), this, that, o) OrElse
               runtime_this_to_object(this, that, o) OrElse
               runtime_that_to_object(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function runtime_compare(ByVal this As Object, ByVal that As Object) As Int32
        Dim o As Int32 = 0
        If object_compare(this, that, o) Then
            Return o
        End If
        assert(non_null_runtime_compare(this, that, o))
        Return o
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function non_null_runtime_compare(ByVal this As Object, ByVal that As Object, ByRef o As Int32) As Boolean
        Return runtime_object_compare(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function runtime_compare(Of T, T2)(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
        assert(Not this Is Nothing)
        assert(Not that Is Nothing)
        Return type_comparer.compare(GetType(T), GetType(T2), this, that, o) OrElse
               runtime_this_to_t2(this, that, o) OrElse
               runtime_that_to_t(this, that, o) OrElse
               runtime_this_to_object(this, that, o) OrElse
               runtime_that_to_object(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function do_non_null_compare(Of T, T2)(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
        If comparer(Of T, T2).defined() Then
            o = comparer.compare(this, that)
            Return True
        End If
        If compare_cache(Of T, T2).compare(this, that, o) Then
            Return True
        End If
        Return False
    End Function

    ' TODO: Remove non-extension versions.
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function non_null_compare(Of T, T2)(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
        Try
            Return do_non_null_compare(this, that, o)
        Catch ex As Exception
            compare_error(Of T, T2)(ex)
            Return False
        End Try
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function non_null_compare_to(Of T, T2)(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
        Return non_null_compare(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(Of T, T2)(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
        If object_compare(this, that, o) Then
            Return True
        End If
        Return non_null_compare(this, that, o)
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare_to(Of T, T2)(ByVal this As T, ByVal that As T2, ByRef o As Int32) As Boolean
        Return compare(this, that, o)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function comparable(Of T, T2)(ByVal this As T, ByVal that As T2) As Boolean
        Return compare(this, that, 0)
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function comparable_to(Of T, T2)(ByVal this As T, ByVal that As T2) As Boolean
        Return comparable(this, that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function comparable(Of T, T2)() As Boolean
        Return object_comparable(Of T, T2)() OrElse
               comparer(Of T, T2).defined() OrElse
               compare_cache(Of T, T2).comparable()
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(Of T, T2)(ByVal this As T, ByVal that As T2) As Int32
        Dim o As Int32 = 0
        assert(compare(this, that, o))
        Return o
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare_to(Of T, T2)(ByVal this As T, ByVal that As T2) As Int32
        Return compare(this, that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function cast_compare(Of T, T2, CompT)(ByVal this As T, ByVal that As T2) As Int32
        Return compare(this, cast(Of CompT)(that))
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function cast_compare_to(Of T, T2, CompT)(ByVal this As T, ByVal that As T2) As Int32
        Return cast_compare(Of T, T2, CompT)(this, that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(Of T, T2 As CompT, CompT)(ByVal this As T, ByVal that As T2) As Int32
        Return compare(this, cast(Of CompT)(that))
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare_to(Of T, T2 As CompT, CompT)(ByVal this As T, ByVal that As T2) As Int32
        Return compare(Of T, T2, CompT)(this, that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(Of T)(ByVal this As T, ByVal that As Object) As Int32
        Return compare(Of T, Object)(this, that)
    End Function

    <Extension()>
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare_to(Of T)(ByVal this As T, ByVal that As Object) As Int32
        Return compare(this, that)
    End Function

    'speed up
    ' TODO: Remove
    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Byte, ByVal that As Byte) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Int16, ByVal that As Int16) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Int32, ByVal that As Int32) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Int64, ByVal that As Int64) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As SByte, ByVal that As SByte) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As UInt16, ByVal that As UInt16) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Char, ByVal that As Char) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As UInt32, ByVal that As UInt32) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As UInt64, ByVal that As UInt64) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Single, ByVal that As Single) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Double, ByVal that As Double) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As Decimal, ByVal that As Decimal) As Int32
        Return this.CompareTo(that)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function compare(ByVal this As String, ByVal that As String) As Int32
        Return strcmp(this, that)
    End Function
End Module
