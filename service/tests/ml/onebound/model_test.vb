
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports System.IO
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml
Imports osi.service.resource
Imports osi.service.ml.onebound(Of String)

Namespace onebound
    <test>
    Public NotInheritable Class model_test
        Private Shared input As argument(Of String)
        Private Shared inputs As argument(Of vector(Of String))
        Private Shared lower_bound As argument(Of Double)
        Private Shared output As argument(Of String)

        <test>
        <repeat(100)>
        Private Shared Sub load_and_dump()
            Using ms As MemoryStream = New MemoryStream()
                Dim t As New trainer()
                For i As Int32 = 0 To 100
                    Dim a As String = guid_str()
                    Dim b As String = guid_str()
                    t.accumulate(a, b, thread_random.of_double.larger_than_0_and_less_or_equal_than_1())
                Next
                Dim m As model = t.dump()
                assertion.is_true(m.dump(ms))
                ms.Position() = 0
                Dim m2 As model = Nothing
                assertion.is_true(model.load(ms, m2))
                assertion.equal(m, m2)
            End Using
        End Sub

        <test>
        Private Shared Sub reverse_test()
            Dim m As model = New trainer().
                                 accumulate("a", "b").
                                 accumulate("a", "c").
                                 accumulate("a", "c").
                                 accumulate("a", "d").
                                 accumulate("a", "d").
                                 accumulate("a", "d").
                                 dump().
                                 reverse()
            assertion.equal(m.affinity("d", "a"), 3)
            assertion.equal(m.affinity("c", "a"), 2)
            assertion.equal(m.affinity("b", "a"), 1)
        End Sub

        <test>
        Private Shared Sub filter_drops_empty_inner_maps()
            Dim m As model = New trainer().
                                 accumulate("a", "b", 1).
                                 accumulate("c", "d", 2).
                                 dump()
            Dim empty As model = New trainer().dump()

            Dim filtered_all As model = m.filter(10)
            assertion.equal(filtered_all, empty)
            assertion.equal(selector.exponential(filtered_all, 0.5), empty)

            Dim filtered_some As model = m.filter(1.5)
            assertion.equal(filtered_some, New trainer().accumulate("c", "d", 2).dump())
            assertion.more(selector.exponential(filtered_some, 0).affinity("c", "d"), 0)
        End Sub

        <test>
        Private Shared Sub add_and_combo_load_return_false_on_duplicate_keys()
            Dim m1 As model = New trainer().accumulate("a", "b", 1).dump()
            Dim m2 As model = New trainer().accumulate("c", "d", 2).dump()
            Dim m_dup As model = New trainer().accumulate("a", "x", 3).dump()

            assertion.is_true(m1.add(m2))
            assertion.equal(m1.affinity("a", "b"), 1)
            assertion.equal(m1.affinity("c", "d"), 2)
            assertion.is_false(m1.add(m_dup))

            Dim f1 As String = Path.Combine(Path.GetTempPath(), strcat("osi_onebound_m1_", guid_str(), ".bin"))
            Dim f2 As String = Path.Combine(Path.GetTempPath(), strcat("osi_onebound_m2_", guid_str(), ".bin"))
            Dim f_dup As String = Path.Combine(Path.GetTempPath(), strcat("osi_onebound_mdup_", guid_str(), ".bin"))
            Try
                assertion.is_true(New trainer().accumulate("a", "b", 1).dump().dump(f1))
                assertion.is_true(m2.dump(f2))
                assertion.is_true(m_dup.dump(f_dup))

                Dim combined As model = Nothing
                assertion.is_true(model.combo_load(combined, f1, f2))
                assertion.equal(combined.affinity("a", "b"), 1)
                assertion.equal(combined.affinity("c", "d"), 2)

                Dim dup_combined As model = Nothing
                assertion.is_false(model.combo_load(dup_combined, f1, f_dup))
            Finally
                If File.Exists(f1) Then
                    File.Delete(f1)
                End If
                If File.Exists(f2) Then
                    File.Delete(f2)
                End If
                If File.Exists(f_dup) Then
                    File.Delete(f_dup)
                End If
            End Try
        End Sub

        <test>
        Private Shared Sub add_and_combo_load_are_atomic_on_failure()
            Dim expected As model = New trainer().accumulate("dup", "x", 1).dump()
            Dim m1 As model = New trainer().accumulate("dup", "x", 1).dump()
            Dim other_trainer As New trainer()
            For i As Int32 = 0 To 15
                other_trainer.accumulate(strcat("k", i), "y", i + 2)
            Next
            other_trainer.accumulate("dup", "z", 99)
            assertion.is_false(m1.add(other_trainer.dump()))
            assertion.equal(m1, expected)
            For i As Int32 = 0 To 15
                assertion.equal(m1.affinity(strcat("k", i), "y"), 0)
            Next

            Dim f1 As String = Path.Combine(Path.GetTempPath(), strcat("osi_onebound_atomic1_", guid_str(), ".bin"))
            Dim f_dup As String = Path.Combine(Path.GetTempPath(), strcat("osi_onebound_atomic_dup_", guid_str(), ".bin"))
            Dim f_missing As String = Path.Combine(Path.GetTempPath(), strcat("osi_onebound_missing_", guid_str(), ".bin"))
            Try
                assertion.is_true(New trainer().accumulate("a", "b", 1).dump().dump(f1))
                assertion.is_true(New trainer().accumulate("a", "x", 3).dump().dump(f_dup))

                Dim existing As model = New trainer().accumulate("keep", "val", 9).dump()
                Dim target As model = existing
                assertion.is_false(model.combo_load(target, f1, f_dup))
                assertion.reference_equal(target, existing)
                assertion.equal(target.affinity("keep", "val"), 9)

                assertion.is_false(model.combo_load(target, f1, f_missing))
                assertion.reference_equal(target, existing)
                assertion.equal(target.affinity("keep", "val"), 9)
            Finally
                If File.Exists(f1) Then
                    File.Delete(f1)
                End If
                If File.Exists(f_dup) Then
                    File.Delete(f_dup)
                End If
            End Try
        End Sub

        <test>
        Private Shared Sub get_hash_code_matches_equality_and_hash_lookup()
            Dim m1 As model = New trainer().accumulate("a", "b", 1).accumulate("c", "d", 2).dump()
            Dim m2 As model = New trainer().accumulate("c", "d", 2).accumulate("a", "b", 1).dump()
            Dim m3 As model = New trainer().accumulate("a", "b", 1).accumulate("c", "d", 3).dump()
            assertion.is_true(m1.Equals(m2))
            assertion.equal(m1.GetHashCode(), m2.GetHashCode())
            assertion.not_equal(m1.GetHashCode(), m3.GetHashCode())

            Dim hs As New HashSet(Of model)()
            assertion.is_true(hs.Add(m1))
            assertion.is_false(hs.Add(m2))
            assertion.is_true(hs.Add(m3))
            assertion.equal(hs.Count(), 2)

            Dim us As New unordered_set(Of model)()
            assertion.is_true(us.insert(m1).second)
            assertion.not_equal(us.find(m2), us.end())
            assertion.is_true(us.insert(m3).second)
            assertion.equal(us.size(), CUInt(2))
        End Sub

        <test>
        Private Shared Sub add_does_not_mutate_trainers_or_alias_inner_maps()
            Dim t1 As New trainer()
            t1.accumulate("a", "b", 1.0)
            Dim t2 As New trainer()
            t2.accumulate("c", "d", 2.0)

            Dim m1 As model = t1.dump()
            Dim m2 As model = t2.dump()
            assertion.is_true(m1.add(m2))
            assertion.equal(m1.affinity("a", "b"), 1.0)
            assertion.equal(m1.affinity("c", "d"), 2.0)

            assertion.equal(t1.dump().affinity("c", "d"), 0.0)
            assertion.equal(t2.dump().affinity("a", "b"), 0.0)

            t2.accumulate("c", "d", 10.0)
            t2.accumulate("c", "e", 4.0)
            assertion.equal(m2.affinity("c", "d"), 2.0)
            assertion.equal(m2.affinity("c", "e"), 0.0)
            assertion.equal(m1.affinity("c", "d"), 2.0)
            assertion.equal(m1.affinity("c", "e"), 0.0)

            Dim field As FieldInfo = GetType(model).GetField("m", BindingFlags.NonPublic Or BindingFlags.Instance)
            assertion.is_not_null(field)
            Dim map1 As unordered_map(Of String, unordered_map(Of String, Double)) =
                direct_cast(Of unordered_map(Of String, unordered_map(Of String, Double)))(field.GetValue(m1))
            Dim map2 As unordered_map(Of String, unordered_map(Of String, Double)) =
                direct_cast(Of unordered_map(Of String, unordered_map(Of String, Double)))(field.GetValue(m2))
            assertion.is_false(Object.ReferenceEquals(map1("c"), map2("c")))
            map2("c")("d") = 99.0
            assertion.equal(m1.affinity("c", "d"), 2.0)
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub combo_load()
            model.combo_load(++inputs).filter(lower_bound Or 0).dump(output Or "combo.bin")
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub pattern_load()
            model.combo_load(+(New tar.selector() With {.pattern = input Or "*.bin"}.absolute())).
                  filter(lower_bound Or 0).
                  dump(output Or "combo.bin")
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub filter()
            model.load(+input).filter(+lower_bound).dump(+output)
        End Sub

        Private Shared Function load_to_pairs(ByVal input As String) As stream(Of first_const_pair(Of String, Double))
            Return model.load(input).
                         filter(lower_bound Or 0).
                         flat_map().
                         map(Function(ByVal p As first_const_pair(Of const_pair(Of String, String), Double)) _
                                 As first_const_pair(Of String, Double)
                                 Return first_const_pair.emplace_of(strcat(p.first.first, p.first.second), p.second)
                             End Function)
        End Function

        Private Shared Sub dump_to_stream(ByVal input As String, ByVal w As TextWriter)
            assert(Not w Is Nothing)
            load_to_pairs(input).foreach(Sub(ByVal p As first_const_pair(Of String, Double))
                                             w.WriteLine(String.Concat(p.first, " ", p.second))
                                         End Sub)
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub dump_to_text()
            If -inputs Then
                For Each input As String In ++inputs
                    Using w As New StreamWriter(input.replace_file_extension("txt"))
                        dump_to_stream(input, w)
                    End Using
                Next
            Else
                Using w As New StreamWriter(output Or ((+input).replace_file_extension("txt")))
                    dump_to_stream(+input, w)
                End Using
            End If
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub dump_to_console()
            dump_to_stream(+input, Console.Out)
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub sort_to_console()
            load_to_pairs(+input).sort().foreach(Sub(ByVal p As first_const_pair(Of String, Double))
                                                     Console.WriteLine(strcat(p.first, " ", p.second))
                                                 End Sub)
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub remove_sub_super_words()
            Dim m As unordered_map(Of String, Double) = onebound_model.pure_words()
            Dim it As unordered_map(Of String, Double).iterator = m.begin()
            While it <> m.end()
                Console.WriteLine(strcat((+it).first, " ", (+it).second))
                it += 1
            End While
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub unmatched_words()
            Dim s As unordered_set(Of String) = golden_words.zh()
            Dim m As unordered_map(Of String, Double) = onebound_model.pure_words()
            Dim it As unordered_map(Of String, Double).iterator = m.begin()
            While it <> m.end()
                If s.find((+it).first) = s.end() Then
                    Console.WriteLine(strcat((+it).first, ": ", (+it).second))
                End If
                it += 1
            End While
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub matched_words()
            Dim s As unordered_set(Of String) = golden_words.zh()
            Dim m As unordered_map(Of String, Double) = onebound_model.pure_words()
            Dim it As unordered_map(Of String, Double).iterator = m.begin()
            While it <> m.end()
                If s.find((+it).first) <> s.end() Then
                    Console.WriteLine(strcat((+it).first, ": ", (+it).second))
                End If
                it += 1
            End While
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub missing_words()
            Dim s As unordered_set(Of String) = golden_words.zh()
            Dim m As unordered_map(Of String, Double) = onebound_model.pure_words()
            Dim it As unordered_set(Of String).iterator = s.begin()
            While it <> s.end()
                If m.find(+it) = m.end() Then
                    Console.WriteLine(+it)
                End If
                it += 1
            End While
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub golden_words_to_console()
            golden_words.zh().
                         stream().
                         foreach(Sub(ByVal x As String)
                                     Console.WriteLine(x)
                                 End Sub)
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub unique_chars()
            onebound_model.pure_words().
                           stream().
                           flat_map(Function(ByVal x As first_const_pair(Of String, Double)) As stream(Of Char)
                                        Return streams.of(x.first.ToCharArray())
                                    End Function).
                           collect_by(stream(Of Char).collectors.unique()).
                           stream().
                           foreach(Sub(ByVal c As Char)
                                       Console.WriteLine(c)
                                   End Sub)
        End Sub

        <command_line_specified>
        <test>
        Private Shared Sub intersect_and_dump()
            Using w As New StreamWriter(output Or "intersect.txt")
                dump_results.intersect(+inputs,
                                       Function(ByVal input As String) As unordered_map(Of String, Double)
                                           Return load_to_pairs(input).collect_to(Of unordered_map(Of String, Double))()
                                       End Function).
                         stream().
                         foreach(Sub(ByVal p As first_const_pair(Of String, Double))
                                     w.WriteLine(String.Concat(p.first, " ", p.second))
                                 End Sub)
            End Using
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
