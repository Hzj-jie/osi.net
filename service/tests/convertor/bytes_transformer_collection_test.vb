
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.convertor

Public Class bytes_transformer_collection_test
    Inherits [case]

    Private Shared Function trans(ByVal i() As Byte,
                                  ByVal offset As UInt32,
                                  ByVal count As UInt32,
                                  ByVal append As Byte,
                                  ByRef o() As Byte) As Boolean
        If Not piece.valid(i, offset, count) Then
            Return False
        End If
        ReDim o(CInt(count))
        arrays.copy(o, uint32_0, i, offset, count)
        o(CInt(count)) = append
        Return True
    End Function

    Private Shared Function trans0(ByVal i() As Byte,
                                   ByVal offset As UInt32,
                                   ByVal count As UInt32,
                                   ByRef o() As Byte) As Boolean
        Return trans(i, offset, count, 0, o)
    End Function

    Private Shared Function trans1(ByVal i() As Byte,
                                   ByVal offset As UInt32,
                                   ByVal count As UInt32,
                                   ByRef o() As Byte) As Boolean
        Return trans(i, offset, count, 1, o)
    End Function

    Private Shared Function trans2(ByVal i() As Byte,
                                   ByVal offset As UInt32,
                                   ByVal count As UInt32,
                                   ByRef o() As Byte) As Boolean
        Return trans(i, offset, count, 2, o)
    End Function

    Private Shared Function trans3(ByVal i() As Byte,
                                   ByVal offset As UInt32,
                                   ByVal count As UInt32,
                                   ByRef o() As Byte) As Boolean
        Return trans(i, offset, count, 3, o)
    End Function

    Private Shared Function fail_dirty(ByVal i() As Byte,
                                       ByVal offset As UInt32,
                                       ByVal count As UInt32,
                                       ByRef o() As Byte) As Boolean
        o = New Byte() {99}
        Return False
    End Function

    Private Shared Function fail_clean(ByVal i() As Byte,
                                       ByVal offset As UInt32,
                                       ByVal count As UInt32,
                                       ByRef o() As Byte) As Boolean
        Return False
    End Function

    Public Overrides Function run() As Boolean
        Dim bt As New bytes_transformer_collection()
        assertion.is_true(bt.chain(New bytes_transformer_wrapper(AddressOf trans0),
                             New bytes_transformer_wrapper(AddressOf trans1),
                             New bytes_transformer_wrapper(AddressOf trans2),
                             New bytes_transformer_wrapper(AddressOf trans3)))
        Dim i() As Byte = Nothing
        Dim o() As Byte = Nothing
        i = rnd_bytes()
        assert(Not isemptyarray(i))

        assertion.is_true(bt.transform_forward(i, o))
        If assertion.equal(array_size(o), array_size(i) + 4) Then
            For j As Int32 = 0 To 3
                assertion.equal(o(array_size(i) + j), j)
            Next
        End If

        assertion.is_true(bt.transform_backward(i, o))
        If assertion.equal(array_size(o), array_size(i) + 4) Then
            For j As Int32 = 0 To 3
                assertion.equal(o(array_size(i) + j), 3 - j)
            Next
        End If

        Dim atomic As New bytes_transformer_collection()
        assertion.is_true(atomic.empty())
        assertion.equal(atomic.size(), CUInt(0))
        assertion.is_false(atomic.chain(New bytes_transformer_wrapper(AddressOf trans0), Nothing))
        assertion.is_true(atomic.empty())
        assertion.equal(atomic.size(), CUInt(0))
        assertion.is_true(atomic.transform_forward(i, o))
        assertion.array_equal(o, i)

        assertion.is_true(atomic.chain(New bytes_transformer_wrapper(AddressOf trans1)))
        assertion.equal(atomic.size(), CUInt(1))
        assertion.is_false(atomic.chain(New bytes_transformer_wrapper(AddressOf trans2),
                                        Nothing,
                                        New bytes_transformer_wrapper(AddressOf trans3)))
        assertion.equal(atomic.size(), CUInt(1))
        assertion.is_true(atomic.transform_forward(i, o))
        If assertion.equal(array_size(o), array_size(i) + 1) Then
            assertion.equal(o(array_size(i)), CByte(1))
        End If

        Dim empty_bt As New bytes_transformer_collection()
        Dim sample() As Byte = {1, 2, 3}
        Dim off As UInt32 = 1
        Dim cnt As UInt32 = 2
        assertion.is_true(empty_bt.transform_forward(sample, off, cnt))
        assertion.equal(off, CUInt(1))
        assertion.equal(cnt, CUInt(2))
        assertion.is_true(empty_bt.transform_backward(sample, off, cnt))
        assertion.equal(off, CUInt(1))
        assertion.equal(cnt, CUInt(2))

        off = 4
        cnt = 0
        assertion.is_false(empty_bt.transform_forward(sample, off, cnt))
        assertion.is_false(empty_bt.transform_backward(sample, off, cnt))
        off = 2
        cnt = 2
        assertion.is_false(empty_bt.transform_forward(sample, off, cnt))
        assertion.is_false(empty_bt.transform_backward(sample, off, cnt))
        off = max_uint32
        cnt = 1
        assertion.is_false(empty_bt.transform_forward(sample, off, cnt))
        assertion.is_false(empty_bt.transform_backward(sample, off, cnt))
        off = 1
        cnt = max_uint32
        assertion.is_false(empty_bt.transform_forward(sample, off, cnt))
        assertion.is_false(empty_bt.transform_backward(sample, off, cnt))

        Dim null_buf() As Byte = Nothing
        off = 0
        cnt = 0
        assertion.is_true(empty_bt.transform_forward(null_buf, off, cnt))
        assertion.is_true(empty_bt.transform_backward(null_buf, off, cnt))
        off = 1
        cnt = 0
        assertion.is_false(empty_bt.transform_forward(null_buf, off, cnt))
        assertion.is_false(empty_bt.transform_backward(null_buf, off, cnt))
        off = 0
        cnt = 1
        assertion.is_false(empty_bt.transform_forward(null_buf, off, cnt))
        assertion.is_false(empty_bt.transform_backward(null_buf, off, cnt))

        For Each failing_stage As bytes_transformer In {New bytes_transformer_wrapper(AddressOf fail_clean),
                                                        New bytes_transformer_wrapper(AddressOf fail_dirty)}
            Dim fwd_fail As New bytes_transformer_collection()
            assertion.is_true(fwd_fail.chain(New bytes_transformer_wrapper(AddressOf trans0), failing_stage))
            Dim sentinel() As Byte = {7, 8, 9}
            Dim out_buf() As Byte = sentinel
            assertion.is_false(fwd_fail.transform_forward(sample, out_buf))
            assertion.reference_equal(out_buf, sentinel)
            assertion.array_equal(out_buf, New Byte() {7, 8, 9})

            Dim aliased() As Byte = {4, 5, 6}
            Dim orig() As Byte = aliased
            assertion.is_false(fwd_fail.transform_forward(aliased, aliased))
            assertion.reference_equal(aliased, orig)
            assertion.array_equal(aliased, New Byte() {4, 5, 6})

            Dim bwd_fail As New bytes_transformer_collection()
            assertion.is_true(bwd_fail.chain(failing_stage, New bytes_transformer_wrapper(AddressOf trans0)))
            out_buf = sentinel
            assertion.is_false(bwd_fail.transform_backward(sample, out_buf))
            assertion.reference_equal(out_buf, sentinel)
            assertion.array_equal(out_buf, New Byte() {7, 8, 9})

            aliased = New Byte() {4, 5, 6}
            orig = aliased
            assertion.is_false(bwd_fail.transform_backward(aliased, aliased))
            assertion.reference_equal(aliased, orig)
            assertion.array_equal(aliased, New Byte() {4, 5, 6})
        Next

        Dim sliced_src() As Byte = {10, 20, 30, 40, 50, 60}
        assertion.is_true(bt.transform_forward(sliced_src, 2UI, 3UI, o))
        assertion.array_equal(o, New Byte() {30, 40, 50, 0, 1, 2, 3})
        assertion.is_true(bt.transform_backward(sliced_src, 2UI, 3UI, o))
        assertion.array_equal(o, New Byte() {30, 40, 50, 3, 2, 1, 0})

        Dim buf() As Byte = sliced_src
        off = 2UI
        cnt = 3UI
        assertion.is_true(bt.transform_forward(buf, off, cnt))
        assertion.equal(off, uint32_0)
        assertion.equal(cnt, array_size(buf))
        assertion.array_equal(buf, New Byte() {30, 40, 50, 0, 1, 2, 3})

        buf = sliced_src
        off = 2UI
        cnt = 3UI
        assertion.is_true(bt.transform_backward(buf, off, cnt))
        assertion.equal(off, uint32_0)
        assertion.equal(cnt, array_size(buf))
        assertion.array_equal(buf, New Byte() {30, 40, 50, 3, 2, 1, 0})

        For Each bad As pair(Of UInt32, UInt32) In {pair.emplace_of(7UI, 0UI),
                                                    pair.emplace_of(5UI, 2UI),
                                                    pair.emplace_of(max_uint32, 1UI),
                                                    pair.emplace_of(1UI, max_uint32)}
            buf = sliced_src
            off = bad.first
            cnt = bad.second
            assertion.is_false(bt.transform_forward(buf, off, cnt))
            assertion.reference_equal(buf, sliced_src)
            assertion.equal(off, bad.first)
            assertion.equal(cnt, bad.second)

            buf = sliced_src
            off = bad.first
            cnt = bad.second
            assertion.is_false(bt.transform_backward(buf, off, cnt))
            assertion.reference_equal(buf, sliced_src)
            assertion.equal(off, bad.first)
            assertion.equal(cnt, bad.second)
        Next

        For Each failing_stage As bytes_transformer In {New bytes_transformer_wrapper(AddressOf fail_clean),
                                                        New bytes_transformer_wrapper(AddressOf fail_dirty)}
            Dim fwd_fail_slice As New bytes_transformer_collection()
            assertion.is_true(fwd_fail_slice.chain(New bytes_transformer_wrapper(AddressOf trans0), failing_stage))
            buf = sliced_src
            off = 2UI
            cnt = 3UI
            assertion.is_false(fwd_fail_slice.transform_forward(buf, off, cnt))
            assertion.reference_equal(buf, sliced_src)
            assertion.equal(off, 2UI)
            assertion.equal(cnt, 3UI)

            Dim bwd_fail_slice As New bytes_transformer_collection()
            assertion.is_true(bwd_fail_slice.chain(failing_stage, New bytes_transformer_wrapper(AddressOf trans0)))
            buf = sliced_src
            off = 2UI
            cnt = 3UI
            assertion.is_false(bwd_fail_slice.transform_backward(buf, off, cnt))
            assertion.reference_equal(buf, sliced_src)
            assertion.equal(off, 2UI)
            assertion.equal(cnt, 3UI)
        Next

        Return True
    End Function
End Class
