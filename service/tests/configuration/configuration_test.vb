
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.configuration
Imports envs = osi.root.envs
Imports c = osi.service.configuration

Public NotInheritable Class configuration_test
    Inherits [case]

    Private NotInheritable Class config_writer
        Public ReadOnly file As String
        Private write_times As Int32 = 0

        Public Sub New()
            file = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        End Sub

        Public Sub write()
            Using o As TextWriter = New StreamWriter(file)
                o.WriteLine("spf=str-pat")
                o.WriteLine("spcf=str-pat-cache")
                o.WriteLine("sf=string")
                o.WriteLine("iif=int-int")
                o.WriteLine("ssf=str-ser")
                o.WriteLine("dcf=dbl-com")

                o.WriteLine("[section]")
                o.WriteLine("; try static filters first")
                o.WriteLine("b:unknownbuild$buildmode=unknownbuild")
                o.WriteLine("b:debugbuild$buildmode=debugbuild")
                o.WriteLine("b:releasebuild$buildmode=releasebuild")

                'it's a design issue, the >= and <= cannot work in default characters setting
                o.WriteLine("; try static filters and int_compare_selector")
                o.WriteLine("pc:>7$machine_type=great")
                o.WriteLine("pc:>3$machine_type=powerful")
                o.WriteLine("pc:>2$machine_type=strange")
                o.WriteLine("pc:>1$machine_type=normal")
                o.WriteLine("pc:<2$machine_type=lowend")

                'the string pattern match should be covered by match_pattern_test
                o.WriteLine("key1@spf:*p*a*t*t*e*r*n*1*=pattern1")
                o.WriteLine("key1@spf:*p*a*t*t*e*r*n*2*=pattern2")
                o.WriteLine("key1@spf:*p*a*t*t*e*r*n*3*=pattern3")
                o.WriteLine("key1=key1 no match")

                o.WriteLine("key2@spcf:*p*a*t*t*e*r*n*1*=pattern1")
                o.WriteLine("key2@spcf:*p*a*t*t*e*r*n*2*=pattern2")
                o.WriteLine("key2@spcf:*p*a*t*t*e*r*n*3*=pattern3")
                o.WriteLine("key2=key2 no match")

                o.WriteLine("key3@sf:string1=string1")
                o.WriteLine("key3@sf:string2=string2")
                o.WriteLine("key3@sf:string3=string3")
                o.WriteLine("key3=key3 no match")

                o.WriteLine("key4@iif:[0,100)=100")
                o.WriteLine("key4@iif:[100,200)=200")
                o.WriteLine("key4@iif:[200,300)=300")
                o.WriteLine("key4=400")

                o.WriteLine("key5@ssf:string1,string2,string3=string1,string2,string3")
                o.WriteLine("key5@ssf:string4,string5,string6=string4,string5,string6")
                o.WriteLine("key5@ssf:string7,string8,string9=string7,string8,string9")
                o.WriteLine("key5=string10")

                o.WriteLine("key6@dcf:>0&dcf:<100.1=100.1")
                o.WriteLine("key6@dcf:>100.1&dcf:<200.2=200.2")
                o.WriteLine("key6@dcf:>200.2&dcf:<300.3=300.3")
                o.WriteLine("key6@dcf:>300.3&dcf:<400.4=400.4")
                o.WriteLine("key6=500.5")

                o.WriteLine("write_times=" + Convert.ToString(_inc(write_times)))
            End Using
        End Sub
    End Class

    Private writer As config_writer

    Private Shared Function machine_type() As String
        If Environment.ProcessorCount() > 7 Then
            Return "great"
        End If
        If Environment.ProcessorCount() > 3 Then
            Return "powerful"
        End If
        If Environment.ProcessorCount() > 2 Then
            Return "strange"
        End If
        If Environment.ProcessorCount() > 1 Then
            Return "normal"
        End If
        Return "lowend"
    End Function

    Private Function s() As sections
        Return c.default()(writer.file)("section")
    End Function

    Public Overrides Function prepare() As Boolean
        If Not MyBase.prepare() Then
            Return False
        End If
        writer = New config_writer()
        writer.write()
        Return [default]().load(seconds_to_milliseconds(100), writer.file)
    End Function

    Public Overrides Function run() As Boolean
        assertion.equal(s()("buildmode"), envs.build)

        assertion.equal(s()("machine_type"), machine_type())

        assertion.equal(s()("key1", create_variants("spf", "!pattern1")), "pattern1")
        assertion.equal(s()("key1", create_variants("spf", "p!attern2")), "pattern2")
        assertion.equal(s()("key1", create_variants("spf", "pa!ttern3")), "pattern3")
        assertion.equal(s()("key1", create_variants("spf", "pattern4")), "key1 no match")

        assertion.equal(s()("key2", create_variants("spcf", "!pattern1")), "pattern1")
        assertion.equal(s()("key2", create_variants("spcf", "p!attern2")), "pattern2")
        assertion.equal(s()("key2", create_variants("spcf", "pa!ttern3")), "pattern3")
        assertion.equal(s()("key2", create_variants("spcf", "pattern4")), "key2 no match")

        assertion.equal(s()("key3", create_variants("sf", "string1")), "string1")
        assertion.equal(s()("key3", create_variants("sf", "string2")), "string2")
        assertion.equal(s()("key3", create_variants("sf", "string3")), "string3")
        assertion.equal(s()("key3", create_variants("sf", "string4")), "key3 no match")

        assertion.equal(s()("key4", create_variants("iif", rnd_int(0, 100))).to(Of Int32)(), 100)
        assertion.equal(s()("key4", create_variants("iif", rnd_int(100, 200))).to(Of Int32)(), 200)
        assertion.equal(s()("key4", create_variants("iif", rnd_int(200, 300))).to(Of Int32)(), 300)
        assertion.equal(s()("key4", create_variants("iif", rnd_int(300, 400))).to(Of Int32)(), 400)

        assertion.equal(s()("key5", create_variants("ssf", "string1")), "string1,string2,string3")
        assertion.equal(s()("key5", create_variants("ssf", "string2")), "string1,string2,string3")
        assertion.equal(s()("key5", create_variants("ssf", "string3")), "string1,string2,string3")
        assertion.equal(s()("key5", create_variants("ssf", "string4")), "string4,string5,string6")
        assertion.equal(s()("key5", create_variants("ssf", "string5")), "string4,string5,string6")
        assertion.equal(s()("key5", create_variants("ssf", "string6")), "string4,string5,string6")
        assertion.equal(s()("key5", create_variants("ssf", "string7")), "string7,string8,string9")
        assertion.equal(s()("key5", create_variants("ssf", "string8")), "string7,string8,string9")
        assertion.equal(s()("key5", create_variants("ssf", "string9")), "string7,string8,string9")
        assertion.equal(s()("key5", create_variants("ssf", "string10")), "string10")

        assertion.equal(s()("key6", create_variants("dcf", rnd_double(0, 100) + 0.1)).to(Of Double)(), 100.1)
        assertion.equal(s()("key6", create_variants("dcf", rnd_double(100.1, 200.1) + 0.1)).to(Of Double)(), 200.2)
        assertion.equal(s()("key6", create_variants("dcf", rnd_double(200.2, 300.2) + 0.1)).to(Of Double)(), 300.3)
        assertion.equal(s()("key6", create_variants("dcf", rnd_double(300.3, 400.3) + 0.1)).to(Of Double)(), 400.4)
        assertion.equal(s()("key6", create_variants("dcf", rnd_double(400.4, 500.4))).to(Of Double)(), 500.5)
        assertion.equal(s()("key6", create_variants("dcf", rnd_double(-100, -1))).to(Of Double)(), 500.5)
        assertion.equal(s()("key6", create_variants("dcf", 0)).to(Of Double)(), 500.5)
        assertion.equal(s()("key6", create_variants("dcf", 100.1)).to(Of Double)(), 500.5)
        assertion.equal(s()("key6", create_variants("dcf", 200.2)).to(Of Double)(), 500.5)
        assertion.equal(s()("key6", create_variants("dcf", 300.3)).to(Of Double)(), 500.5)

        assertion.equal(s()("write_times").to(Of Int32)(), 1)

        writer.write()
        assertion.is_true(sleep_wait_until(Function() s()("write_times").to(Of Int32)() = 2,
                                           100,
                                           seconds_to_milliseconds(10)))
        assertion.equal(s()("write_times").to(Of Int32)(), 2)
        Return True
    End Function

    Public Overrides Function finish() As Boolean
        Dim deleted As Boolean = True
        If Not writer Is Nothing Then
            c.default().unload(writer.file)
            sleep()
            deleted = assertion.is_true(do_(Function() As Boolean
                                                File.Delete(writer.file)
                                                Return True
                                            End Function,
                                            False))
            writer = Nothing
        End If
        Return deleted And MyBase.finish()
    End Function
