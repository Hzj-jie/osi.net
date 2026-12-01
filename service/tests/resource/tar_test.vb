
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.resource

<test>
Public NotInheritable Class tar_test
    <test>
    Private Shared Sub dump()
        Dim v As vector(Of String) = vector.of("a".str_repeat(5),
                                               "b".str_repeat(5),
                                               "c".str_repeat(2),
                                               "d".str_repeat(2),
                                               "e".str_repeat(3),
                                               "f".str_repeat(9),
                                               "g".str_repeat(2),
                                               "h".str_repeat(3),
                                               "i".str_repeat(10),
                                               "y".str_repeat(100),
                                               "z".str_repeat(1))
        Dim fs As tar.testing_fs = New tar.testing_fs().with(v)
        assertion.is_true(tar.writer.of_testing(fs, 36).dump())
        fs.erase(v)
        assertion.equal(fs.list_files().size(), CUInt(6))
        Dim v2 As vector(Of tuple(Of String, MemoryStream)) = tar.reader.of_testing(fs).dump()
        assertion.equal(v,
                        v2.stream().
                           map(Function(ByVal t As tuple(Of String, MemoryStream)) As String
                                   assertion.equal(fs.stream_of(t.first()).unread_compare_to(t.second()), 0)
                                   assertion.equal(fs.stream_of(t.first()).content_compare_to(t.second()), 0)
                                   Return t.first()
                               End Function).
                           collect_to(Of vector(Of String))())
    End Sub

    <test>
    Private Shared Sub dump_single_file()
        Dim v As vector(Of String) = vector.of("abc")
        Dim fs As tar.testing_fs = New tar.testing_fs().with(v)
        assertion.is_true(tar.writer.of_testing(fs, 100).dump())
        fs.erase(v)
        assertion.equal(fs.list_files().size(), uint32_1)
        Dim v2 As vector(Of tuple(Of String, MemoryStream)) = tar.reader.of_testing(fs).dump()
        assertion.equal(v,
                        v2.stream().
                           map(Function(ByVal t As tuple(Of String, MemoryStream)) As String
                                   assertion.equal(fs.stream_of(t.first()).unread_compare_to(t.second()), 0)
                                   Return t.first()
                               End Function).
                           collect_to(Of vector(Of String))())
    End Sub

    <test>
    Private Shared Sub append()
        Dim v1 As vector(Of String) = vector.of("a".str_repeat(5),
                                                "b".str_repeat(5))
        Dim v2 As vector(Of String) = vector.of("c".str_repeat(2),
                                                "d".str_repeat(2),
                                                "e".str_repeat(3),
                                                "f".str_repeat(9),
                                                "g".str_repeat(2))
        Dim v3 As vector(Of String) = vector.of("h".str_repeat(3),
                                                "i".str_repeat(10))
        Dim v4 As vector(Of String) = vector.of("j".str_repeat(3),
                                                "k".str_repeat(10),
                                                "l".str_repeat(10),
                                                "m".str_repeat(10),
                                                "n".str_repeat(10))
        Dim v5 As vector(Of String) = vector.of("o".str_repeat(3),
                                                "p".str_repeat(10))
        Dim v6 As vector(Of String) = vector.of("y".str_repeat(100))
        Dim v7 As vector(Of String) = vector.of("z".str_repeat(1))
        Dim fs As tar.testing_fs = New tar.testing_fs().with(v1, v2, v3, v4, v5, v6, v7)
        assertion.is_true(tar.writer.of_testing(fs, 36, v1).append())
        assertion.is_true(tar.writer.of_testing(fs, 36, v2).append())
        assertion.is_true(tar.writer.of_testing(fs, 36, v3).append())
        assertion.is_true(tar.writer.of_testing(fs, 36, v4).append())
        assertion.is_true(tar.writer.of_testing(fs, 36, v5).append())
        assertion.is_true(tar.writer.of_testing(fs, 36, v6).append())
        assertion.is_true(tar.writer.of_testing(fs, 36, v7).append())
        fs.erase(v1, v2, v3, v4, v5, v6, v7)
        assertion.equal(fs.list_files().size(), CUInt(10))
        Dim v As vector(Of tuple(Of String, MemoryStream)) = tar.reader.of_testing(fs).dump()
        assertion.equal(v.stream().
                          map(Function(ByVal t As tuple(Of String, MemoryStream)) As String
                                  assertion.equal(fs.stream_of(t.first()).unread_compare_to(t.second()), 0)
                                  Return t.first()
                              End Function).
                          collect_to(Of vector(Of String))(),
                        streams.of(v1, v2, v3, v4, v5, v6, v7).
                                flat_map(Function(ByVal x As vector(Of String)) As stream(Of String)
                                             Return x.stream()
                                         End Function).
                                collect_to(Of vector(Of String))())
    End Sub

    <test>
    Private Shared Sub fs_wrapper_exists_delegates_to_write_fs()
        Dim v1 As vector(Of String) = vector.of("in_a")
        Dim v2 As vector(Of String) = vector.of("in_b")
        Dim read_fs As tar.testing_fs = New tar.testing_fs().with(v1, v2)
        Dim write_fs As New tar.testing_fs()
        Dim wrapper As New tar.fs_wrapper(read_fs, write_fs)

        assertion.is_false(wrapper.exists("in_a"))
        assertion.is_false(wrapper.exists("testing_output_0"))

        assertion.is_true(tar.writer.of_testing(wrapper, 100, v1).append())
        assertion.is_true(wrapper.exists("testing_output_0"))
        assertion.is_false(read_fs.exists("testing_output_0"))

        assertion.is_true(tar.writer.of_testing(wrapper, 100, v2).append())
        assertion.is_true(wrapper.exists("testing_output_1"))
        assertion.equal(write_fs.list_files().size(), CUInt(2))

        Dim dumped As vector(Of tuple(Of String, MemoryStream)) = tar.reader.of_testing(write_fs).dump()
        assertion.equal(dumped.stream().
                               map(Function(ByVal t As tuple(Of String, MemoryStream)) As String
                                       assertion.equal(read_fs.stream_of(t.first()).content_compare_to(t.second()), 0)
                                       Return t.first()
                                   End Function).
                               collect_to(Of vector(Of String))(),
                        vector.of("in_a", "in_b"))
    End Sub

    <test>
    Private Shared Sub in_mem_writer_and_reader()
        Dim tmp As String = Path.Combine(Path.GetTempPath(), strcat("tar_in_mem_test_", guid_str(), ".txt"))
        Try
            Dim payload() As Byte = str_bytes("tar in_mem payload")
            File.WriteAllBytes(tmp, payload)
            Using ms As New MemoryStream()
                assertion.is_true(tar.writer.in_mem(max_uint32, vector.of(tmp), ms).dump())
                Dim dumped As vector(Of tuple(Of String, MemoryStream)) = tar.reader.in_mem(ms).dump()
                If assertion.equal(dumped.size(), uint32_1) Then
                    assertion.equal(dumped(0).first(), tmp)
                    assertion.array_equal(dumped(0).second().ToArray(), payload)
                End If
            End Using
        Finally
            If File.Exists(tmp) Then
                File.Delete(tmp)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub in_mem_writer_returns_false_when_max_size_splits_chunks()
        Dim tmp1 As String = Path.Combine(Path.GetTempPath(), strcat("tar_in_mem_split1_", guid_str(), ".txt"))
        Dim tmp2 As String = Path.Combine(Path.GetTempPath(), strcat("tar_in_mem_split2_", guid_str(), ".txt"))
        Try
            File.WriteAllBytes(tmp1, str_bytes("first chunk payload data"))
            File.WriteAllBytes(tmp2, str_bytes("second chunk payload data"))
            Using ms As New MemoryStream()
                assertion.is_false(tar.writer.in_mem(CUInt(16), vector.of(tmp1, tmp2), ms).dump())
            End Using
        Finally
            If File.Exists(tmp1) Then
                File.Delete(tmp1)
            End If
            If File.Exists(tmp2) Then
                File.Delete(tmp2)
            End If
        End Try
    End Sub

    Private Shared Sub assert_selector_dump(ByVal dumped As vector(Of tuple(Of String, MemoryStream)),
                                            ByVal expected As map(Of String, Byte()))
        assertion.equal(dumped.size(), expected.size())
        Dim actual As New map(Of String, Byte())()
        For i As UInt32 = 0 To dumped.size() - uint32_1
            actual.emplace(dumped(i).first(), dumped(i).second().ToArray())
        Next
        Dim it As map(Of String, Byte()).iterator = expected.begin()
        While it <> expected.end()
            Dim ait As map(Of String, Byte()).iterator = actual.find((+it).first)
            If assertion.not_equal(ait, actual.end(), (+it).first) Then
                assertion.array_equal((+ait).second, (+it).second, (+it).first)
            End If
            it += 1
        End While
    End Sub

    <test>
    Private Shared Sub selector_root_outside_cwd()
        Dim src_dir As String = Path.Combine(Path.GetTempPath(), strcat("tar_selector_src_", guid_str()))
        Dim out_dir As String = Path.Combine(Path.GetTempPath(), strcat("tar_selector_out_", guid_str()))
        Try
            Dim sub_dir As String = Path.Combine(src_dir, "sub")
            Directory.CreateDirectory(sub_dir)
            Directory.CreateDirectory(out_dir)
            Dim payload_a() As Byte = str_bytes("hello a")
            Dim payload_b() As Byte = str_bytes("hello b")
            File.WriteAllBytes(Path.Combine(src_dir, "a.txt"), payload_a)
            File.WriteAllBytes(Path.Combine(sub_dir, "b.txt"), payload_b)

            Dim expected As New map(Of String, Byte())()
            expected.emplace("a.txt", payload_a)
            expected.emplace(Path.Combine("sub", "b.txt"), payload_b)

            Dim sel As New tar.selector() With {.root = src_dir}

            assertion.is_true(New tar.writer(max_uint32, Path.Combine(out_dir, "pack_"), sel).dump())
            assert_selector_dump(New tar.reader(New tar.selector() With {.root = out_dir, .pattern = "pack_*"}).dump(),
                                 expected)

            Using ms As New MemoryStream()
                assertion.is_true(tar.writer.in_mem(max_uint32, sel, ms).dump())
                assert_selector_dump(tar.reader.in_mem(ms).dump(), expected)
            End Using

            assertion.is_true(tar.writer.zip(max_uint32, Path.Combine(out_dir, "zip_"), sel).dump())
            assert_selector_dump(tar.reader.unzip(New tar.selector() With {.root = out_dir, .pattern = "zip_*"}).dump(),
                                 expected)
        Finally
            If Directory.Exists(src_dir) Then
                Directory.Delete(src_dir, True)
            End If
            If Directory.Exists(out_dir) Then
                Directory.Delete(out_dir, True)
            End If
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
