
Imports System.IO
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.service.storage

<test>
Public NotInheritable Class virtdisk_bounds_test
    <test>
    Private Shared Sub zero_len_read_and_overflow_bounds()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim data() As Byte = {1, 2, 3, 4}
        assertion.is_true(async_sync(vd.write(uint64_0, CUInt(4), data)))

        Dim out_ref As New ref(Of Byte())()
        assertion.is_true(async_sync(vd.read(uint64_0, uint32_0, out_ref)))
        assertion.is_not_null(+out_ref)
        assertion.equal(array_size(+out_ref), uint32_0)

        Dim buff(3) As Byte
        assertion.is_false(async_sync(vd.read(max_uint64, uint32_1, buff, uint32_0)))
        assertion.is_false(async_sync(vd.read(uint64_0, max_uint32, buff, uint32_1)))
        assertion.is_false(async_sync(vd.read(max_uint64, uint32_1, out_ref)))
        assertion.is_false(async_sync(vd.write(uint64_0, max_uint32, buff, uint32_1)))
        assertion.is_false(async_sync(vd.write(max_uint64, uint32_1, buff, uint32_0)))
        assertion.is_false(async_sync(vd.fill(max_uint64)))
        assertion.is_false(async_sync(vd.fill(CULng(max_int64) + uint64_1)))
        assertion.is_false(async_sync(vd.drop(max_uint64)))
        assertion.equal(vd.size(), CULng(4))

        vd.Dispose()
        out_ref.clear()
        assertion.is_false(async_sync(vd.read(uint64_0, uint32_0, out_ref)))
        assertion.is_null(+out_ref)
    End Sub

    <test>
    Private Shared Sub close_is_idempotent_and_invalidates_shrink_to_fit()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        assertion.is_true(vd.valid())
        Dim data() As Byte = {1, 2, 3, 4}
        assertion.is_true(async_sync(vd.write(uint64_0, CUInt(4), data)))
        assertion.is_true(async_sync(vd.shrink_to_fit()))

        vd.close()
        assertion.is_false(vd.valid())
        assertion.equal(vd.size(), uint64_0)
        assertion.is_false(async_sync(vd.shrink_to_fit()))

        vd.Dispose()
        vd.close()
        assertion.is_false(vd.valid())
        assertion.is_false(async_sync(vd.shrink_to_fit()))
    End Sub

    <test>
    Private Shared Sub read_queued_behind_drop_or_clear_returns_false()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim big_buf(4095) As Byte
        Dim hold_buf(4095) As Byte
        Dim read_buf(63) As Byte
        For iter As Int32 = 0 To 9
            assertion.is_true(async_sync(vd.write(uint64_0, CUInt(big_buf.Length), big_buf)))
            Dim ec_hold As event_comb = vd.read(uint64_0, CUInt(hold_buf.Length), hold_buf)
            Dim ec_trunc As event_comb = If((iter And 1) = 0, vd.clear(), vd.drop(CUInt(16)))
            Dim ec_read As event_comb = vd.read(CUInt(32), CUInt(64), read_buf)
            assert_begin(ec_hold)
            assertion.is_true(sleep_wait_until(Function() ec_hold.pending() OrElse ec_hold.end(),
                                               1,
                                               seconds_to_milliseconds(5)))
            assert_begin(ec_trunc)
            assertion.is_true(sleep_wait_until(Function() ec_trunc.pending() OrElse ec_trunc.end(),
                                               1,
                                               seconds_to_milliseconds(5)))
            assert_begin(ec_read)
            If assertion.is_true(sleep_wait_until(Function() ec_hold.end() AndAlso
                                                             ec_trunc.end() AndAlso
                                                             ec_read.end(),
                                                  1,
                                                  seconds_to_milliseconds(5))) Then
                assertion.is_true(ec_hold.end_result())
                assertion.is_true(ec_trunc.end_result())
                assertion.is_false(ec_read.end_result())
            End If
        Next
        vd.Dispose()
    End Sub

    <test>
    Private Shared Sub concurrent_close_with_write_fill_drop_does_not_throw_or_leak_lock()
        Dim data(4095) As Byte
        For iter As Int32 = 0 To 63
            Dim vd As virtdisk = virtdisk.memory_virtdisk()
            assertion.is_true(async_sync(vd.write(uint64_0, CUInt(data.Length), data)))
            Dim ec_write As event_comb = vd.write(CUInt(1024), CUInt(data.Length), data)
            Dim ec_fill As event_comb = vd.fill(CUInt(8192))
            Dim ec_drop As event_comb = vd.drop(CUInt(512))
            assert_begin(ec_write)
            assert_begin(ec_fill)
            assert_begin(ec_drop)
            vd.close()
            assertion.is_true(sleep_wait_until(Function() ec_write.end() AndAlso
                                                          ec_fill.end() AndAlso
                                                          ec_drop.end(),
                                               1,
                                               seconds_to_milliseconds(5)))

            Dim ec_after As event_comb = vd.clear()
            assert_begin(ec_after)
            If assertion.is_true(sleep_wait_until(Function() ec_after.end(),
                                                  1,
                                                  seconds_to_milliseconds(5))) Then
                assertion.is_false(ec_after.end_result())
            End If
            vd.Dispose()
        Next
    End Sub

    <test>
    Private Shared Sub concurrent_read_and_truncate_does_not_throw_overflow()
        Dim data(255) As Byte
        Dim overflow_count As New atomic_int()
        Dim handler As error_event.r3EventHandler =
            Sub(ByVal et As error_type, ByVal msg As String)
                If Not msg Is Nothing AndAlso
                   msg.Contains("OverflowException") AndAlso
                   msg.Contains("virtdisk") Then
                    overflow_count.increment()
                End If
            End Sub
        AddHandler error_event.r3, handler
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Try
            Dim read_buf(63) As Byte
            For iter As Int32 = 0 To 127
                assertion.is_true(async_sync(vd.write(uint64_0, CUInt(data.Length), data)))
                Dim ec_trunc As event_comb = If((iter And 1) = 0, vd.clear(), vd.drop(CUInt(16)))
                Dim ec_read_buf As event_comb = vd.read(CUInt(32), CUInt(64), read_buf)
                Dim out_ref As New ref(Of Byte())()
                Dim ec_read_ref As event_comb = vd.read(CUInt(32), CUInt(64), out_ref)
                assert_begin(ec_trunc)
                assert_begin(ec_read_buf)
                assert_begin(ec_read_ref)
                If assertion.is_true(sleep_wait_until(Function() ec_trunc.end() AndAlso
                                                                 ec_read_buf.end() AndAlso
                                                                 ec_read_ref.end(),
                                                      1,
                                                      seconds_to_milliseconds(5))) Then
                    assertion.is_true(ec_trunc.end_result())
                    If ec_read_ref.end_result() Then
                        assertion.equal(array_size(+out_ref), CUInt(64))
                    End If
                End If
            Next
        Finally
            vd.Dispose()
            RemoveHandler error_event.r3, handler
        End Try
        assertion.equal(+overflow_count, 0)
    End Sub

    <test>
    Private Shared Sub zero_length_read_and_write_enforce_bounds()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Try
            assertion.is_true(async_sync(vd.write(0UL, 4UI, New Byte() {10, 20, 30, 40})))
            assertion.equal(vd.size(), 4UL)

            assertion.is_true(async_sync(vd.read(0UL, 0UI, New Byte() {1, 2}, 0UI)))
            assertion.is_true(async_sync(vd.read(4UL, 0UI, New Byte() {1, 2}, 2UI)))
            assertion.is_true(async_sync(vd.read(0UL, 0UI, Nothing, 0UI)))
            assertion.is_true(async_sync(vd.read(4UL, 0UI, Nothing, 0UI)))

            assertion.is_false(async_sync(vd.read(5UL, 0UI, New Byte() {1, 2}, 0UI)))
            assertion.is_false(async_sync(vd.read(0UL, 0UI, New Byte() {1, 2}, 3UI)))
            assertion.is_false(async_sync(vd.read(0UL, 0UI, Nothing, 1UI)))

            Dim sentinel() As Byte = {99}
            Dim out_r As New ref(Of Byte())(sentinel)
            assertion.is_false(async_sync(vd.read(5UL, 0UI, out_r)))
            assertion.reference_equal(+out_r, sentinel)

            assertion.is_true(async_sync(vd.read(4UL, 0UI, out_r)))
            assertion.is_not_null(+out_r)
            assertion.equal(array_size(+out_r), uint32_0)

            assertion.is_true(async_sync(vd.write(0UL, 0UI, New Byte() {1, 2}, 2UI)))
            assertion.is_true(async_sync(vd.write(4UL, 0UI, Nothing, 0UI)))
            assertion.is_true(async_sync(vd.write(CULng(max_int64), 0UI, Nothing, 0UI)))
            assertion.equal(vd.size(), 4UL)

            assertion.is_false(async_sync(vd.write(0UL, 0UI, New Byte() {1, 2}, 3UI)))
            assertion.is_false(async_sync(vd.write(0UL, 0UI, Nothing, 1UI)))
            assertion.is_false(async_sync(vd.write(CULng(max_int64) + 1UL, 0UI, Nothing, 0UI)))
        Finally
            vd.Dispose()
        End Try
    End Sub

    <test>
    Private Shared Sub cancelled_read_and_write_do_not_deadlock_lock()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Try
            assertion.is_true(async_sync(vd.write(0UL, 8UI, New Byte() {1, 2, 3, 4, 5, 6, 7, 8})))
            Dim l As ref(Of event_comb_lock) =
                DirectCast(GetType(virtdisk).GetField("l", BindingFlags.Instance Or BindingFlags.NonPublic).GetValue(vd),
                           ref(Of event_comb_lock))
            Dim entered As New signal_event()
            Dim release_hold As New signal_event()
            Dim hold_ec As event_comb = l.locked(Function() As event_comb
                                                     entered.mark()
                                                     Return New event_comb(Function() As Boolean
                                                                               Return waitfor(release_hold) AndAlso
                                                                                      goto_end()
                                                                           End Function)
                                                 End Function)
            Try
                assert_begin(hold_ec)
                assertion.is_true(entered.wait(5000))

                Dim read_buf(3) As Byte
                Dim queued_read As event_comb = vd.read(0UL, 4UI, read_buf, 0UI)
                Dim queued_write As event_comb = vd.write(0UL, 4UI, New Byte() {9, 8, 7, 6}, 0UI)
                assert_begin(queued_read)
                assert_begin(queued_write)
                assertion.is_true(sleep_wait_until(Function() queued_read.pending() AndAlso queued_write.pending(),
                                                   1,
                                                   5000))

                queued_read.cancel()
                queued_write.cancel()
                assertion.is_true(sleep_wait_until(Function() queued_read.end() AndAlso queued_write.end(), 1, 5000))
                assertion.is_false(queued_read.end_result())
                assertion.is_false(queued_write.end_result())
            Finally
                release_hold.mark()
                assertion.is_true(sleep_wait_until(Function() hold_ec.end(), 1, 5000))
            End Try

            Dim payload(127) As Byte
            Dim sink(127) As Byte
            For i As Int32 = 0 To 31
                Dim w_ec As event_comb = vd.write(0UL, 128UI, payload, 0UI)
                Dim r_ec As event_comb = vd.read(0UL, 8UI, sink, 0UI)
                Dim f_ec As event_comb = vd.fill(128UL)
                assert_begin(w_ec)
                assert_begin(r_ec)
                assert_begin(f_ec)
                w_ec.cancel()
                r_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() w_ec.end() AndAlso r_ec.end() AndAlso f_ec.end(),
                                                   1,
                                                   5000))
            Next

            Dim verify_write() As Byte = {41, 42, 43, 44}
            Dim verify_read(3) As Byte
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(vd.write(0UL, 4UI, verify_write, 0UI)))
                assertion.is_true(async_sync(vd.read(0UL, 4UI, verify_read, 0UI)))
                assertion.array_equal(verify_read, verify_write)
                assertion.is_true(async_sync(vd.fill(16UL)))
                assertion.more_or_equal(vd.size(), 16UL)
                assertion.is_true(async_sync(vd.drop(4UL)))
                assertion.equal(vd.size(), 4UL)
            End Using
        Finally
            vd.Dispose()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class virtdisk_test
    Inherits repeat_event_comb_case_wrapper

    Public Sub New()
        MyBase.New(New virtdisk_case(), If(isdebugbuild(), 1, 2) * 65536)
    End Sub

    ' Reserve multiple processors to limit concurrency since in-memory virtual disk allocations consume high RAM.
    Public Overrides Function reserved_processors() As Int16
        Return 4
    End Function

    Private Class virtdisk_case
        Inherits event_comb_case

        Private ReadOnly vd As virtdisk

        Public Sub New()
            vd = virtdisk.memory_virtdisk()
        End Sub

        Private Shared Sub rnd_data(ByRef start As UInt64, ByRef len As UInt32, ByRef buff() As Byte)
            start = rnd_int(0, 8192 * 8192 + 1)
            len = rnd_int(1024, 1024 * 16 + 1)
            buff = next_bytes(len)
        End Sub

        Public Overrides Function create() As event_comb
            Dim ec As event_comb = Nothing
            Dim start As UInt64 = 0
            Dim len As UInt32 = 0
            Dim buff() As Byte = Nothing
            Dim p As ref(Of Byte()) = Nothing
            Return New event_comb(Function() As Boolean
                                      rnd_data(start, len, buff)
                                      ec = vd.write(start, len, buff)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      assertion.is_true(ec.end_result())
                                      p = New ref(Of Byte())()
                                      ec = vd.read(start, len, p)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      assertion.is_true(ec.end_result())
                                      assertion.is_not_null(+p)
                                      assertion.equal(array_size(+p), len)
                                      assertion.equal(memcmp(+p, buff), 0)
                                      Return goto_end()
                                  End Function)
        End Function

        Public Overrides Function finish() As Boolean
            assertion.is_true(async_sync(vd.clear()))
            assertion.is_true(async_sync(vd.shrink_to_fit()))
            Return MyBase.finish()
        End Function
    End Class
