
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class stream_aggregators_test
    <test>
    Private Shared Sub min_case()
        assertion.equal(streams.of(1, 2, 3).aggregate(stream(Of Int32).aggregators.min), 1)
        assertion.equal(streams.of(1).aggregate(stream(Of Int32).aggregators.min), 1)
        assertion.equal(streams.of(-1, 2, 3).aggregate(stream(Of Int32).aggregators.min), -1)
        assertion.equal(streams.of(-1).aggregate(stream(Of Int32).aggregators.min), -1)
    End Sub

    <test>
    Private Shared Sub max_case()
        assertion.equal(streams.of(1, 2, 3).aggregate(stream(Of Int32).aggregators.max), 3)
        assertion.equal(streams.of(3).aggregate(stream(Of Int32).aggregators.max), 3)
        assertion.equal(streams.of(-1, -2, -3).aggregate(stream(Of Int32).aggregators.max), -1)
        assertion.equal(streams.of(-1).aggregate(stream(Of Int32).aggregators.max), -1)
    End Sub

    <test>
    Private Shared Sub sum_case()
        assertion.equal(streams.of(1, 2, 3).aggregate(stream(Of Int32).aggregators.sum), 6)
        assertion.equal(streams.of(-1).aggregate(stream(Of Int32).aggregators.sum), -1)
    End Sub

    <test>
    Private Shared Sub double_average_case()
        assertion.equal(streams.of(Of Double)(1, 2, 3).aggregate(double_stream.aggregators.average()), 2)
        assertion.equal(
            streams.of(Of Double)(Double.MaxValue, Double.MaxValue).aggregate(double_stream.aggregators.average()),
            Double.MaxValue)
        assertion.equal(
            streams.of(Of Double)(1.0E+308, 1.0E+308, 1.0E+308).aggregate(double_stream.aggregators.average()),
            1.0E+308)
        assertion.equal(
            streams.of(Of Double)(-Double.MaxValue, -Double.MaxValue).aggregate(double_stream.aggregators.average()),
            -Double.MaxValue)
        assertion.equal(
            streams.of(Of Double)(-Double.MaxValue, Double.MaxValue).aggregate(double_stream.aggregators.average()),
            0.0)
        assertion.equal(
            streams.of(Of Double)(Double.PositiveInfinity, Double.PositiveInfinity).
                    aggregate(double_stream.aggregators.average()),
            Double.PositiveInfinity)
        assertion.equal(
            streams.of(Of Double)(Double.NegativeInfinity, Double.NegativeInfinity).
                    aggregate(double_stream.aggregators.average()),
            Double.NegativeInfinity)
        assertion.equal(
            streams.of(Of Double)(Double.PositiveInfinity, 1.0).aggregate(double_stream.aggregators.average()),
            Double.PositiveInfinity)
        assertion.equal(
            streams.of(Of Double)(Double.NegativeInfinity, 1.0).aggregate(double_stream.aggregators.average()),
            Double.NegativeInfinity)
        assertion.is_true(Double.IsNaN(
            streams.of(Of Double)(Double.PositiveInfinity, Double.NegativeInfinity).
                    aggregate(double_stream.aggregators.average())))
        assertion.is_true(Double.IsNaN(
            streams.of(Of Double)(Double.NaN, 1.0).aggregate(double_stream.aggregators.average())))
    End Sub

    <test>
    Private Shared Sub bool_all_true_case()
        assertion.is_true(streams.of(True, True, True).aggregate(bool_stream.aggregators.all_true))
        assertion.is_false(streams.of(False, True, True).aggregate(bool_stream.aggregators.all_true))
        assertion.is_false(streams.of(True, False, True).aggregate(bool_stream.aggregators.all_true))
        assertion.is_false(streams.of(True, True, False).aggregate(bool_stream.aggregators.all_true))
    End Sub

    <test>
    Private Shared Sub collectors_to_str_preserves_separators_for_empty_and_null_elements()
        assertion.equal(streams.of("", "a").collect_by(stream(Of String).collectors.to_str()).ToString(), ", a")
        assertion.equal(streams.of(DirectCast(Nothing, String), "a").
                            collect_by(stream(Of String).collectors.to_str()).
                            ToString(),
                        ", a")
        assertion.equal(streams.of("", "").collect_by(stream(Of String).collectors.to_str()).ToString(), ", ")
        assertion.equal(streams.of("", "", "x").collect_by(stream(Of String).collectors.to_str()).ToString(), ", , x")
        assertion.equal(streams.of("a", "b").collect_by(stream(Of String).collectors.to_str()).ToString(), "a, b")
        assertion.equal(streams.of("", "a", "b").collect_by(stream(Of String).collectors.to_str(",")).ToString(), ",a,b")
    End Sub

    <test>
    Private Shared Sub range_closed_bounds_and_invalid_inputs()
        assertion.equal(streams.range_closed(max_int32 - 2, max_int32).collect_to(Of vector(Of Int32))(),
                        vector.emplace_of(max_int32 - 2, max_int32 - 1, max_int32))
        assertion.equal(streams.range_closed(max_int32, max_int32).collect_to(Of vector(Of Int32))(),
                        vector.emplace_of(max_int32))
        assertion.equal(streams.range_closed(CUInt(max_int32 - 1), CUInt(max_int32)).collect_to(Of vector(Of Int32))(),
                        vector.emplace_of(max_int32 - 1, max_int32))
        assertion.equal(streams.range_closed(CUInt(max_int32), CUInt(max_int32)).collect_to(Of vector(Of Int32))(),
                        vector.emplace_of(max_int32))
        assertion.equal(streams.range_closed(min_int32, min_int32 + 1).collect_to(Of vector(Of Int32))(),
                        vector.emplace_of(min_int32, min_int32 + 1))

        assertion.death(Sub()
                            streams.range_closed(5, 4)
                        End Sub)
        assertion.death(Sub()
                            streams.range_closed(5UI, 4UI)
                        End Sub)
        assertion.death(Sub()
                            streams.range_closed(CUInt(max_int32) + uint32_1, CUInt(max_int32) + uint32_1)
                        End Sub)
        assertion.death(Sub()
                            streams.range_closed(0UI, CUInt(max_int32) + uint32_1)
                        End Sub)
        assertion.death(Sub()
                            streams.range_closed(max_uint32, max_uint32)
                        End Sub)
    End Sub

    Private Sub New()
    End Sub
End Class
