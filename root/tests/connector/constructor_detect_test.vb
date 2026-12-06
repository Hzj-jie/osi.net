
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.envs

Public Class constructor_detect_test
    Inherits [case]

    Private Class test_class_1
        Public Sub New(ByVal s As String)
        End Sub
    End Class

    Private Class test_class_2
        Public Sub New()
        End Sub
    End Class

    Private Class test_class_3
        Private Sub New()
        End Sub
    End Class

    Private Class test_class_4
        Protected Sub New()
        End Sub
    End Class

    Private Class test_class_5
        Inherits test_class_4
        Protected Sub New()
            MyBase.New()
        End Sub
    End Class

    Private Class test_class_6
        Inherits test_class_4
        Private Sub New()
            MyBase.New()
        End Sub
    End Class

    Private Class test_class_7
        Inherits test_class_2
        Private Sub New()
            MyBase.New()
        End Sub
    End Class

    Private Class test_class_8
        Inherits test_class_2
        Public Sub New()
            MyBase.New()
        End Sub
    End Class

    Private Class test_class_9
        Inherits test_class_1
        Public Sub New()
            MyBase.New("ABC")
        End Sub
    End Class

    Private Class test_class_10
        Inherits test_class_4
        Public Sub New()
            MyBase.New()
        End Sub
    End Class

    Private Structure plain_struct
        Public x As Int32
    End Structure

    Private Structure param_ctor_struct
        Public ReadOnly x As Int32

        Public Sub New(ByVal x As Int32)
            Me.x = x
        End Sub
    End Structure

    Private Class generic_pair(Of T1, T2)
    End Class

    Private Shared Function run_case(Of T)(ByVal has_pl_c As Boolean, ByVal has_pl_p_c As Boolean)
        assertion.equal(GetType(T).has_parameterless_constructor(), has_pl_c)
        assertion.equal(GetType(T).has_parameterless_public_constructor(), has_pl_p_c)
        Return True
    End Function

    Private Shared Function run_type_case(ByVal t As Type,
                                          ByVal has_pl_c As Boolean,
                                          ByVal has_pl_p_c As Boolean) As Boolean
        assertion.equal(t.has_parameterless_constructor(), has_pl_c)
        assertion.equal(t.has_parameterless_public_constructor(), has_pl_p_c)
        Return True
    End Function

    Private Shared Function value_type_and_allocatable_cases() As Boolean
        Dim open_pair As Type = GetType(generic_pair(Of ,))
        Dim generic_args() As Type = open_pair.GetGenericArguments()
        Dim partial_pair As Type = open_pair.MakeGenericType(GetType(Int32), generic_args(1))

        assertion.is_false(GetType(Int32).MakeByRefType().allocatable())
        assertion.is_false(GetType(Int32).MakePointerType().allocatable())
        assertion.is_false(GetType(System.Void).allocatable())
        assertion.is_false(GetType(Nullable(Of )).allocatable())
        assertion.is_false(open_pair.allocatable())
        assertion.is_false(partial_pair.allocatable())
        assertion.is_false(generic_args(0).allocatable())
        assertion.is_false(generic_args(0).MakeArrayType().allocatable())
        assertion.is_true(GetType(plain_struct).allocatable())
        assertion.is_true(GetType(param_ctor_struct).allocatable())
        assertion.is_true(GetType(positive_size_t).allocatable())

        Return run_case(Of plain_struct)(True, True) AndAlso
               run_case(Of param_ctor_struct)(True, True) AndAlso
               run_case(Of positive_size_t)(True, True) AndAlso
               run_case(Of Int32)(True, True) AndAlso
               run_case(Of DayOfWeek)(True, True) AndAlso
               run_case(Of Nullable(Of Int32))(True, True) AndAlso
               run_type_case(GetType(System.Void), False, False) AndAlso
               run_type_case(GetType(Nullable(Of )), False, False) AndAlso
               run_type_case(GetType(Int32).MakeByRefType(), False, False) AndAlso
               run_type_case(GetType(Int32).MakePointerType(), False, False)
    End Function

    Public Overrides Function run() As Boolean
        Return run_case(Of test_class_1)(False, False) AndAlso
               run_case(Of test_class_2)(True, True) AndAlso
               run_case(Of test_class_3)(True, False) AndAlso
               run_case(Of test_class_4)(True, False) AndAlso
               run_case(Of test_class_5)(True, False) AndAlso
               run_case(Of test_class_6)(True, False) AndAlso
               run_case(Of test_class_7)(True, False) AndAlso
               run_case(Of test_class_8)(True, True) AndAlso
               run_case(Of test_class_9)(True, True) AndAlso
               run_case(Of test_class_10)(True, True) AndAlso
               value_type_and_allocatable_cases()
    End Function
End Class