End Class

<test>
Public NotInheritable Class virtdisk_wrapper_cancel_test
    Private NotInheritable Class counting_stream
        Inherits MemoryStream

        Public position_sets As Int32

        Public Overrides Property Position() As Int64
            Get
                Return MyBase.Position
            End Get
            Set(ByVal value As Int64)
                System.Threading.Interlocked.Increment(position_sets)
                MyBase.Position = value
            End Set
        End Property
    End Class

    Private Shared Function create_virtdisk(ByVal ms As MemoryStream) As virtdisk
        Return DirectCast(
            GetType(virtdisk).GetConstructor(
                BindingFlags.Instance Or BindingFlags.NonPublic,
                Nothing,
                New Type() {GetType(MemoryStream)},
                Nothing).Invoke(New Object() {ms}),
            virtdisk)
    End Function

    <test>
    Private Shared Sub read_and_write_wrappers_forward_cancel_and_timeout()
        Dim ms As New counting_stream()
        Dim vd As virtdisk = create_virtdisk(ms)
        Try
            Dim initial() As Byte = {1, 2, 3, 4}
            assertion.is_true(async_sync(vd.write(0UL, 4UI, initial)))
            Dim l As ref(Of event_comb_lock) =
                DirectCast(GetType(virtdisk).GetField("l", BindingFlags.Instance Or BindingFlags.NonPublic).GetValue(vd),
                           ref(Of event_comb_lock))
            Dim sentinel() As Byte = {&H99}

            For Each use_timeout As Boolean In {False, True}
                Dim entered As New signal_event()
                Dim release_hold As New signal_event()
                Dim hold_ec As event_comb = l.locked(
                    Function() As event_comb
                        entered.mark()
                        Return New event_comb(Function() As Boolean
                                                  Return waitfor(release_hold) AndAlso goto_end()
                                              End Function)
                    End Function)
                Dim buff() As Byte = {&HAA, &HBB, &HCC, &HDD}
                Dim out_ref As New ref(Of Byte())(sentinel)
                Dim before_pos As Int32 = 0
                Try
                    assert_begin(hold_ec)
                    assertion.is_true(entered.wait(5000))
                    before_pos = osi.root.lock.atomic.read(ms.position_sets)

                    Dim r_buf As event_comb = vd.read(0UL, buff, 1UI)
                    Dim r_ref As event_comb = vd.read(0UL, 4UI, out_ref)
                    Dim w_buf As event_comb = vd.write(0UL, New Byte() {9, 8, 7, 6}, 0UI)
                    assert_begin(r_buf)
                    assert_begin(r_ref)
                    assert_begin(w_buf)
                    assertion.is_true(sleep_wait_until(Function() r_buf.pending() AndAlso
                                                                  r_ref.pending() AndAlso
                                                                  w_buf.pending(),
                                                       1,
                                                       5000))
                    If use_timeout Then
                        r_buf.cancellation_control.timeout(30)
                        r_ref.cancellation_control.timeout(30)
                        w_buf.cancellation_control.timeout(30)
                    Else
                        r_buf.cancel()
                        r_ref.cancel()
                        w_buf.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() r_buf.end() AndAlso
                                                                  r_ref.end() AndAlso
                                                                  w_buf.end(),
                                                       1,
                                                       5000))
                    assertion.is_false(r_buf.end_result())
                    assertion.is_false(r_ref.end_result())
                    assertion.is_false(w_buf.end_result())
                Finally
                    release_hold.mark()
                    assertion.is_true(sleep_wait_until(Function() hold_ec.end(), 1, 5000))
                End Try
                sleep(20)
                assertion.equal(osi.root.lock.atomic.read(ms.position_sets), before_pos)
                assertion.array_equal(buff, New Byte() {&HAA, &HBB, &HCC, &HDD})
                assertion.reference_equal(+out_ref, sentinel)
            Next

            Dim verify_ref As New ref(Of Byte())()
            assertion.is_true(async_sync(vd.read(0UL, 4UI, verify_ref)))
            assertion.array_equal(+verify_ref, initial)

            Dim updated() As Byte = {11, 22, 33, 44}
            assertion.is_true(async_sync(vd.write(0UL, updated, 0UI)))
            Dim read_back(3) As Byte
            assertion.is_true(async_sync(vd.read(0UL, read_back, 0UI)))
            assertion.array_equal(read_back, updated)
        Finally
            vd.Dispose()
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
