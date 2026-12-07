
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class utt_diff_test
    <test>
    <reserved_processors(max_int16)>
    Private Shared Sub parse_and_compare_normalize_non_finite_usage_and_swap_usage()
        Dim diff_type As Type = GetType(utt_diff)
        Dim case_info_type As Type = diff_type.GetNestedType("case_info", BindingFlags.NonPublic)
        assert(Not case_info_type Is Nothing)
        Dim map_type As Type = GetType(map(Of ,)).MakeGenericType(GetType(String), case_info_type)

        Dim parse_rt As MethodInfo = diff_type.GetMethod(
            "parse_running_time",
            BindingFlags.Static Or BindingFlags.NonPublic)
        Dim parse_map As MethodInfo = diff_type.GetMethod(
            "parse",
            BindingFlags.Static Or BindingFlags.NonPublic,
            Nothing,
            New Type() {GetType(String), map_type.MakeByRefType(), GetType(Int64).MakeByRefType()},
            Nothing)
        Dim compare_method As MethodInfo = diff_type.GetMethod(
            "compare",
            BindingFlags.Static Or BindingFlags.NonPublic)
        assert(Not parse_rt Is Nothing AndAlso Not parse_map Is Nothing AndAlso Not compare_method Is Nothing)

        For Each bad_usage As String In {Double.NaN.ToString(),
                                         Double.PositiveInfinity.ToString(),
                                         Double.NegativeInfinity.ToString(),
                                         "not-a-number"}
            Dim line As String = strcat("t, 26-12-04 00:00:00, finish running sample_case, ",
                                        "total time in milliseconds 10, ",
                                        "processor usage milliseconds 5, ",
                                        "processor usage percentage ", bad_usage, ", host.run")
            Dim rt_args() As Object = {line, Nothing, 0L, 99.5}
            assertion.is_true(DirectCast(parse_rt.Invoke(Nothing, rt_args), Boolean), bad_usage)
            assertion.equal(DirectCast(rt_args(1), String), "sample_case", bad_usage)
            assertion.equal(DirectCast(rt_args(2), Int64), 10L, bad_usage)
            assertion.equal(DirectCast(rt_args(3), Double), 0.0, bad_usage)
        Next

        Dim log1 As String = Path.Combine(deploys.temp_folder, strcat("utt_diff_1_", guid_str(), ".log"))
        Dim log2 As String = Path.Combine(deploys.temp_folder, strcat("utt_diff_2_", guid_str(), ".log"))
        Try
            File.WriteAllLines(log1, New String() {
                strcat("t, 26-12-04 00:00:00, finish running c_nan, total time in milliseconds 10, ",
                       "processor usage milliseconds 0, processor usage percentage ", Double.NaN.ToString(), ", host.run"),
                strcat("t, 26-12-04 00:00:00, finish running c_inf, total time in milliseconds 20, ",
                       "processor usage milliseconds 5, processor usage percentage ", Double.PositiveInfinity.ToString(), ", host.run"),
                "t, 26-12-04 00:00:00, finish running c_ok, total time in milliseconds 30, processor usage milliseconds 15, processor usage percentage 120, host.run"
            })
            File.WriteAllLines(log2, New String() {
                strcat("t, 26-12-04 00:00:00, finish running c_nan, total time in milliseconds 10, ",
                       "processor usage milliseconds 0, processor usage percentage ", Double.NegativeInfinity.ToString(), ", host.run"),
                "t, 26-12-04 00:00:00, finish running c_inf, total time in milliseconds 20, processor usage milliseconds 5, processor usage percentage invalid, host.run",
                "t, 26-12-04 00:00:00, finish running c_ok, total time in milliseconds 30, processor usage milliseconds 15, processor usage percentage 60, host.run",
                "t, 26-12-04 00:00:00, finish running c_only_in_log2, total time in milliseconds 45, processor usage milliseconds 30, processor usage percentage 80, host.run"
            })

            Dim p1_args() As Object = {log1, Nothing, 0L}
            Dim p2_args() As Object = {log2, Nothing, 0L}
            assertion.is_true(DirectCast(parse_map.Invoke(Nothing, p1_args), Boolean))
            assertion.is_true(DirectCast(parse_map.Invoke(Nothing, p2_args), Boolean))
            Dim m1 As Object = p1_args(1)
            Dim m2 As Object = p2_args(1)

            Dim prev_out As TextWriter = Console.Out
            Dim full_out As String = Nothing
            Dim miss_out As String = Nothing
            Try
                Using sw1 As New StringWriter()
                    Console.SetOut(sw1)
                    compare_method.Invoke(Nothing, New Object() {m1, m2, False, True})
                    full_out = sw1.ToString()
                End Using
                Using sw2 As New StringWriter()
                    Console.SetOut(sw2)
                    compare_method.Invoke(Nothing, New Object() {m2, m1, True, False})
                    miss_out = sw2.ToString()
                End Using
            Finally
                Console.SetOut(prev_out)
            End Try

            Dim total_line As String = Nothing
            For Each line As String In full_out.Split(New String() {vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries)
                If line.StartsWith("total_time" & character.tab) Then
                    total_line = line
                    Exit For
                End If
            Next
            If assertion.is_not_null(total_line, full_out) Then
                Dim cols() As String = total_line.Split(character.tab)
                assertion.more_or_equal(cols.Length, 7, total_line)
                Dim base_u As Double = 0
                Dim nv_u As Double = 0
                assertion.is_true(Double.TryParse(cols(5), base_u), total_line)
                assertion.is_true(Double.TryParse(cols(6), nv_u), total_line)
                assertion.is_false(Double.IsNaN(base_u) OrElse Double.IsInfinity(base_u), total_line)
                assertion.is_false(Double.IsNaN(nv_u) OrElse Double.IsInfinity(nv_u), total_line)
                assertion.equal(base_u, 40.0, total_line)
                assertion.equal(nv_u, 15.0, total_line)
            End If

            Dim miss_line As String = Nothing
            For Each line As String In miss_out.Split(New String() {vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries)
                If line.StartsWith("c_only_in_log2" & character.tab) Then
                    miss_line = line
                    Exit For
                End If
            Next
            If assertion.is_not_null(miss_line, miss_out) Then
                Dim cols() As String = miss_line.Split(character.tab)
                assertion.more_or_equal(cols.Length, 7, miss_line)
                assertion.equal(cols(1), "0", miss_line)
                assertion.equal(cols(2), "45", miss_line)
                assertion.equal(cols(5), "0", miss_line)
                assertion.equal(cols(6), "80", miss_line)
            End If
        Finally
            If File.Exists(log1) Then
                File.Delete(log1)
            End If
            If File.Exists(log2) Then
                File.Delete(log2)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub parse_counts_assertion_failure_lines_only()
        Dim diff_type As Type = GetType(utt_diff)
        Dim case_info_type As Type = diff_type.GetNestedType("case_info", BindingFlags.NonPublic)
        assert(Not case_info_type Is Nothing)
        Dim map_type As Type = GetType(map(Of ,)).MakeGenericType(GetType(String), case_info_type)
        Dim parse_map As MethodInfo = diff_type.GetMethod(
            "parse",
            BindingFlags.Static Or BindingFlags.NonPublic,
            Nothing,
            New Type() {GetType(String), map_type.MakeByRefType(), GetType(Int64).MakeByRefType()},
            Nothing)
        assert(Not parse_map Is Nothing)

        Dim log_path As String = Path.Combine(deploys.temp_folder, strcat("utt_diff_fail_", guid_str(), ".log"))
        Try
            File.WriteAllLines(log_path, New String() {
                "t, 26-12-07 00:00:00, start running c_ok at 26-12-07 00:00:00, host.run",
                "e, 26-12-07 00:00:00, [c_a] - assertion failure, expected true, assertion.is_true",
                "e, 26-12-07 00:00:00, assertion failure, expected false, assertion.is_false",
                "e, 26-12-07 00:00:00, [c_b] - assertion failure, mismatch, assertion.equal",
                "e, 26-12-07 00:00:00, assert failed, legacy unscoped, assertion.is_true",
                "e, 26-12-07 00:00:00, [c_legacy] - assert failed, legacy scoped, assertion.is_true",
                "w, 26-12-07 00:00:00, normal warning mentioning assertion failure without comma, host.run",
                "t, 26-12-07 00:00:00, finish running c_ok, total time in milliseconds 10, processor usage milliseconds 5, processor usage percentage 50, host.run"
            })
            Dim args() As Object = {log_path, Nothing, 0L}
            assertion.is_true(DirectCast(parse_map.Invoke(Nothing, args), Boolean))
            assertion.equal(DirectCast(args(2), Int64), 3L)
        Finally
            If File.Exists(log_path) Then
                File.Delete(log_path)
            End If
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
