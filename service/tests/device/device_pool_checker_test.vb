
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.device

Public Class device_pool_checker_test
    Inherits [case]

    Public Overrides Function reserved_processors() As Int16
        Return 2
    End Function

    Public Overrides Function run() As Boolean
        Const ms As Int64 = 2000
        Const size As UInt32 = 1024
        Using New process_realtime()
            Dim e As imanual_device_exporter(Of Int32) = New manual_device_exporter(Of Int32)()
            Dim p As manual_pre_generated_device_pool(Of Int32) = manual_pre_generated_device_pool.[New](e)
            Dim called As New atomic_uint()
            Dim valid As Boolean = True
            For i As Int32 = 0 To CInt(size) - 1
                Dim j As Int32 = i
                e.inject(i.make_device(validator:=Function(x As Int32) As Boolean
                                                      Return valid
                                                  End Function,
                                       checker:=Sub(x As Int32)
                                                    assertion.equal(x, j)
                                                    called.increment()
                                                End Sub))
            Next
            assertion.equal(p.free_count(), size)
            assertion.is_true(p.attach_checker(ms))
            assertion.happening(Function() As Boolean
                                    Return (+called) = (size << 1)
                                End Function)
            assertion.is_true(p.clear_checker())
            assertion.not_happening_in(Function() As Boolean
                                           Return (+called) <> (size << 1)
                                       End Function,
                                       CUInt(ms + (ms >> 1)))

            valid = False
            assertion.equal(+called, size << 1)
            assertion.equal(p.free_count(), size)
            assertion.is_true(p.attach_checker(ms))
            assertion.happening(Function() As Boolean
                                    Return p.free_count() = uint32_0
                                End Function)
            assertion.equal(+called, size << 1)
            assertion.is_true(p.clear_checker())

            For i As Int32 = 0 To CInt(size) - 1
                e.inject(i.make_device(checker:=Sub(x As Int32)
                                                    called.increment()
                                                End Sub))
            Next
            called.exchange(uint32_0)
            assertion.is_true(p.attach_checker(ms))
            assertion.happening(Function() As Boolean
                                    Return (+called) = (size << 1)
                                End Function)
            p.close()
            assertion.not_happening_in(Function() As Boolean
                                           Return (+called) <> (size << 1)
                                       End Function,
                                       CUInt(ms + (ms >> 1)))
        End Using

        Return True
    End Function
End Class

<test>
Public NotInheritable Class device_pool_checker_stop_test
    <test>
    Private Shared Sub clear_and_close_stop_long_interval_checker_without_leaks()
        Const long_interval_ms As Int64 = 60 * second_milli
        Dim e As imanual_device_exporter(Of Int32) = New manual_device_exporter(Of Int32)()
        Dim p As manual_pre_generated_device_pool(Of Int32) = manual_pre_generated_device_pool.[New](e)
        Dim called As New atomic_uint()
        e.inject(1.make_device(checker:=Sub(ByVal x As Int32)
                                            called.increment()
                                        End Sub))
        Try
            assertion.is_true(p.attach_checker(long_interval_ms))
            assertion.happening(Function() As Boolean
                                    Return (+called) = uint32_1
                                End Function)
            assertion.is_false(p.attach_checker(long_interval_ms))
            assertion.is_true(p.clear_checker())
            assertion.not_happening_in(Function() As Boolean
                                           Return (+called) <> uint32_1
                                       End Function,
                                       CUInt(200))

            assertion.is_true(p.attach_checker(long_interval_ms))
            assertion.happening(Function() As Boolean
                                    Return (+called) = CUInt(2)
                                End Function)
            p.close()
            assertion.not_happening_in(Function() As Boolean
                                           Return (+called) <> CUInt(2)
                                       End Function,
                                       CUInt(200))
        Finally
            p.close()
        End Try

        Dim disabled_called As New atomic_uint()
        Dim disabled As singleton_device_pool(Of Int32) =
            singleton_device_pool.[New](2.make_device(checker:=Sub(ByVal x As Int32)
                                                                   disabled_called.increment()
                                                               End Sub))
        Try
            assertion.is_false(disabled.attach_checker(long_interval_ms))
            assertion.not_happening_in(Function() As Boolean
                                           Return (+disabled_called) <> uint32_0
                                       End Function,
                                       CUInt(200))
        Finally
            disabled.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
