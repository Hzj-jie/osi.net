
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.interpreter.primitive

Namespace primitive
    Public NotInheritable Class data_ref_exportable_test
        Inherits exportable_test(Of data_ref)

        Private ReadOnly rel As New atomic_int()
        Private ReadOnly abs As New atomic_int()
        Private ReadOnly hrel As New atomic_int()
        Private ReadOnly habs As New atomic_int()

        Public Overrides Function prepare() As Boolean
            If Not MyBase.prepare() Then
                Return False
            End If
            rel.set(0)
            abs.set(0)
            hrel.set(0)
            habs.set(0)
            Return True
        End Function

        Protected Overrides Function create() As data_ref
            Dim i As Int64 = 0
            Dim r As data_ref = data_ref.random(i)
            assertion.is_true((r.offset() < 0) = (i < 0))
            assertion.equal(r.export(), i)
            If r.relative() Then
                rel.increment()
                assertion.equal(data_ref.rel(r.offset()), r)
            ElseIf r.absolute() Then
                abs.increment()
                assertion.equal(data_ref.abs(r.offset()), r)
            ElseIf r.heap_relative() Then
                hrel.increment()
                assertion.equal(data_ref.hrel(r.offset()), r)
            ElseIf r.heap_absolute() Then
                habs.increment()
                assertion.equal(data_ref.habs(r.offset()), r)
            Else
                assert(False)
            End If
            Return r
        End Function

        Public Overrides Function finish() As Boolean
            assertion.more(rel.get(), 0)
            assertion.more(abs.get(), 0)
            assertion.more(hrel.get(), 0)
            assertion.more(habs.get(), 0)
            Return MyBase.finish()
        End Function
    End Class

    <test>
    Public NotInheritable Class data_ref_exportable_test2
        Private NotInheritable Class test_case
            Public ReadOnly str As String
            Public ReadOnly offset As Int64
            Public ReadOnly relative As Boolean

            Private Sub New(ByVal str As String,
                            ByVal offset As Int64,
                            ByVal relative As Boolean)
                Me.str = str
                Me.offset = offset
                Me.relative = relative
            End Sub

            Public Shared Function of_abs(ByVal offset As Int64) As test_case
                Return New test_case(strcat("abs", offset), offset, False)
            End Function

            Public Shared Function of_rel(ByVal offset As Int64) As test_case
                Return New test_case(strcat("rel", offset), offset, True)
            End Function
        End Class

        Private Shared ReadOnly tests As vector(Of test_case) = vector.of(
            test_case.of_abs(0),
            test_case.of_abs(data_ref.max_value),
            test_case.of_abs(data_ref.abs_min_value),
            test_case.of_rel(0),
            test_case.of_rel(data_ref.max_value),
            test_case.of_rel(data_ref.rel_min_value))

        <test>
        Private Shared Sub run()
            Dim r As New data_ref()
            For i As UInt32 = 0 To tests.size() - uint32_1
                assertion.is_true(r.import(tests(i).str))
                assertion.equal(r.offset(), tests(i).offset)
                assertion.equal(Not tests(i).relative, r.absolute())
                assertion.equal(tests(i).relative, r.relative())
            Next
        End Sub

        <test>
        Private Shared Sub rejects_out_of_range_offsets()
            Dim invalid() As String = {
                "abs-1",
                "habs-1",
                strcat("abs", data_ref.max_value + 1),
                strcat("habs", data_ref.max_value + 1),
                strcat("rel", data_ref.max_value + 1),
                strcat("hrel", data_ref.max_value + 1),
                strcat("rel", data_ref.rel_min_value - 1),
                strcat("hrel", data_ref.rel_min_value - 1),
                "rel9223372036854775807"
            }
            For Each s As String In invalid
                Dim r As data_ref = data_ref.abs(5)
                Dim p As UInt32 = uint32_0
                assertion.is_false(r.import(vector.of(s), p), s)
                assertion.equal(p, uint32_0, s)
                assertion.equal(r, data_ref.abs(5), s)
            Next
        End Sub

        <test>
        Private Shared Sub failed_byte_import_preserves_pos_and_value()
            For Each raw As Int64 In {-4L, -2L}
                Dim r As data_ref = data_ref.abs(5)
                Dim p As UInt32 = uint32_0
                assertion.is_false(r.import(int64_bytes(raw), p))
                assertion.equal(p, uint32_0)
                assertion.equal(r, data_ref.abs(5))

                p = uint32_2
                assertion.is_false(r.import(array_concat(New Byte() {9, 9}, int64_bytes(raw)), p))
                assertion.equal(p, uint32_2)
                assertion.equal(r, data_ref.abs(5))
            Next
        End Sub

        <test>
        Private Shared Sub to_rel_handles_valid_and_overflowing_sizes()
            Dim o As data_ref = Nothing
            assertion.is_true(data_ref.abs(2).to_rel(10UL, o))
            assertion.equal(o, data_ref.rel(7))

            assertion.is_true(data_ref.habs(2).to_rel(10UL, o))
            assertion.equal(o, data_ref.hrel(7))

            Dim r As data_ref = data_ref.rel(3)
            assertion.is_true(r.to_rel(max_uint64, o))
            assertion.reference_equal(o, r)

            Dim hr As data_ref = data_ref.hrel(-2)
            assertion.is_true(hr.to_rel(max_uint64, o))
            assertion.reference_equal(o, hr)

            assertion.is_false(data_ref.abs(0).to_rel(CULng(max_int64) + 1UL, o))
            assertion.is_false(data_ref.habs(0).to_rel(CULng(max_int64) + 1UL, o))
            assertion.is_false(data_ref.abs(data_ref.max_value).to_rel(max_uint64, o))
            assertion.is_false(data_ref.habs(data_ref.max_value).to_rel(max_uint64, o))
            assertion.is_false(data_ref.abs(0).to_rel(CULng(data_ref.max_value) + 2UL, o))
            assertion.is_false(data_ref.habs(0).to_rel(CULng(data_ref.max_value) + 2UL, o))
        End Sub

        <test>
        Private Shared Sub equals_and_get_hash_code()
            Dim pairs() As pair(Of data_ref, data_ref) = {
                pair.emplace_of(data_ref.abs(5), data_ref.abs(5)),
                pair.emplace_of(data_ref.rel(-5), data_ref.rel(-5)),
                pair.emplace_of(data_ref.habs(5), data_ref.habs(5)),
                pair.emplace_of(data_ref.hrel(-5), data_ref.hrel(-5))
            }
            Dim hs As New System.Collections.Generic.HashSet(Of data_ref)()
            Dim us As New unordered_set(Of data_ref)()
            For Each p As pair(Of data_ref, data_ref) In pairs
                assertion.is_true(p.first.Equals(p.first))
                assertion.is_true(p.first.Equals(p.second))
                assertion.is_true(p.first.Equals(CObj(p.second)))
                assertion.equal(p.first.GetHashCode(), p.second.GetHashCode())
                assertion.is_false(p.first.Equals(DirectCast(Nothing, data_ref)))
                assertion.is_false(p.first.Equals(DirectCast(Nothing, Object)))
                assertion.is_false(p.first.Equals(CObj("not-a-ref")))
                assertion.more(p.first.CompareTo(CObj("not-a-ref")), 0)
                assertion.is_true(hs.Add(p.first))
                assertion.is_true(hs.Contains(p.second))
                assertion.is_true(us.emplace(p.first).second)
                assertion.not_equal(us.find(p.second), us.end())
            Next
            assertion.is_false(data_ref.abs(5).Equals(data_ref.abs(6)))
            assertion.is_false(data_ref.abs(5).Equals(data_ref.habs(5)))
            assertion.is_false(data_ref.rel(5).Equals(data_ref.hrel(5)))
        End Sub
    End Class
End Namespace