End Class

<test>
Public NotInheritable Class variants_test
    <test>
    Private Shared Sub append_variants_rolls_back_on_failure()
        Dim v As New vector(Of pair(Of String, String))()
        assertion.is_true(v.append_variants("k1", "v1"))
        assertion.equal(v.size(), uint32_1)

        assertion.is_false(v.append_variants("k2", "v2", "k3", ""))
        assertion.is_false(v.append_variants("k2", "v2", "k3", Nothing))
        assertion.is_false(v.append_variants("k2", "v2", "", "v3"))
        assertion.is_false(v.append_variants("k2", "v2", Nothing, "v3"))
        assertion.is_false(v.append_variants("k2", "v2", "k3"))
        assertion.equal(v.size(), uint32_1)
        assertion.equal(v(0), pair.of("k1", "v1"))

        assertion.is_true(v.append_variants("k2", "v2", "k3", "v3"))
        assertion.equal(v.size(), CUInt(3))
        assertion.equal(v(1), pair.of("k2", "v2"))
        assertion.equal(v(2), pair.of("k3", "v3"))
    End Sub

    <test>
    Private Shared Sub create_variants_preserves_output_on_failure()
        Dim original As vector(Of pair(Of String, String)) = create_variants("keep", "val")
        Dim r As vector(Of pair(Of String, String)) = original

        assertion.is_false(create_variants(r))
        assertion.reference_equal(r, original)
        assertion.equal(r.size(), uint32_1)
        assertion.equal(r(0), pair.of("keep", "val"))

        assertion.is_false(create_variants(r, "a", "1", "b"))
        assertion.reference_equal(r, original)

        assertion.is_false(create_variants(r, "a", "1", "b", ""))
        assertion.reference_equal(r, original)

        assertion.is_false(create_variants(CType(Nothing, map(Of String, String)), r))
        assertion.reference_equal(r, original)

        Dim bad_val As New map(Of String, String)()
        bad_val.emplace("a", "1")
        bad_val.emplace("b", "")
        assertion.is_false(bad_val.create_variants(r))
        assertion.reference_equal(r, original)
        assertion.equal(r.size(), uint32_1)
        assertion.equal(r(0), pair.of("keep", "val"))

        Dim bad_key As New map(Of String, String)()
        bad_key.emplace("a", "1")
        bad_key.emplace("", "2")
        assertion.is_false(create_variants(r, bad_key))
        assertion.reference_equal(r, original)

        Dim good As New map(Of String, String)()
        good.emplace("x", "10")
        assertion.is_true(good.create_variants(r))
        assertion.equal(r.size(), uint32_1)
        assertion.equal(r(0), pair.of("x", "10"))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class section_extension_test
    <test>
    Private Shared Sub secondary_array_skips_missing_and_filtered_keys_without_user_error()
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        File.WriteAllLines(f, New String() {
            "env=string",
            "[sec]",
            "nums=n1 missing filtered n2",
            "nums_with_bad=n1 missing filtered bad n2",
            "strs=s1 missing filtered s2",
            "n1=10",
            "n2=20",
            "filtered@env:prod=30",
            "bad=not_an_int",
            "s1=alpha",
            "s2=beta"
        })
        Using defer.to(Sub()
                           c.default().unload(f)
                           sleep()
                           If File.Exists(f) Then
                               File.Delete(f)
                           End If
                       End Sub)
            assertion.is_true(c.default().load(seconds_to_milliseconds(10), f))
            Dim secs As vector(Of section) = c.default()(f).[get]("sec")
            assertion.equal(secs.size(), uint32_1)
            Dim sec As section = secs(0)

            Dim dev As vector(Of pair(Of String, String)) = create_variants("env", "dev")
            Dim prod As vector(Of pair(Of String, String)) = create_variants("env", "prod")

            Dim dev_nums As vector(Of Int32) = Nothing
            Dim dev_nums_log As String = error_event.capture_log(error_type.user,
                                                                 Sub()
                                                                     dev_nums = sec.secondary_array(Of Int32)("nums", dev)
                                                                 End Sub)
            assertion.equal(dev_nums_log, "")
            assertion.array_equal(+dev_nums, New Int32() {10, 20})

            Dim dev_strs As vector(Of String) = Nothing
            Dim dev_strs_log As String = error_event.capture_log(error_type.user,
                                                                 Sub()
                                                                     dev_strs = sec.secondary_array(Of String)("strs", dev)
                                                                 End Sub)
            assertion.equal(dev_strs_log, "")
            assertion.array_equal(+dev_strs, New String() {"alpha", "beta"})

            Dim prod_nums As vector(Of Int32) = Nothing
            Dim prod_nums_log As String = error_event.capture_log(error_type.user,
                                                                  Sub()
                                                                      prod_nums = sec.secondary_array(Of Int32)("nums", prod)
                                                                  End Sub)
            assertion.equal(prod_nums_log, "")
            assertion.array_equal(+prod_nums, New Int32() {10, 30, 20})

            Dim prod_strs As vector(Of String) = Nothing
            Dim prod_strs_log As String = error_event.capture_log(error_type.user,
                                                                  Sub()
                                                                      prod_strs = sec.secondary_array(Of String)("strs", prod)
                                                                  End Sub)
            assertion.equal(prod_strs_log, "")
            assertion.array_equal(+prod_strs, New String() {"alpha", "30", "beta"})

            Dim bad_nums As vector(Of Int32) = Nothing
            Dim bad_log As String = error_event.capture_log(error_type.user,
                                                            Sub()
                                                                bad_nums = sec.secondary_array(Of Int32)("nums_with_bad", dev)
                                                            End Sub)
            assertion.array_equal(+bad_nums, New Int32() {10, 20})
            assertions.of(bad_log).contains("Failed to convert parameter not_an_int to ")
            assertion.is_false(bad_log.Contains("Failed to convert parameter  to "))
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

