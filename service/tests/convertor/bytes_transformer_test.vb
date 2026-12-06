
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.convertor

Public Class bytes_transformer_test
    Inherits [case]

    Private Shared Function transform(ByVal i() As Byte,
                                      ByVal offset As UInt32,
                                      ByVal count As UInt32,
                                      ByRef o() As Byte) As Boolean
        If Not piece.valid(i, offset, count) Then
            Return False
        End If
        ReDim o(CInt(count) + sizeof_int32 * 2 - 1)
        assert(uint32_bytes(offset, o))
        assert(uint32_bytes(count, o, sizeof_int32))
        arrays.copy(o, CUInt(sizeof_int32 * 2), i, offset, count)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Dim t As bytes_transformer = New bytes_transformer_wrapper(AddressOf transform)
        Dim i() As Byte = Nothing
        Dim o() As Byte = Nothing
        Dim o2() As Byte = Nothing
        i = rnd_bytes()
        assert(Not isemptyarray(i))
        assert(transform(i, uint32_0, array_size(i), o2))

        assertion.is_true(t.transform(i, o))
        assertion.array_equal(o, o2)

        assertion.is_true(t.transform(i, array_size(i), o))
        assertion.array_equal(o, o2)

        Dim i2() As Byte = i
        Dim offset As UInt32 = uint32_0
        Dim count As UInt32 = array_size(i)
        assertion.is_true(t.transform(i2, offset, count))
        assertion.equal(offset, uint32_0)
        assertion.equal(count, array_size(i2))
        assertion.array_equal(i2, o2)

        Dim sample() As Byte = {10, 20, 30, 40, 50, 60}
        Dim expected_slice() As Byte = Nothing
        assert(transform(sample, 2UI, 3UI, expected_slice))
        assertion.is_true(t.transform(sample, 2UI, 3UI, o))
        assertion.array_equal(o, expected_slice)
        assertion.equal(o(sizeof_int32 * 2), CByte(30))
        assertion.equal(o(sizeof_int32 * 2 + 1), CByte(40))
        assertion.equal(o(sizeof_int32 * 2 + 2), CByte(50))

        Dim expected_empty() As Byte = Nothing
        assert(transform(sample, 3UI, uint32_0, expected_empty))
        assertion.is_true(t.transform(sample, 3UI, uint32_0, o))
        assertion.array_equal(o, expected_empty)

        Dim buf() As Byte = sample
        offset = 2UI
        count = 3UI
        assertion.is_true(t.transform(buf, offset, count))
        assertion.equal(offset, uint32_0)
        assertion.equal(count, array_size(buf))
        assertion.array_equal(buf, expected_slice)

        Dim bad_slices() As pair(Of UInt32, UInt32) = {
            pair.emplace_of(7UI, 0UI),
            pair.emplace_of(5UI, 2UI),
            pair.emplace_of(max_uint32, 1UI),
            pair.emplace_of(1UI, max_uint32)
        }
        For Each bad As pair(Of UInt32, UInt32) In bad_slices
            buf = sample
            offset = bad.first
            count = bad.second
            assertion.is_false(t.transform(buf, offset, count))
            assertion.reference_equal(buf, sample)
            assertion.equal(offset, bad.first)
            assertion.equal(count, bad.second)
        Next

        Dim null_wrapper As bytes_transformer = New bytes_transformer_wrapper(Nothing)
        Dim sentinel() As Byte = {99}
        o = sentinel
        assertion.is_false(null_wrapper.transform(sample, 1UI, 2UI, o))
        assertion.reference_equal(o, sentinel)
        buf = sample
        offset = 1UI
        count = 2UI
        assertion.is_false(null_wrapper.transform(buf, offset, count))
        assertion.reference_equal(buf, sample)
        assertion.equal(offset, 1UI)
        assertion.equal(count, 2UI)

        Return True
    End Function
End Class
