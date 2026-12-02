
Imports System.Reflection
Imports System.Reflection.Emit
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.connector

Public Class callstack_test
    Inherits [case]

    Private Structure test_structure2
        <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
        Public Function func6(ByVal ignores() As String) As String
            Return backtrace(ignores)
        End Function
    End Structure

    Private Class test_class2
        <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
        Public Function func5(ByVal ignores() As String) As String
            Dim s As test_structure2 = Nothing
            Return s.func6(ignores)
        End Function
    End Class

    Private Structure test_structure1
        <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
        Public Shared Function func4(ByVal ignores() As String) As String
            Dim c As New test_class2()
            Return c.func5(ignores)
        End Function
    End Structure

    Private Class test_class1
        <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
        Public Shared Function func3(ByVal ignores() As String) As String
            Return test_structure1.func4(ignores)
        End Function
    End Class

    <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
    Private Shared Function func2(ByVal ignores() As String) As String
        Return test_class1.func3(ignores)
    End Function

    <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
    Private Shared Function func1(ByVal ignores() As String) As String
        Return func2(ignores)
    End Function

    Private Shared Function [case](ByVal ParamArray ignores() As String) As Boolean
        Dim s As String = func1(ignores)
        assertion.equal(strindexof(s, "func2"), npos)
        assertion.equal(strindexof(s, "func3"), npos)
        assertion.equal(strindexof(s, "func4"), npos)
        assertion.equal(strindexof(s, "func5"), npos)
        assertion.equal(strindexof(s, "func6"), npos)
        assertion.equal(strindexof(s, "test_class1"), npos)
        assertion.equal(strindexof(s, "test_structure1"), npos)
        assertion.equal(strindexof(s, "test_class2"), npos)
        assertion.equal(strindexof(s, "test_structure2"), npos)
        assertion.not_equal(strindexof(s, "func1"), npos)
        Return True
    End Function

    <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)>
    Private Shared Function dynamic_method_case() As Boolean
        Dim concat2 As MethodInfo = GetType(String).GetMethod("Concat", New Type() {GetType(String), GetType(String)})
        assert(Not concat2 Is Nothing)

        Dim bt_int As MethodInfo = GetType(_callstack).GetMethod("backtrace", New Type() {GetType(Int32)})
        assert(Not bt_int Is Nothing)
        Dim dm0 As New DynamicMethod("dyn_bt_zero_frame", GetType(String), Type.EmptyTypes)
        Dim il0 As ILGenerator = dm0.GetILGenerator()
        il0.Emit(OpCodes.Ldc_I4_0)
        il0.Emit(OpCodes.Call, bt_int)
        il0.Emit(OpCodes.Ldstr, "!")
        il0.Emit(OpCodes.Call, concat2)
        il0.Emit(OpCodes.Ret)
        Dim res0 As String = DirectCast(dm0.CreateDelegate(GetType(Func(Of String))), Func(Of String))()
        assertion.not_equal(strindexof(res0, "dyn_bt_zero_frame"), npos, res0)

        Dim bt_arr As MethodInfo = GetType(_callstack).GetMethod("backtrace", New Type() {GetType(String())})
        assert(Not bt_arr Is Nothing)
        Dim dm_ign As New DynamicMethod("dyn_bt_ignore_frame", GetType(String), New Type() {GetType(String())})
        Dim il_ign As ILGenerator = dm_ign.GetILGenerator()
        il_ign.Emit(OpCodes.Ldarg_0)
        il_ign.Emit(OpCodes.Call, bt_arr)
        il_ign.Emit(OpCodes.Ldstr, "!")
        il_ign.Emit(OpCodes.Call, concat2)
        il_ign.Emit(OpCodes.Ret)
        Dim f_ign As Func(Of String(), String) =
            DirectCast(dm_ign.CreateDelegate(GetType(Func(Of String(), String))), Func(Of String(), String))
        Dim unskipped As String = f_ign(New String() {})
        assertion.not_equal(strindexof(unskipped, "dyn_bt_ignore_frame"), npos, unskipped)
        Dim skipped As String = f_ign(New String() {"dyn_bt_ignore_frame"})
        assertion.equal(strindexof(skipped, "dyn_bt_ignore_frame"), npos, skipped)
        assertion.not_equal(strindexof(skipped, "dynamic_method_case"), npos, skipped)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return [case]("func2", "func3", "func4", "func5", "func6") AndAlso
               [case]("func2", "test_class1", "test_class2", "test_structure1", "test_structure2") AndAlso
               dynamic_method_case()
    End Function
End Class
