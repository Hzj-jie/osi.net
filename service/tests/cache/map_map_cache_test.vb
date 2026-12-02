
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.cache

<test>
Public NotInheritable Class map_map_cache_test
    Private Const max_size As UInt64 = 4
    Private Shared ReadOnly retire_ticks As UInt64 = CULng(seconds_to_ticks(5))

    Private Shared Function create_cache(ByVal clock As mock_tick_clock,
                                         Optional ByVal size_limit As UInt64 = max_size,
                                         Optional ByVal expire_ticks As UInt64 = 0,
                                         Optional ByVal update_on_refer As Boolean = True) As icache(Of String, Byte())
        Dim ticks As UInt64 = If(expire_ticks = 0, retire_ticks, expire_ticks)
        Using thread_static_implementation_of(Of tick_clock).scoped_register(clock)
            Return map_map_cache(Of String, Byte())(size_limit, ticks, update_on_refer)
        End Using
    End Function

    <test>
    Private Shared Sub overwrite_updates_value_and_refreshes_ticks()
        Dim clock As New mock_tick_clock()
        Dim c As icache(Of String, Byte()) = create_cache(clock, update_on_refer:=False)
        Dim step_ticks As UInt64 = retire_ticks * 4UL \ 7UL

        c.set("k", New Byte() {1, 2})
        assertion.equal(c.size(), 1L)
        Dim got() As Byte = Nothing
        assertion.is_true(c.get("k", got))
        assertion.array_equal(got, New Byte() {1, 2})

        clock.advance_ticks(step_ticks)
        c.set("k", New Byte() {3, 4, 5})
        assertion.equal(c.size(), 1L)

        clock.advance_ticks(step_ticks)
        got = Nothing
        assertion.is_true(c.get("k", got))
        assertion.array_equal(got, New Byte() {3, 4, 5})

        clock.advance_ticks(step_ticks)
        assertion.is_false(c.get("k", got))
        assertion.is_true(c.empty())
    End Sub

    <test>
    Private Shared Sub get_refreshes_ticks_and_expires_stale_entries()
        Dim clock As New mock_tick_clock()
        Dim c As icache(Of String, Byte()) = create_cache(clock, update_on_refer:=True)
        Dim step_ticks As UInt64 = retire_ticks * 4UL \ 7UL

        c.set("a", New Byte() {1})
        c.set("b", New Byte() {2})

        clock.advance_ticks(step_ticks)
        Dim got() As Byte = Nothing
        assertion.is_true(c.get("b", got))
        assertion.array_equal(got, New Byte() {2})

        clock.advance_ticks(step_ticks)
        assertion.equal(c.size(), 2L)
        assertion.is_false(c.get("a", got))
        assertion.equal(c.size(), 1L)
        assertion.is_true(c.get("b", got))
        assertion.array_equal(got, New Byte() {2})

        clock.advance_ticks(retire_ticks)
        assertion.is_false(c.get("b", got))
        assertion.is_true(c.empty())
    End Sub

    <test>
    Private Shared Sub backward_clock_step_does_not_retire_entry()
        Dim clock As New mock_tick_clock()
        Dim c As icache(Of String, Byte()) = create_cache(clock)

        clock.set_ticks(retire_ticks * CULng(10))
        c.set("k", New Byte() {9, 8})

        clock.set_ticks(retire_ticks * CULng(5))
        Dim got() As Byte = Nothing
        assertion.is_true(c.get("k", got))
        assertion.array_equal(got, New Byte() {9, 8})

        clock.set_ticks(uint64_0)
        got = Nothing
        assertion.is_true(c.get("k", got))
        assertion.array_equal(got, New Byte() {9, 8})

        clock.advance_ticks(retire_ticks)
        assertion.is_false(c.get("k", got))
        assertion.is_true(c.empty())
    End Sub

    <test>
    Private Shared Sub null_key_and_max_tick_eviction()
        Dim clock As New mock_tick_clock()
        Dim c As icache(Of String, Byte()) = create_cache(clock)

        c.set(Nothing, New Byte() {1, 2, 3})
        assertion.is_true(c.have(Nothing))
        Dim got() As Byte = Nothing
        assertion.is_true(c.get(Nothing, got))
        assertion.array_equal(got, New Byte() {1, 2, 3})

        clock.advance_ticks(1)
        For i As Int32 = 0 To CInt(max_size) - 1
            c.set(strcat("k", i), New Byte() {CByte(i)})
        Next
        assertion.equal(c.size(), CLng(max_size))
        assertion.is_false(c.have(Nothing))
        For i As Int32 = 0 To CInt(max_size) - 1
            assertion.is_true(c.have(strcat("k", i)))
        Next

        c.clear()
        clock.set_ticks(max_uint64)
        c.set(Nothing, New Byte() {7})
        For i As Int32 = 0 To CInt(max_size) - 1
            c.set(strcat("m", i), New Byte() {CByte(i)})
        Next
        assertion.equal(c.size(), CLng(max_size))
        assertion.is_false(c.have(Nothing))
    End Sub

    Private Sub New()
    End Sub
End Class
