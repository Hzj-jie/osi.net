
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.interpreter.primitive

Namespace primitive
    <test>
    Public NotInheritable Class data_block_import_bounds_test
        <test>
        Private Shared Sub rejects_overflow_and_truncated_length_without_advancing_pos()
            Dim overflow_bytes() As Byte = array_concat(uint32_bytes(max_uint32), New Byte() {1, 2})
            Dim d As New data_block()
            Dim p As UInt32 = uint32_0
            assertion.is_false(d.import(overflow_bytes, p))
            assertion.equal(p, uint32_0)

            Dim truncated_bytes() As Byte = array_concat(New Byte() {9, 9},
                                                         uint32_bytes(CUInt(10)),
                                                         New Byte() {1, 2})
            p = uint32_2
            assertion.is_false(d.import(truncated_bytes, p))
            assertion.equal(p, uint32_2)
        End Sub

        <test>
        Private Shared Sub rejects_empty_and_null_string_tokens()
            Dim d As New data_block()
            Dim p As UInt32 = uint32_0
            assertion.is_false(d.import(vector.of(""), p))
            assertion.equal(p, uint32_0)

            assertion.is_false(d.import(vector.of(DirectCast(Nothing, String)), p))
            assertion.equal(p, uint32_0)
        End Sub

        <test>
        Private Shared Sub c_escaped_string_round_trips_special_characters()
            Dim inputs() As String = {
                strcat("line1", character.newline, "line2"),
                strcat("col1", character.tab, "col2"),
                "a\b",
                "a\\b",
                "a""b",
                strcat("a", character.null, "b"),
                "a\q",
                strcat("mix", character.newline, character.tab, "\", """", character.null, "\q")
            }
            For Each raw As String In inputs
                Dim d1 As New data_block(raw)
                Dim s As String = Nothing
                assertion.is_true(d1.str(data_block.prefix.c_escaped_string, s), raw)
                assertion.is_true(s.StartsWith(data_block.prefix.c_escaped_string), s)
                assertion.is_false(s.Contains(character.newline), s)
                assertion.is_false(s.Contains(character.tab), s)
                assertion.is_false(s.Contains(character.null), s)

                Dim d2 As New data_block()
                assertion.is_true(d2.import(s), s)
                assertion.equal(d2, d1, raw)
                assertion.equal(d2.as_string(), raw, raw)
            Next
        End Sub

        <test>
        Private Shared Sub failed_array_import_preserves_previous_bytes_and_pos()
            Dim original() As Byte = {1, 2, 3, 4}
            Dim d As New data_block(original)
            For Each bad As String In {"aZZ", "a0G", "a1"}
                Dim p As UInt32 = uint32_0
                assertion.is_false(d.import(vector.of(bad), p), bad)
                assertion.equal(p, uint32_0, bad)
                assertion.array_equal(d.as_bytes(), original, bad)
            Next
        End Sub

        <test>
        Private Shared Sub boolean_import_validates_literal_and_preserves_state_on_failure()
            Dim valid_cases() As pair(Of String, Boolean) = {
                pair.emplace_of("bTrue", True),
                pair.emplace_of("bFalse", False),
                pair.emplace_of("b1", True),
                pair.emplace_of("b0", False)
            }
            For Each c As pair(Of String, Boolean) In valid_cases
                Dim d As New data_block()
                Dim p As UInt32 = uint32_0
                assertion.is_true(d.import(vector.of(c.first), p), c.first)
                assertion.equal(p, uint32_1, c.first)
                assertion.array_equal(d.as_bytes(), bool_bytes(c.second), c.first)
            Next

            Dim original() As Byte = bool_bytes(True)
            Dim existing As New data_block(original)
            For Each bad As String In {"b", "bgarbage", "b10"}
                Dim p As UInt32 = uint32_0
                assertion.is_false(existing.import(vector.of(bad), p), bad)
                assertion.equal(p, uint32_0, bad)
                assertion.array_equal(existing.as_bytes(), original, bad)
            Next
        End Sub

        <test>
        Private Shared Sub equals_and_get_hash_code()
            Dim a As New data_block(New Byte() {1, 2, 3})
            Dim b As New data_block(New Byte() {1, 2, 3})
            Dim c As New data_block(New Byte() {1, 2, 4})
            assertion.is_true(a.Equals(a))
            assertion.is_true(a.Equals(b))
            assertion.is_true(a.Equals(CObj(b)))
            assertion.equal(a.GetHashCode(), b.GetHashCode())
            assertion.is_false(a.Equals(c))
            assertion.is_false(a.Equals(DirectCast(Nothing, data_block)))
            assertion.is_false(a.Equals(DirectCast(Nothing, Object)))
            assertion.is_false(a.Equals(CObj("not-a-block")))
            assertion.more(a.CompareTo(CObj("not-a-block")), 0)

            Dim empty_null As New data_block()
            Dim empty_arr As New data_block(New Byte() {})
            assertion.is_true(empty_null.Equals(empty_arr))
            assertion.is_true(empty_arr.Equals(empty_null))
            assertion.equal(empty_null.GetHashCode(), 0)
            assertion.equal(empty_arr.GetHashCode(), 0)

            Dim hs As New System.Collections.Generic.HashSet(Of data_block)()
            assertion.is_true(hs.Add(a))
            assertion.is_true(hs.Contains(b))
            assertion.is_false(hs.Contains(c))

            Dim us As New unordered_set(Of data_block)()
            assertion.is_true(us.emplace(a).second)
            assertion.not_equal(us.find(b), us.end())
            assertion.equal(us.find(c), us.end())
        End Sub

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class data_block_exportable_test
        Inherits exportable_test(Of data_block)

        Protected Overrides Function create() As data_block
            Dim c As Char = Nothing
            Dim d1 As data_block = data_block.random(c)
            Dim s As String = Nothing
            If rnd_bool() Then
                Select Case c
                    Case data_block.prefix.int
                        assert(d1.str(data_block.prefix.int, s))
                    Case data_block.prefix.long
                        assert(d1.str(data_block.prefix.long, s))
                    Case data_block.prefix.boolean
                        assert(d1.str(data_block.prefix.boolean, s))
                    Case data_block.prefix.array
                        assert(d1.str(data_block.prefix.array, s))
                    Case data_block.prefix.double
                        assert(d1.str(data_block.prefix.double, s))
                    Case data_block.prefix.string, data_block.prefix.c_escaped_string
                        If rnd_bool() Then
                            assert(d1.str(data_block.prefix.string, s))
                        Else
                            assert(d1.str(data_block.prefix.c_escaped_string, s))
                        End If
                    Case Else
                        assert(False)
                End Select
            Else
                assert(d1.str(data_block.prefix.array, s))
            End If
            Dim d2 As New data_block()
            assertion.is_true(d2.import(s))
            assertion.equal(d1, d2)
            Return d2
        End Function
    End Class
End Namespace
