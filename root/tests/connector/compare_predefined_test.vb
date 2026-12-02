
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt

Public Class compare_predefined_test
    Inherits [case]

    Private Shared Function value_type_with_null(Of T, T2)() As Boolean
        Dim x As T = Nothing
        Dim y As T2 = Nothing
        Dim r As Int32 = 0
        assertion.is_true(compare(x, y, r))
        assertion.equal(r, 0)
        Return True
    End Function

    Private Shared Function value_type_with_null() As Boolean
        Return value_type_with_null(Of Int32, Int32)() AndAlso
               value_type_with_null(Of Int32, Int16)() AndAlso
               value_type_with_null(Of Int64, Int16)() AndAlso
               value_type_with_null(Of Boolean, Boolean)()
    End Function

    Private Structure s
    End Structure

    Private Shared Function value_type_object_compare() As Boolean
        assertion.is_false(object_compare(1, 1, 0))
        assertion.is_false(object_compare(1.0, 1.0, 0))
        assertion.is_false(object_compare(True, True, 0))
        assertion.is_false(object_compare(New s(), New s(), 0))
        assertion.is_false(object_comparable("", 0))
        assertion.is_false(object_compare("", 0, 0))

        assertion.is_true(object_compare(0, Nothing, 0))
        assertion.more(object_compare(-1, Nothing), 0)
        assertion.is_true(object_compare(True, Nothing, 0))
        assertion.more(object_compare(False, Nothing), 0)
        assertion.is_true(object_compare("", Nothing, 0))
        assertion.more(object_compare("", Nothing), 0)
        Return True
    End Function

    Private Shared Function value_with_reference_compare() As Boolean
        Dim obj As Object = 1
        assertion.is_false(object_compare(1, obj, 0))
        Return True
    End Function

    Private Shared Function nullable_compare() As Boolean
        Dim i As Int32? = 100
        assertion.equal(compare(i, 100), 0)
        assertion.is_false(compare(i, 100.0, 0))
        i = Nothing
        assertion.not_equal(compare(i, 100), 0)
        Return True
    End Function

    Private Shared Function int32_to_int64() As Boolean
        Dim r As Int32 = 0
        assertion.is_true(compare(max_int32, max_int64, r))
        assertion.less(r, 0)
        assertion.is_true(compare(max_int32, CLng(max_int32), r))
        assertion.equal(r, 0)
        assertion.is_true(compare(min_int32, min_int64, r))
        assertion.more(r, 0)
        Return True
    End Function

    Private Shared Function array_compare() As Boolean
        Dim x() As Int32 = {1, 2, 3}
        Dim y() As Int32 = {4, 5, 6}
        Dim r As Int32 = 0
        ' TODO: Make this test passs, support array in compare().
        ' assertion.is_true(compare(x, y, r))
        ' assertion.less(r, 0)
        assertion.is_true(compare(x, x, r))
        assertion.equal(r, 0)
        assertion.is_true(compare(y, y, r))
        assertion.equal(r, 0)
        Return True
    End Function

    Private Shared Function numeric_cross_type_compare() As Boolean
        Dim ones() As Object = {CSByte(1), CByte(1), CShort(1), CUShort(1), CInt(1), CUInt(1),
                                CLng(1), CULng(1), 1.0F, 1.0, 1D}
        Dim twos() As Object = {CSByte(2), CByte(2), CShort(2), CUShort(2), CInt(2), CUInt(2),
                                CLng(2), CULng(2), 2.0F, 2.0, 2D}
        For i As Int32 = 0 To ones.Length - 1
            For j As Int32 = 0 To ones.Length - 1
                If i <> j Then
                    Dim r As Int32 = 0
                    assertion.is_true(compare(ones(i), ones(j), r))
                    assertion.equal(r, 0)
                    assertion.is_true(compare(ones(i), twos(j), r))
                    assertion.less(r, 0)
                    assertion.is_true(compare(twos(i), ones(j), r))
                    assertion.more(r, 0)
                End If
            Next
        Next

        assertion.less(compare(CSByte(-1), 0UI), 0)
        assertion.more(compare(0UI, CSByte(-1)), 0)
        assertion.less(compare(CSByte(-128), UInt32.MaxValue), 0)
        assertion.more(compare(UInt32.MaxValue, CSByte(-128)), 0)
        assertion.equal(compare(CSByte(127), 127UI), 0)
        assertion.equal(compare(127UI, CSByte(127)), 0)
        assertion.less(compare(CSByte(127), UInt32.MaxValue), 0)

        assertion.less(compare(Double.NaN, 0D), 0)
        assertion.more(compare(0D, Double.NaN), 0)
        assertion.less(compare(Single.NaN, 0D), 0)
        assertion.more(compare(0D, Single.NaN), 0)
        assertion.less(compare(Double.NaN, Decimal.MinValue), 0)

        assertion.more(compare(Double.PositiveInfinity, Decimal.MaxValue), 0)
        assertion.less(compare(Decimal.MaxValue, Double.PositiveInfinity), 0)
        assertion.less(compare(Double.NegativeInfinity, Decimal.MinValue), 0)
        assertion.more(compare(Decimal.MinValue, Double.NegativeInfinity), 0)
        assertion.more(compare(Single.PositiveInfinity, Decimal.MaxValue), 0)
        assertion.less(compare(Single.NegativeInfinity, Decimal.MinValue), 0)

        assertion.equal(compare(0.0, 0D), 0)
        assertion.equal(compare(-0.0, 0D), 0)
        assertion.equal(compare(0.0F, 0D), 0)
        assertion.equal(compare(-0.0F, 0D), 0)
        assertion.less(compare(0.0, 1D), 0)
        assertion.more(compare(0.0, -1D), 0)
        assertion.more(compare(1.0, 0D), 0)
        assertion.less(compare(-1.0, 0D), 0)

        assertion.more(compare(79228162514264337593543950336.0, Decimal.MaxValue), 0)
        assertion.less(compare(-79228162514264337593543950336.0, Decimal.MinValue), 0)
        assertion.less(compare(79228162514264328797450928128.0, Decimal.MaxValue), 0)
        assertion.equal(compare(79228162514264328797450928128.0, 79228162514264328797450928128D), 0)
        assertion.more(compare(79228162514264328797450928128.0, 79228162514264328797450928127D), 0)
        assertion.more(compare(-79228162514264328797450928128.0, Decimal.MinValue), 0)
        assertion.equal(compare(-79228162514264328797450928128.0, -79228162514264328797450928128D), 0)

        assertion.equal(compare(9007199254740991.0, 9007199254740991D), 0)
        assertion.more(compare(9007199254740991.0, 9007199254740990D), 0)
        assertion.equal(compare(-9007199254740991.0, -9007199254740991D), 0)
        assertion.less(compare(-9007199254740991.0, -9007199254740990D), 0)

        Dim one_plus_ulp As Double = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1.0) + 1L)
        assertion.more(compare(one_plus_ulp, 1D), 0)
        assertion.less(compare(1D, one_plus_ulp), 0)

        assertion.more(compare(0.1, 0.1D), 0)
        assertion.less(compare(0.1D, 0.1), 0)
        assertion.more(compare(0.1F, 0.1D), 0)
        assertion.less(compare(0.1D, 0.1F), 0)
        assertion.less(compare(0.3, 0.3D), 0)
        assertion.more(compare(0.3D, 0.3), 0)
        assertion.equal(compare(0.5, 0.5D), 0)
        assertion.equal(compare(0.5F, 0.5D), 0)
        assertion.less(compare(0.5, 0.5000000000000000000000000001D), 0)
        assertion.less(compare(-0.1, -0.1D), 0)

        assertion.less(compare(Double.Epsilon, 0.0000000000000000000000000001D), 0)
        assertion.less(compare(Single.Epsilon, 0.0000000000000000000000000001D), 0)
        assertion.less(compare(Math.Pow(2.0, -70), 0.000000000000000000001D), 0)
        assertion.less(compare(Math.Pow(2.0, -100), 0.0000000000000000000000000001D), 0)
        assertion.more(compare(Math.Pow(2.0, -93), 0.0000000000000000000000000001D), 0)
        Return True
    End Function

    Private Shared Function int_float_precision_compare() As Boolean
        ' (Int32, Single)
        assertion.equal(compare(16777216, 16777216.0F), 0)
        assertion.equal(compare(16777216.0F, 16777216), 0)
        assertion.more(compare(16777217, 16777216.0F), 0)
        assertion.less(compare(16777216.0F, 16777217), 0)
        assertion.less(compare(-16777217, -16777216.0F), 0)
        assertion.more(compare(-16777216.0F, -16777217), 0)
        assertion.less(compare(Int32.MaxValue, 2147483648.0F), 0)
        assertion.more(compare(2147483648.0F, Int32.MaxValue), 0)
        assertion.equal(compare(Int32.MinValue, -2147483648.0F), 0)
        assertion.equal(compare(-2147483648.0F, Int32.MinValue), 0)
        assertion.less(compare(0, Single.PositiveInfinity), 0)
        assertion.more(compare(Single.PositiveInfinity, 0), 0)
        assertion.more(compare(0, Single.NegativeInfinity), 0)
        assertion.less(compare(Single.NegativeInfinity, 0), 0)
        assertion.more(compare(0, Single.NaN), 0)
        assertion.less(compare(Single.NaN, 0), 0)

        ' (UInt32, Single)
        assertion.equal(compare(16777216UI, 16777216.0F), 0)
        assertion.equal(compare(16777216.0F, 16777216UI), 0)
        assertion.more(compare(16777217UI, 16777216.0F), 0)
        assertion.less(compare(16777216.0F, 16777217UI), 0)
        assertion.less(compare(UInt32.MaxValue, 4294967296.0F), 0)
        assertion.more(compare(4294967296.0F, UInt32.MaxValue), 0)
        assertion.less(compare(0UI, Single.PositiveInfinity), 0)
        assertion.more(compare(Single.PositiveInfinity, 0UI), 0)
        assertion.more(compare(0UI, Single.NegativeInfinity), 0)
        assertion.less(compare(Single.NegativeInfinity, 0UI), 0)
        assertion.more(compare(0UI, Single.NaN), 0)
        assertion.less(compare(Single.NaN, 0UI), 0)

        ' (Int64, Single)
        assertion.equal(compare(16777216L, 16777216.0F), 0)
        assertion.equal(compare(16777216.0F, 16777216L), 0)
        assertion.more(compare(16777217L, 16777216.0F), 0)
        assertion.less(compare(16777216.0F, 16777217L), 0)
        assertion.less(compare(-16777217L, -16777216.0F), 0)
        assertion.more(compare(-16777216.0F, -16777217L), 0)
        assertion.less(compare(Int64.MaxValue, 9223372036854775808.0F), 0)
        assertion.more(compare(9223372036854775808.0F, Int64.MaxValue), 0)
        assertion.equal(compare(Int64.MinValue, -9223372036854775808.0F), 0)
        assertion.equal(compare(-9223372036854775808.0F, Int64.MinValue), 0)
        assertion.less(compare(0L, Single.PositiveInfinity), 0)
        assertion.more(compare(Single.PositiveInfinity, 0L), 0)
        assertion.more(compare(0L, Single.NegativeInfinity), 0)
        assertion.less(compare(Single.NegativeInfinity, 0L), 0)
        assertion.more(compare(0L, Single.NaN), 0)
        assertion.less(compare(Single.NaN, 0L), 0)

        ' (Int64, Double)
        assertion.equal(compare(9007199254740992L, 9007199254740992.0), 0)
        assertion.equal(compare(9007199254740992.0, 9007199254740992L), 0)
        assertion.more(compare(9007199254740993L, 9007199254740992.0), 0)
        assertion.less(compare(9007199254740992.0, 9007199254740993L), 0)
        assertion.less(compare(-9007199254740993L, -9007199254740992.0), 0)
        assertion.more(compare(-9007199254740992.0, -9007199254740993L), 0)
        assertion.less(compare(Int64.MaxValue, 9223372036854775808.0), 0)
        assertion.more(compare(9223372036854775808.0, Int64.MaxValue), 0)
        assertion.equal(compare(Int64.MinValue, -9223372036854775808.0), 0)
        assertion.equal(compare(-9223372036854775808.0, Int64.MinValue), 0)
        assertion.less(compare(0L, Double.PositiveInfinity), 0)
        assertion.more(compare(Double.PositiveInfinity, 0L), 0)
        assertion.more(compare(0L, Double.NegativeInfinity), 0)
        assertion.less(compare(Double.NegativeInfinity, 0L), 0)
        assertion.more(compare(0L, Double.NaN), 0)
        assertion.less(compare(Double.NaN, 0L), 0)

        ' (UInt64, Single)
        assertion.equal(compare(16777216UL, 16777216.0F), 0)
        assertion.equal(compare(16777216.0F, 16777216UL), 0)
        assertion.more(compare(16777217UL, 16777216.0F), 0)
        assertion.less(compare(16777216.0F, 16777217UL), 0)
        assertion.less(compare(UInt64.MaxValue, 18446744073709551616.0F), 0)
        assertion.more(compare(18446744073709551616.0F, UInt64.MaxValue), 0)
        assertion.less(compare(0UL, Single.PositiveInfinity), 0)
        assertion.more(compare(Single.PositiveInfinity, 0UL), 0)
        assertion.more(compare(0UL, Single.NegativeInfinity), 0)
        assertion.less(compare(Single.NegativeInfinity, 0UL), 0)
        assertion.more(compare(0UL, Single.NaN), 0)
        assertion.less(compare(Single.NaN, 0UL), 0)

        ' (UInt64, Double)
        assertion.equal(compare(9007199254740992UL, 9007199254740992.0), 0)
        assertion.equal(compare(9007199254740992.0, 9007199254740992UL), 0)
        assertion.more(compare(9007199254740993UL, 9007199254740992.0), 0)
        assertion.less(compare(9007199254740992.0, 9007199254740993UL), 0)
        assertion.less(compare(UInt64.MaxValue, 18446744073709551616.0), 0)
        assertion.more(compare(18446744073709551616.0, UInt64.MaxValue), 0)
        assertion.less(compare(0UL, Double.PositiveInfinity), 0)
        assertion.more(compare(Double.PositiveInfinity, 0UL), 0)
        assertion.more(compare(0UL, Double.NegativeInfinity), 0)
        assertion.less(compare(Double.NegativeInfinity, 0UL), 0)
        assertion.more(compare(0UL, Double.NaN), 0)
        assertion.less(compare(Double.NaN, 0UL), 0)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Using scoped.atomic_bool(suppress.compare_error)
            Return value_type_with_null() AndAlso
                   value_type_object_compare() AndAlso
                   value_with_reference_compare() AndAlso
                   nullable_compare() AndAlso
                   int32_to_int64() AndAlso
                   array_compare() AndAlso
                   numeric_cross_type_compare() AndAlso
                   int_float_precision_compare()
        End Using
    End Function
End Class
