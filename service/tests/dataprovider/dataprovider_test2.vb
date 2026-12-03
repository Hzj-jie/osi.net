
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.dataprovider

<test>
Public NotInheritable Class dataprovider_test2
    <test>
    Private Shared Sub name_test()
        Dim n As String = test_dataprovider.name("a-file-name",
                                   test_dataprovider.parameter("key1", 1),
                                   test_dataprovider.parameter("key2", "value2"),
                                   test_dataprovider.parameter("key3", False),
                                   test_dataprovider.parameter("key4", test_enum.enum1))
        assertion.is_true(strcontains(n, "a-file-name"))
        assertion.is_true(strcontains(n, "key1"))
        assertion.is_true(strcontains(n, "1"))
        assertion.is_true(strcontains(n, "key2"))
        assertion.is_true(strcontains(n, "value2"))
        assertion.is_true(strcontains(n, "key3"))
        assertion.is_true(strcontains(n, "False"))
        assertion.is_true(strcontains(n, "key4"))
        assertion.is_true(strcontains(n, "enum1"))
        assertion.is_false(strcontains(n, "key5"))
    End Sub

    <test>
    Private Shared Sub name_without_parameters_test()
        Dim n As String = test_dataprovider.name("a-file-name")
        assertion.is_true(n.EndsWith("://a-file-name"))
        assertion.is_false(strcontains(n, "?"))
        assertion.is_false(strcontains(n, "&"))
    End Sub

    Private NotInheritable Class delegate_streamreader_dataloader
        Inherits streamreader_dataloader(Of String)

        Private ReadOnly handler As Func(Of StreamReader, ref(Of String), Boolean)

        Public Sub New(ByVal handler As Func(Of StreamReader, ref(Of String), Boolean),
                       Optional ByVal e As Encoding = Nothing)
            MyBase.New(e)
            Me.handler = handler
        End Sub

        Protected Overrides Function load(ByVal s As StreamReader, ByRef result As String) As Boolean
            Dim r As New ref(Of String)()
            Dim ok As Boolean = handler(s, r)
            result = +r
            Return ok
        End Function
    End Class

    <test>
    Private Shared Sub streamreader_dataloader_handles_null_failure_encoding_and_timeout()
        Dim read_all As New delegate_streamreader_dataloader(
            Function(ByVal sr As StreamReader, ByVal r As ref(Of String)) As Boolean
                r.set(sr.ReadToEnd())
                Return True
            End Function)

        Dim out As New ref(Of String)("sentinel")
        assertion.is_false(async_sync(read_all.load(Nothing, out)))
        assertion.equal(+out, "sentinel")
        assertion.is_false(async_sync(read_all.load(Nothing, Nothing)))

        Dim failing As New delegate_streamreader_dataloader(
            Function(ByVal sr As StreamReader, ByVal r As ref(Of String)) As Boolean
                r.set("mutated")
                Return False
            End Function)
        Dim fail_ms As New MemoryStream(Encoding.UTF8.GetBytes("ignored"))
        assertion.is_false(async_sync(failing.load(fail_ms, out)))
        assertion.equal(+out, "sentinel")
        assertion.is_false(fail_ms.CanRead)

        Dim ok_ms As New MemoryStream(Encoding.UTF8.GetBytes("hello-utf8"))
        assertion.is_true(async_sync(read_all.load(ok_ms, out)))
        assertion.equal(+out, "hello-utf8")
        assertion.is_false(ok_ms.CanRead)
        assertion.is_true(async_sync(read_all.load(New MemoryStream(Encoding.UTF8.GetBytes("discard")), Nothing)))

        Dim utf16_loader As New delegate_streamreader_dataloader(
            Function(ByVal sr As StreamReader, ByVal r As ref(Of String)) As Boolean
                r.set(sr.ReadToEnd())
                Return True
            End Function,
            Encoding.Unicode)
        Dim utf16_ms As New MemoryStream(Encoding.Unicode.GetBytes("hello-utf16"))
        assertion.is_true(async_sync(utf16_loader.load(utf16_ms, out)))
        assertion.equal(+out, "hello-utf16")
        assertion.is_false(utf16_ms.CanRead)

        Dim started As New signal_event()
        Dim gate As New signal_event()
        Dim done As New signal_event()
        Dim slow_loader As New delegate_streamreader_dataloader(
            Function(ByVal sr As StreamReader, ByVal r As ref(Of String)) As Boolean
                Try
                    started.mark()
                    gate.wait(seconds_to_milliseconds(10))
                    r.set(sr.ReadToEnd())
                    Return True
                Finally
                    done.mark()
                End Try
            End Function)
        Dim slow_ms As New MemoryStream(Encoding.UTF8.GetBytes("late-value"))
        out.set("sentinel")
        Dim ec As event_comb = slow_loader.load(slow_ms, out)
        Try
            assert_begin(ec)
            assertion.is_true(started.wait(seconds_to_milliseconds(10)))
            ec.cancellation_control.timeout(50)
            If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(10))) Then
                assertion.is_false(ec.end_result())
            End If
            assertion.equal(+out, "sentinel")
        Finally
            gate.mark()
            assertion.is_true(done.wait(seconds_to_milliseconds(10)))
        End Try
        assertion.equal(+out, "sentinel")
    End Sub

    Private Sub New()
    End Sub

    Private Enum test_enum
        enum1
        enum2
    End Enum

    Private NotInheritable Class test_dataprovider
        Inherits dataprovider(Of Byte)

        Private Sub New()
            MyBase.New(Nothing, Nothing, Nothing)
        End Sub

        Public Shared Shadows Function name(ByVal file As String, ByVal ParamArray p() As pair(Of String, Object)) As String
            Return dataprovider(Of Byte).name(GetType(test_dataprovider), file, p)
        End Function

        Public Shared Shadows Function parameter(ByVal name As String, ByVal value As Object) As pair(Of String, Object)
            Return dataprovider(Of Byte).parameter(name, value)
        End Function
    End Class
End Class
