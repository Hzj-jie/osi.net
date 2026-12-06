
Imports System.IO
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public Class disposable_test
    Inherits [case]

    Private Class test_class
    End Class

    Private Class test_text_writer
        Inherits TextWriter

        Public Overrides ReadOnly Property Encoding() As Encoding
            Get
                Return Encoding.Unicode()
            End Get
        End Property
    End Class

    Private Shared Function default_case() As Boolean
        assertion.is_not_null(disposable(Of Stream).D())
        assertion.is_not_null(disposable(Of MemoryStream).D())
        assertion.is_not_null(disposable(Of ManualResetEvent).D())
        assertion.is_not_null(disposable(Of AutoResetEvent).D())
        assertion.is_not_null(disposable(Of TcpClient).D())
        assertion.is_not_null(disposable(Of UdpClient).D())
        assertion.is_not_null(disposable(Of TextWriter).D())
        assertion.is_not_null(disposable(Of IDisposable).D())
        Return True
    End Function

    Private Shared Function register_case() As Boolean
        assertion.is_not_null(disposable(Of test_text_writer).D())
        Dim c As Int32 = 0
        disposable.register(Sub(x As test_text_writer)
                                c += 1
                                If assertion.is_not_null(x) Then
                                    assert(close_writer(x))
                                End If
                            End Sub)
        disposable.dispose(New test_text_writer())
        assertion.equal(c, 1)
        disposable.dispose(New test_text_writer())
        assertion.equal(c, 2)
        disposable(Of test_text_writer).unregister()
        disposable.dispose(New test_text_writer())
        assertion.equal(c, 2)
        Return True
    End Function

    Private Interface test_interface
    End Interface

    Private Class test_class(Of T)
        Implements test_interface
    End Class

    Private Shared ReadOnly disposed_interfaces As New vector(Of test_interface)()

    Private Interface custom_disposable_interface
        Inherits IDisposable

        Sub mark_custom_disposed()
    End Interface

    Private NotInheritable Class custom_disposable_impl
        Implements custom_disposable_interface

        Public custom_disposed As Boolean
        Public idisposable_disposed As Boolean

        Public Sub mark_custom_disposed() Implements custom_disposable_interface.mark_custom_disposed
            custom_disposed = True
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            idisposable_disposed = True
        End Sub
    End Class

    Private NotInheritable Class dual_interface_impl
        Implements test_interface, IDisposable

        Public idisposable_disposed As Boolean

        Public Sub Dispose() Implements IDisposable.Dispose
            idisposable_disposed = True
        End Sub
    End Class

    Private Class custom_stream_base
        Inherits MemoryStream

        Public custom_disposed As Boolean
        Public stream_disposed As Boolean

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            stream_disposed = True
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Private NotInheritable Class custom_stream_child
        Inherits custom_stream_base
    End Class

    Private NotInheritable Class plain_disposable_impl
        Implements IDisposable

        Public idisposable_disposed As Boolean

        Public Sub Dispose() Implements IDisposable.Dispose
            idisposable_disposed = True
        End Sub
    End Class

    Shared Sub New()
        disposable.register(GetType(test_interface),
                            Sub(ByVal i As Object)
                                Dim t As test_interface = Nothing
                                assertion.is_true(direct_cast(i, t))
                                disposed_interfaces.emplace_back(t)
                            End Sub)
        disposable.register_base_type(Sub(ByVal x As custom_disposable_interface)
                                          If Not x Is Nothing Then
                                              x.mark_custom_disposed()
                                          End If
                                      End Sub)
        disposable.register_base_type(Sub(ByVal x As custom_stream_base)
                                          If Not x Is Nothing Then
                                              x.custom_disposed = True
                                          End If
                                      End Sub)
    End Sub

    Private Shared Function register_type_case() As Boolean
        disposed_interfaces.clear()
        Dim a As New test_class(Of Int32)()
        Dim b As New test_class(Of Int64)()
        Dim c As New test_class(Of Boolean)()
        disposable.dispose(a)
        disposable.dispose(b)
        disposable.dispose(c)

        If assertion.equal(disposed_interfaces.size(), CUInt(3)) Then
            assertion.equal(object_compare(a, disposed_interfaces(0)), 0)
            assertion.equal(object_compare(b, disposed_interfaces(1)), 0)
            assertion.equal(object_compare(c, disposed_interfaces(2)), 0)
        End If
        Return True
    End Function

    Private NotInheritable Class tracking_stream
        Inherits MemoryStream

        Private ReadOnly writable As Boolean
        Private ReadOnly throw_on_flush As Boolean
        Public flush_called As Boolean
        Public close_called As Boolean
        Public dispose_called As Boolean

        Public Sub New(ByVal writable As Boolean, ByVal throw_on_flush As Boolean)
            Me.writable = writable
            Me.throw_on_flush = throw_on_flush
        End Sub

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return writable
            End Get
        End Property

        Public Overrides Sub Flush()
            flush_called = True
            If throw_on_flush Then
                Throw New InvalidOperationException("flush failed")
            End If
            MyBase.Flush()
        End Sub

        Public Overrides Sub Close()
            close_called = True
            MyBase.Close()
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            dispose_called = True
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Private Shared Function stream_dispose_case() As Boolean
        Dim path As String = IO.Path.Combine(IO.Path.GetTempPath(),
                                             strcat("osi_disposable_test_", Guid.NewGuid().ToString("N"), ".tmp"))
        Try
            Dim fs As New FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None)
            fs.WriteByte(42)
            disposable.dispose(fs)
            assertion.is_false(fs.CanWrite())
            disposable.dispose(fs)
        Finally
            If File.Exists(path) Then
                File.Delete(path)
            End If
        End Try

        Dim throwing As New tracking_stream(writable:=True, throw_on_flush:=True)
        Dim threw As Boolean = False
        Try
            disposable.dispose(throwing)
        Catch ex As InvalidOperationException
            threw = True
        End Try
        assertion.is_true(threw)
        assertion.is_true(throwing.flush_called)
        assertion.is_true(throwing.close_called)
        assertion.is_true(throwing.dispose_called)

        Dim ro As New tracking_stream(writable:=False, throw_on_flush:=True)
        disposable.dispose(ro)
        assertion.is_false(ro.flush_called)
        assertion.is_true(ro.close_called)
        assertion.is_true(ro.dispose_called)
        Return True
    End Function

    Private Shared Function register_precedence_case() As Boolean
        Dim cd As New custom_disposable_impl()
        disposable.dispose(cd)
        assertion.is_true(cd.custom_disposed)
        assertion.is_false(cd.idisposable_disposed)

        disposed_interfaces.clear()
        Dim di As New dual_interface_impl()
        disposable.dispose(di)
        If assertion.equal(disposed_interfaces.size(), CUInt(1)) Then
            assertion.equal(object_compare(di, disposed_interfaces(0)), 0)
        End If
        assertion.is_false(di.idisposable_disposed)

        Dim cs As New custom_stream_child()
        disposable.dispose(cs)
        assertion.is_true(cs.custom_disposed)
        assertion.is_false(cs.stream_disposed)
        cs.Dispose()

        Dim pd As New plain_disposable_impl()
        disposable.dispose(pd)
        assertion.is_true(pd.idisposable_disposed)

        Dim ms As New MemoryStream()
        disposable.dispose(ms)
        assertion.is_false(ms.CanWrite())
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return default_case() AndAlso
               register_case() AndAlso
               register_type_case() AndAlso
               stream_dispose_case() AndAlso
               register_precedence_case()
    End Function
End Class
