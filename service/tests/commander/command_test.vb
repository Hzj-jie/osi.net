
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.service.commander

Public NotInheritable Class command_test
    Inherits [case]

    Private Class constants
        Public ReadOnly action As String
        Public ReadOnly para1 As String
        Public ReadOnly value1 As Int64
        Public ReadOnly para2 As String
        Public ReadOnly value2 As Boolean
        Public ReadOnly para3 As String
        Public ReadOnly value3 As String
        Public ReadOnly para4 As String
        Public ReadOnly value4 As Int32
        Public ReadOnly para5 As Int32
        Public ReadOnly value5 As Int32

        Public Sub New()
            action = guid_str()
            para1 = guid_str()
            para2 = guid_str()
            para3 = guid_str()
            para4 = Nothing
            para5 = rnd_int(min_int32, max_int32)
            value1 = rnd_int(min_int32, max_int32)
            value2 = (rnd_int(0, 2) = 0)
            value3 = guid_str()
            value4 = rnd_int(min_int32, max_int32)
            value5 = rnd_int(min_int32, max_int32)
        End Sub
    End Class

    Private Shared Function command_validation(ByVal c As command, ByVal constants As constants) As Boolean
        assert(Not constants Is Nothing)
        If Not assertion.is_not_null(c) Then
            Return False
        End If
        If assertion.is_not_null(c.action()) Then
            assertion.equal(c.action(Of String)(), constants.action)
        End If
        If assertion.is_not_null(c.parameter(constants.para1)) Then
            assertion.equal(c.parameter(Of String, Int64)(constants.para1), constants.value1)
        End If
        assertion.equal(c.parameter(Of String, Int64)(constants.para1), constants.value1)
        If assertion.is_not_null(c.parameter(constants.para2)) Then
            assertion.equal(c.parameter(Of String, Boolean)(constants.para2), constants.value2)
        End If
        assertion.equal(c.parameter(Of String, Boolean)(constants.para2), constants.value2)
        If assertion.is_not_null(c.parameter(constants.para3)) Then
            assertion.equal(c.parameter(Of String, String)(constants.para3), constants.value3)
        End If
        assertion.equal(c.parameter(Of String, String)(constants.para3), constants.value3)
        assertion.is_null(c.parameter(constants.para4))
        If assertion.is_not_null(c.parameter(constants.para5)) Then
            assertion.equal(c.parameter(Of Int32, Int32)(constants.para5), constants.value5)
        End If
        assertion.equal(c.parameter(Of Int32, Int32)(constants.para5), constants.value5)
        Return True
    End Function

    Private Shared Function run_case() As Boolean
        Dim c As New command()
        Dim constants As constants = Nothing
        constants = New constants()
        c.attach(constants.action) _
         .attach(constants.para1, constants.value1) _
         .attach(constants.para2, constants.value2) _
         .attach(constants.para3, constants.value3) _
         .attach(constants.para4, constants.value4) _
         .attach(constants.para5, constants.value5)
        If Not command_validation(c, constants) Then
            Return False
        End If
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(c)
        assertion.more(array_size(b), uint32_0)
        Dim r As command = Nothing
        assertion.is_true(bytes_serializer.from_bytes(b, r))
        If Not command_validation(r, constants) Then
            Return False
        End If

        Dim s As String = uri_serializer.to_str(c)
        assertion.is_false(s.null_or_empty())
        assertion.is_true(uri_serializer.from_str(s, r))
        If Not command_validation(r, constants) Then
            Return False
        End If

        s = string_serializer.to_str(c)
        assertion.is_false(s.null_or_empty())
        assertion.is_true(string_serializer.from_str(s, r))
        If Not command_validation(r, constants) Then
            Return False
        End If

        Return True
    End Function

    Private Shared Sub verify_empty_command(ByVal r As command)
        assertion.is_not_null(r)
        assertion.is_true(r.empty())
        assertion.is_false(r.has_action())
        assertion.is_false(r.has_parameters())
        assertion.is_null(r.action())
        assertion.is_null(r.parameter("missing"))
        r.set_action("act")
        assertion.is_true(r.has_action())
        assertion.equal(r.action(Of String)(), "act")
        r.clear()
        assertion.is_true(r.empty())
    End Sub

    Private Shared Sub verify_parameter_only_command(ByVal r As command, ByVal k1 As String, ByVal v1 As Int64, ByVal k2 As Int32, ByVal v2 As String)
        assertion.is_not_null(r)
        assertion.is_false(r.empty())
        assertion.is_false(r.has_action())
        assertion.is_true(r.has_parameters())
        assertion.is_null(r.action())
        assertion.equal(r.parameter(Of String, Int64)(k1), v1)
        assertion.equal(r.parameter(Of Int32, String)(k2), v2)
        r.set_action("act")
        assertion.is_true(r.has_action())
        assertion.equal(r.action(Of String)(), "act")
        r.clear()
        assertion.is_true(r.empty())
        assertion.is_false(r.has_parameters())
    End Sub

    Private Shared Sub run_actionless_cases()
        Dim empty_cmd As New command()
        Dim r As command = Nothing
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(empty_cmd), r))
        verify_empty_command(r)
        assertion.is_true(uri_serializer.from_str(uri_serializer.to_str(empty_cmd), r))
        verify_empty_command(r)
        assertion.is_true(string_serializer.from_str(string_serializer.to_str(empty_cmd), r))
        verify_empty_command(r)
        Dim empty_copy As command = copy(empty_cmd)
        assertion.is_false(Object.ReferenceEquals(empty_copy, empty_cmd))
        verify_empty_command(empty_copy)
        assertion.is_true(empty_cmd.empty())
        assertion.is_false(empty_cmd.has_action())
        assertion.is_false(empty_cmd.has_parameters())

        Dim k1 As String = guid_str()
        Dim v1 As Int64 = rnd_int(min_int32, max_int32)
        Dim k2 As Int32 = rnd_int(min_int32, max_int32)
        Dim v2 As String = guid_str()
        Dim param_cmd As New command()
        param_cmd.attach(k1, v1).attach(k2, v2)
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(param_cmd), r))
        verify_parameter_only_command(r, k1, v1, k2, v2)
        assertion.is_true(uri_serializer.from_str(uri_serializer.to_str(param_cmd), r))
        verify_parameter_only_command(r, k1, v1, k2, v2)
        assertion.is_true(string_serializer.from_str(string_serializer.to_str(param_cmd), r))
        verify_parameter_only_command(r, k1, v1, k2, v2)
        Dim param_copy As command = copy(param_cmd)
        assertion.is_false(Object.ReferenceEquals(param_copy, param_cmd))
        verify_parameter_only_command(param_copy, k1, v1, k2, v2)
        assertion.is_false(param_cmd.empty())
        assertion.is_false(param_cmd.has_action())
        assertion.is_true(param_cmd.has_parameters())
        assertion.equal(param_cmd.parameter(Of String, Int64)(k1), v1)
        assertion.equal(param_cmd.parameter(Of Int32, String)(k2), v2)
    End Sub

    Private Shared Sub run_clone_isolation_case()
        Dim empty_cmd As New command()
        Dim empty_iface_copy As command = DirectCast(DirectCast(empty_cmd, ICloneable).Clone(), command)
        assertion.is_false(Object.ReferenceEquals(empty_iface_copy, empty_cmd))
        empty_iface_copy.set_action("mut")
        assertion.is_true(empty_cmd.empty())

        Dim orig As command = command.[New](New Byte() {1, 2, 3}).
                                      attach(New Byte() {4, 5}, New Byte() {6, 7}).
                                      attach(New Byte() {8}, DirectCast(Nothing, Byte()))
        For Each cloned As command In {copy(orig), DirectCast(DirectCast(orig, ICloneable).Clone(), command)}
            assertion.is_not_null(cloned)
            assertion.is_false(Object.ReferenceEquals(cloned, orig))
            assertion.array_equal(cloned.action(), New Byte() {1, 2, 3})
            assertion.array_equal(cloned.parameter(New Byte() {4, 5}), New Byte() {6, 7})
            Dim null_val() As Byte = {9}
            assertion.is_true(cloned.parameter(New Byte() {8}, null_val))
            assertion.is_null(null_val)

            cloned.action()(0) = 99
            assertion.is_true(cloned.foreach(Sub(ByVal k() As Byte, ByVal v() As Byte)
                                                 k(0) = 77
                                                 If Not v Is Nothing Then
                                                     v(0) = 88
                                                 End If
                                             End Sub))
            cloned.set_action(New Byte() {10, 11})
            cloned.attach("extra", "val")
            cloned.clear()

            assertion.array_equal(orig.action(), New Byte() {1, 2, 3})
            assertion.array_equal(orig.parameter(New Byte() {4, 5}), New Byte() {6, 7})
            assertion.is_false(orig.has_parameter("extra"))
            Dim orig_null_val() As Byte = {9}
            assertion.is_true(orig.parameter(New Byte() {8}, orig_null_val))
            assertion.is_null(orig_null_val)
        Next
    End Sub

    Public Overrides Function run() As Boolean
        run_actionless_cases()
        run_clone_isolation_case()
        For i As Int32 = 0 To 128 - 1
            If Not run_case() Then
                Return False
            End If
        Next
        Return True
    End Function
End Class
