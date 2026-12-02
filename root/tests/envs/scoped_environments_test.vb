
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.utt

Public Class scoped_environments_test
    Inherits [case]

    Private Shared Function case1() As Boolean
        Dim key As String = Nothing
        Dim value As String = Nothing
        key = guid_str()
        value = guid_str()
        assertion.is_false(env_bool(key))
        Using New scoped_environments(key, value)
            Dim o As String = Nothing
            assertion.is_true(env_value(key, o))
            assertion.equal(o, value)
        End Using
        assertion.is_false(env_bool(key))
        Return True
    End Function

    Private Shared Function case2() As Boolean
        Dim kv(,) As String = Nothing
        ReDim kv(16 - 1, 2 - 1)
        For i As Int32 = 0 To array_size_i(kv) - 1
            kv(i, 0) = guid_str()
            kv(i, 1) = guid_str()
        Next
        For i As Int32 = 0 To array_size_i(kv) - 1
            assertion.is_false(env_bool(kv(i, 0)))
        Next
        Using New scoped_environments(kv)
            For i As Int32 = 0 To array_size_i(kv) - 1
                Dim o As String = Nothing
                assertion.is_true(env_value(kv(i, 0), o))
                assertion.equal(kv(i, 1), o)
            Next
        End Using
        For i As Int32 = 0 To array_size_i(kv) - 1
            assertion.is_false(env_bool(kv(i, 0)))
        Next
        Return True
    End Function

    Private Shared Function case3() As Boolean
        Dim kv()() As String = Nothing
        ReDim kv(16 - 1)
        For i As Int32 = 0 To array_size_i(kv) - 1
            ReDim kv(i)(2 - 1)
            kv(i)(0) = guid_str()
            kv(i)(1) = guid_str()
        Next
        For i As Int32 = 0 To array_size_i(kv) - 1
            assertion.is_false(env_bool(kv(i)(0)))
        Next
        Using New scoped_environments(kv)
            For i As Int32 = 0 To array_size_i(kv) - 1
                Dim o As String = Nothing
                assertion.is_true(env_value(kv(i)(0), o))
                assertion.equal(kv(i)(1), o)
            Next
        End Using
        For i As Int32 = 0 To array_size_i(kv) - 1
            assertion.is_false(env_bool(kv(i)(0)))
        Next
        Return True
    End Function

    Private Shared Function nested_restore_case() As Boolean
        Dim key As String = guid_str()
        Dim outer_val As String = guid_str()
        Dim inner_val As String = guid_str()
        assertion.is_false(env_bool(key))
        Using New scoped_environments(key, outer_val)
            Dim o As String = Nothing
            assertion.is_true(env_value(key, o))
            assertion.equal(o, outer_val)

            Using New scoped_environments(key, inner_val)
                assertion.is_true(env_value(key, o))
                assertion.equal(o, inner_val)
            End Using
            assertion.is_true(env_value(key, o))
            assertion.equal(o, outer_val)

            Using New scoped_environments(key, Nothing)
                assertion.is_false(env_bool(key))
            End Using
            assertion.is_true(env_value(key, o))
            assertion.equal(o, outer_val)

            Dim kv2d(,) As String = {{key, inner_val}}
            Using New scoped_environments(kv2d)
                assertion.is_true(env_value(key, o))
                assertion.equal(o, inner_val)
            End Using
            assertion.is_true(env_value(key, o))
            assertion.equal(o, outer_val)

            Dim kvjagged()() As String = {New String() {key, inner_val}}
            Using New scoped_environments(kvjagged)
                assertion.is_true(env_value(key, o))
                assertion.equal(o, inner_val)
            End Using
            assertion.is_true(env_value(key, o))
            assertion.equal(o, outer_val)
        End Using
        assertion.is_false(env_bool(key))
        Return True
    End Function

    Private Shared Function duplicate_keys_restore_case() As Boolean
        Dim key1 As String = guid_str()
        Dim key2 As String = guid_str()
        Dim orig As String = guid_str()
        Dim v1 As String = guid_str()
        Dim v2 As String = guid_str()
        assertion.is_false(env_bool(key1))
        assertion.is_false(env_bool(key2))

        Using New scoped_environments(key1, orig)
            Dim o As String = Nothing
            Dim kv2d(,) As String = {{key1, v1}, {key1, v2}, {key2, v1}, {key2, v2}}
            Using New scoped_environments(kv2d)
                assertion.is_true(env_value(key1, o))
                assertion.equal(o, v2)
                assertion.is_true(env_value(key2, o))
                assertion.equal(o, v2)
            End Using
            assertion.is_true(env_value(key1, o))
            assertion.equal(o, orig)
            assertion.is_false(env_bool(key2))

            Dim kvjagged()() As String = {New String() {key1, v1},
                                          New String() {key1, v2},
                                          New String() {key2, v1},
                                          New String() {key2, v2}}
            Using New scoped_environments(kvjagged)
                assertion.is_true(env_value(key1, o))
                assertion.equal(o, v2)
                assertion.is_true(env_value(key2, o))
                assertion.equal(o, v2)
            End Using
            assertion.is_true(env_value(key1, o))
            assertion.equal(o, orig)
            assertion.is_false(env_bool(key2))
        End Using
        assertion.is_false(env_bool(key1))
        assertion.is_false(env_bool(key2))
        Return True
    End Function

    Private Shared Function env_value_array_null_or_empty_case() As Boolean
        Dim key As String = guid_str()
        Dim value As String = guid_str()
        Dim o As String = Nothing
        assertion.is_false(env_value(New String() {Nothing, ""}, o))
        Using New scoped_environments(key, value)
            assertion.is_true(env_value(New String() {Nothing, "", key}, o))
            assertion.equal(o, value)
        End Using
        assertion.is_false(env_value(New String() {Nothing, "", key}, o))
        Return True
    End Function

    Private Shared Function dispose_is_idempotent_case() As Boolean
        Dim key As String = guid_str()
        Dim first_val As String = guid_str()
        Dim second_val As String = guid_str()
        Dim o As String = Nothing
        assertion.is_false(env_bool(key))
        Try
            Using s As New scoped_environments(key, first_val)
                assertion.is_true(env_value(key, o))
                assertion.equal(o, first_val)
                s.Dispose()
                assertion.is_false(env_bool(key))
                assertion.is_true(set_env(key, second_val))
                s.Dispose()
                assertion.is_true(env_value(key, o))
                assertion.equal(o, second_val)
            End Using
            assertion.is_true(env_value(key, o))
            assertion.equal(o, second_val)
        Finally
            assertion.is_true(erase_env(key))
        End Try
        assertion.is_false(env_bool(key))
        Return True
    End Function

    Private Shared Function env_value_preserves_output_on_failure_case() As Boolean
        Dim key As String = guid_str()
        Dim missing() As String = {Nothing, "", key}
        Dim s As String = "keep"
        Dim i32 As Int32 = 12345
        Dim i64 As Int64 = 987654321012L

        assertion.is_false(env_value(DirectCast(Nothing, String), s))
        assertion.equal(s, "keep")
        assertion.is_false(env_value("", s))
        assertion.equal(s, "keep")
        assertion.is_false(env_value(key, s))
        assertion.equal(s, "keep")
        assertion.is_false(env_value(DirectCast(Nothing, String()), s))
        assertion.equal(s, "keep")
        assertion.is_false(env_value(New String(-1) {}, s))
        assertion.equal(s, "keep")
        assertion.is_false(env_value(missing, s))
        assertion.equal(s, "keep")

        assertion.is_false(env_value(DirectCast(Nothing, String), i32))
        assertion.equal(i32, 12345)
        assertion.is_false(env_value("", i32))
        assertion.equal(i32, 12345)
        assertion.is_false(env_value(key, i32))
        assertion.equal(i32, 12345)
        assertion.is_false(env_value(missing, i32))
        assertion.equal(i32, 12345)

        assertion.is_false(env_value(DirectCast(Nothing, String), i64))
        assertion.equal(i64, 987654321012L)
        assertion.is_false(env_value("", i64))
        assertion.equal(i64, 987654321012L)
        assertion.is_false(env_value(key, i64))
        assertion.equal(i64, 987654321012L)
        assertion.is_false(env_value(missing, i64))
        assertion.equal(i64, 987654321012L)

        Using New scoped_environments(key, "not-a-number")
            assertion.is_false(env_value(key, i32))
            assertion.equal(i32, 12345)
            assertion.is_false(env_value(missing, i32))
            assertion.equal(i32, 12345)
            assertion.is_false(env_value(key, i64))
            assertion.equal(i64, 987654321012L)
            assertion.is_false(env_value(missing, i64))
            assertion.equal(i64, 987654321012L)
            assertion.is_true(env_value(key, s))
            assertion.equal(s, "not-a-number")
            s = "keep"
            assertion.is_true(env_value(missing, s))
            assertion.equal(s, "not-a-number")
        End Using

        Using New scoped_environments(key, "42")
            assertion.is_true(env_value(key, i32))
            assertion.equal(i32, 42)
            i32 = 12345
            assertion.is_true(env_value(missing, i32))
            assertion.equal(i32, 42)
            assertion.is_true(env_value(key, i64))
            assertion.equal(i64, 42L)
            i64 = 987654321012L
            assertion.is_true(env_value(missing, i64))
            assertion.equal(i64, 42L)
        End Using

        Using New scoped_environments(key, "5000000000")
            i32 = 12345
            assertion.is_false(env_value(key, i32))
            assertion.equal(i32, 12345)
            assertion.is_false(env_value(missing, i32))
            assertion.equal(i32, 12345)
            assertion.is_true(env_value(key, i64))
            assertion.equal(i64, 5000000000L)
            i64 = 987654321012L
            assertion.is_true(env_value(missing, i64))
            assertion.equal(i64, 5000000000L)
        End Using

        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return case1() AndAlso
               case2() AndAlso
               case3() AndAlso
               nested_restore_case() AndAlso
               duplicate_keys_restore_case() AndAlso
               env_value_array_null_or_empty_case() AndAlso
               dispose_is_idempotent_case() AndAlso
               env_value_preserves_output_on_failure_case()
    End Function
End Class