Public NotInheritable Class configuration_unload_test
    Inherits [case]

    Public Overrides Function reserved_processors() As Int16
        Return CShort(Environment.ProcessorCount())
    End Function

    Public Overrides Function run() As Boolean
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        Dim never_loaded As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        Dim ctor_calls As Int32 = 0
        Dim created As New vector(Of osi.service.dataprovider.dataprovider(Of config))()
        Dim cfg As New c.configuration(
            provider_ctor:=Function(ByVal file As String,
                                    ByVal loader As osi.service.dataprovider.idataloader(Of config),
                                    ByVal loader_name As String) As osi.service.dataprovider.dataprovider(Of config)
                               ctor_calls += 1
                               Dim r As osi.service.dataprovider.dataprovider(Of config) =
                                   config_dataprovider.generate(file, loader, loader_name)
                               created.emplace_back(r)
                               Return r
                           End Function)
        File.WriteAllLines(f, New String() {"[sec]", "k=v1"})
        Using defer.to(Sub()
                           cfg.unload(f)
                           Dim i As UInt32 = uint32_0
                           While i < created.size()
                               created(i).expire()
                               created(i).waitfor_stop()
                               i += uint32_1
                           End While
                           If File.Exists(f) Then
                               File.Delete(f)
                           End If
                       End Sub)
            Dim count_before As UInt32 = osi.service.dataprovider.collection.dataprovider_count()
            cfg.unload(never_loaded)
            cfg.unload(Nothing)
            cfg.unload("")
            assertion.equal(ctor_calls, 0)
            assertion.equal(osi.service.dataprovider.collection.dataprovider_count(), count_before)

            assertion.is_true(cfg.load(seconds_to_milliseconds(10), f))
            assertion.equal(cfg(f)("sec")("k"), "v1")
            Dim calls_after_load As Int32 = ctor_calls
            Dim count_after_load As UInt32 = osi.service.dataprovider.collection.dataprovider_count()

            ' Unload via non-normalized equivalent path, then duplicate unload must be a no-op.
            Dim alt_path As String = Path.Combine(Path.GetDirectoryName(f), ".", Path.GetFileName(f))
            cfg.unload(alt_path)
            assertion.equal(ctor_calls, calls_after_load)
            assertion.equal(osi.service.dataprovider.collection.dataprovider_count(), count_after_load)

            cfg.unload(f)
            assertion.equal(ctor_calls, calls_after_load)
            assertion.equal(osi.service.dataprovider.collection.dataprovider_count(), count_after_load)

            File.WriteAllLines(f, New String() {"[sec]", "k=v2"})
            assertion.is_true(cfg.load(seconds_to_milliseconds(10), f))
            assertion.equal(cfg(f)("sec")("k"), "v2")
            assertion.more(ctor_calls, calls_after_load)
        End Using
        Return True
    End Function
End Class
