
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

    Private NotInheritable Class trackable_memory_stream
        Inherits MemoryStream

        Public ReadOnly disposed_event As New signal_event()
        Public ReadOnly dispose_calls As New atomic_int()

        Public Sub New(ByVal data() As Byte)
            MyBase.New(data)
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            MyBase.Dispose(disposing)
            dispose_calls.increment()
            disposed_event.mark()
        End Sub
    End Class

    Private NotInheritable Class delegate_stream_dataloader
        Inherits stream_dataloader(Of String)

        Private ReadOnly opener As Func(Of String, Stream)
        Private ReadOnly loader As Func(Of Stream, ref(Of String), event_comb)

        Public Sub New(ByVal opener As Func(Of String, Stream),
                       ByVal loader As Func(Of Stream, ref(Of String), event_comb))
            Me.opener = opener
            Me.loader = loader
        End Sub

        Protected Overrides Function create(ByVal localfile As String) As Stream
            Return opener(localfile)
        End Function

        Protected Overrides Function load(ByVal s As Stream, ByVal result As ref(Of String)) As event_comb
            Return loader(s, result)
        End Function
    End Class

    <test>
    Private Shared Sub stream_dataloader_disposes_stream_and_stages_result_on_failure_and_cancel()
        Dim ok_stream As New trackable_memory_stream(Encoding.UTF8.GetBytes("ok-payload"))
        Dim ok_loader As New delegate_stream_dataloader(
            Function(ByVal f As String) As Stream
                Return ok_stream
            End Function,
            Function(ByVal s As Stream, ByVal r As ref(Of String)) As event_comb
                Return sync_async(Sub()
                                      Using sr As New StreamReader(s, Encoding.UTF8, True, 1024, True)
                                          r.set(sr.ReadToEnd())
                                      End Using
                                  End Sub)
            End Function)
        Dim out As New ref(Of String)("sentinel")
        assertion.is_true(async_sync(ok_loader.load("ignored", out)))
        assertion.equal(+out, "ok-payload")
        assertion.is_true(ok_stream.disposed_event.marked())
        assertion.is_false(ok_stream.CanRead)

        Dim null_out_stream As New trackable_memory_stream(Encoding.UTF8.GetBytes("discard"))
        Dim null_out_loader As New delegate_stream_dataloader(
            Function(ByVal f As String) As Stream
                Return null_out_stream
            End Function,
            Function(ByVal s As Stream, ByVal r As ref(Of String)) As event_comb
                Return sync_async(Sub()
                                      r.set("ignored")
                                  End Sub)
            End Function)
        assertion.is_true(async_sync(null_out_loader.load("ignored", Nothing)))
        assertion.is_true(null_out_stream.disposed_event.marked())

        Dim fail_stream As New trackable_memory_stream(Encoding.UTF8.GetBytes("fail"))
        Dim fail_loader As New delegate_stream_dataloader(
            Function(ByVal f As String) As Stream
                Return fail_stream
            End Function,
            Function(ByVal s As Stream, ByVal r As ref(Of String)) As event_comb
                Return sync_async(Function() As Boolean
                                      r.set("mutated")
                                      Return False
                                  End Function)
            End Function)
        out.set("sentinel")
        assertion.is_false(async_sync(fail_loader.load("ignored", out)))
        assertion.equal(+out, "sentinel")
        assertion.is_true(fail_stream.disposed_event.marked())
        assertion.is_false(fail_stream.CanRead)

        Dim started As New signal_event()
        Dim allow As New signal_event()
        Dim slow_stream As New trackable_memory_stream(Encoding.UTF8.GetBytes("late"))
        Dim slow_loader As New delegate_stream_dataloader(
            Function(ByVal f As String) As Stream
                Return slow_stream
            End Function,
            Function(ByVal s As Stream, ByVal r As ref(Of String)) As event_comb
                Return New event_comb(Function() As Boolean
                                          started.mark()
                                          Return waitfor(allow) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Using sr As New StreamReader(s, Encoding.UTF8, True, 1024, True)
                                              r.set(sr.ReadToEnd())
                                          End Using
                                          Return goto_end()
                                      End Function)
            End Function)
        out.set("sentinel")
        Dim ec As event_comb = slow_loader.load("ignored", out)
        Try
            assert_begin(ec)
            assertion.is_true(started.wait(5000))
            ec.cancel()
            If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000)) Then
                assertion.is_false(ec.end_result())
            End If
            assertion.is_false(slow_stream.disposed_event.marked())
            assertion.equal(+out, "sentinel")
        Finally
            allow.mark()
            assertion.is_true(slow_stream.disposed_event.wait(5000))
            sleep(20)
        End Try
        assertion.equal(+out, "sentinel")
        assertion.is_false(slow_stream.CanRead)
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
