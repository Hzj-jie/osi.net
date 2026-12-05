
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.device
Imports osi.service.selector

Public Class device_test
    Inherits [case]

    Private Shared Function attach_case(ByVal attach_by_function As Boolean) As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(True, attach_by_function)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        mock_dev(Of device_test).close(d.get())
        assertion.is_false(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        Return True
    End Function

    Private Shared Function attach_case2(ByVal attach_by_function As Boolean) As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(True, attach_by_function)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        mock_dev(Of device_test).close(d.get())
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_2)
        Return True
    End Function

    Private Shared Function unattach_case() As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(False)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        mock_dev(Of device_test).close(d.get())
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        Return True
    End Function

    Private Shared Function unattach_case2() As Boolean
        mock_dev(Of device_test).reset()
        Dim d As idevice(Of mock_dev(Of device_test)) = mock_dev(Of device_test).create(False)
        assertion.is_false(d.closed())
        assertion.is_true(d.is_valid())
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_false(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_0)
        mock_dev(Of device_test).close(d.get())
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_true(d.get().closed())
        assertion.equal(d.get().close_times(), uint32_1)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return attach_case(True) AndAlso
               attach_case(False) AndAlso
               attach_case2(True) AndAlso
               attach_case2(False) AndAlso
               unattach_case() AndAlso
               unattach_case2()
    End Function
End Class

<attributes.test>
Public NotInheritable Class device_manager_erase_test
    Private Class base_item
    End Class

    Private NotInheritable Class sub_a
        Inherits base_item
    End Class

    Private NotInheritable Class sub_b
        Inherits base_item
    End Class

    <attributes.test>
    Private Shared Sub typed_erase_keeps_entry_on_type_mismatch()
        Dim key As String = guid_str()
        Dim a As New sub_a()
        assertion.is_true(manager(Of base_item).register(key, a))
        Try
            Dim wrong As sub_b = Nothing
            assertion.is_false(manager(Of base_item).erase(Of sub_b)(key, wrong))
            assertion.is_null(wrong)

            Dim cur As base_item = Nothing
            assertion.is_true(manager(Of base_item).get(key, cur))
            assertion.reference_equal(cur, a)

            Dim matched As sub_a = Nothing
            assertion.is_true(manager(Of base_item).erase(Of sub_a)(key, matched))
            assertion.reference_equal(matched, a)
            assertion.is_false(manager(Of base_item).get(key, cur))
        Finally
            manager(Of base_item).erase(key)
        End Try
    End Sub

    <attributes.test>
    Private Shared Sub device_manager_typed_retire_keeps_entry_on_type_mismatch()
        Dim key As String = guid_str()
        Dim base_dev As idevice(Of base_item) = (New base_item()).make_device()
        Dim a As device_adapter(Of base_item, base_item) = device_adapter.[New](base_dev, base_dev.get())
        assertion.is_true(device_manager(Of base_item).register(key, a))
        Try
            Dim wrong As delegate_device(Of base_item) = Nothing
            assertion.is_false(device_manager(Of base_item).retire(Of delegate_device(Of base_item))(key, wrong))
            assertion.is_null(wrong)
            assertion.is_false(a.closed())
            assertion.is_true(a.idevice_is_valid())

            Dim cur As idevice(Of base_item) = Nothing
            assertion.is_true(device_manager(Of base_item).get(key, cur))
            assertion.reference_equal(cur, a)

            Dim matched As device_adapter(Of base_item, base_item) = Nothing
            assertion.is_true(device_manager(Of base_item).retire(Of device_adapter(Of base_item, base_item))(key, matched))
            assertion.reference_equal(matched, a)
            assertion.is_true(a.closed())
            assertion.is_false(a.idevice_is_valid())
            assertion.is_false(device_manager(Of base_item).get(key, cur))
        Finally
            device_manager(Of base_item).retire(key)
        End Try
    End Sub

    <attributes.test>
    Private Shared Sub device_pool_manager_typed_retire_keeps_entry_on_type_mismatch()
        Dim key As String = guid_str()
        Dim d As idevice(Of base_item) = (New base_item()).make_device()
        Dim p As singleton_device_pool(Of base_item) = singleton_device_pool.[New](d)
        assertion.is_true(device_pool_manager(Of base_item).register(key, p))
        Try
            Dim wrong As manual_pre_generated_device_pool(Of base_item) = Nothing
            assertion.is_false(
                device_pool_manager(Of base_item).retire(Of manual_pre_generated_device_pool(Of base_item))(key, wrong))
            assertion.is_null(wrong)
            assertion.is_false(p.expired())
            assertion.is_true(d.is_valid())

            Dim cur As idevice_pool(Of base_item) = Nothing
            assertion.is_true(device_pool_manager(Of base_item).get(key, cur))
            assertion.reference_equal(cur, p)

            Dim matched As singleton_device_pool(Of base_item) = Nothing
            assertion.is_true(
                device_pool_manager(Of base_item).retire(Of singleton_device_pool(Of base_item))(key, matched))
            assertion.reference_equal(matched, p)
            assertion.is_true(p.expired())
            assertion.is_true(d.closed())
            assertion.is_false(device_pool_manager(Of base_item).get(key, cur))
        Finally
            device_pool_manager(Of base_item).retire(key)
        End Try
    End Sub

    <attributes.test>
    Private Shared Sub device_pool_manager_release_preserves_output_on_failure()
        Dim key As String = guid_str()
        Dim d As idevice(Of base_item) = (New base_item()).make_device()
        Dim p As singleton_device_pool(Of base_item) = singleton_device_pool.[New](d)
        Dim sentinel_dev As idevice(Of base_item) = (New base_item()).make_device()
        Dim sentinel As singleton_device_pool(Of base_item) = singleton_device_pool.[New](sentinel_dev)
        assertion.is_true(device_pool_manager(Of base_item).register(key, p))
        Try
            Dim closed_dev1 As idevice(Of base_item) = (New base_item()).make_device()
            closed_dev1.close()
            Dim closed_dev2 As idevice(Of base_item) = (New base_item()).make_device()
            closed_dev2.close()

            Dim p_iface As idevice_pool(Of base_item) = sentinel
            assertion.is_false(device_pool_manager(Of base_item).release(key, Nothing, p_iface))
            assertion.reference_equal(p_iface, sentinel)
            assertion.is_false(device_pool_manager(Of base_item).release(key, closed_dev1, p_iface))
            assertion.reference_equal(p_iface, sentinel)

            Dim p_typed As singleton_device_pool(Of base_item) = sentinel
            assertion.is_false(
                device_pool_manager(Of base_item).release(Of singleton_device_pool(Of base_item))(key, Nothing, p_typed))
            assertion.reference_equal(p_typed, sentinel)
            assertion.is_false(
                device_pool_manager(Of base_item).release(Of singleton_device_pool(Of base_item))(key, closed_dev2, p_typed))
            assertion.reference_equal(p_typed, sentinel)

            Dim leased1 As idevice(Of base_item) = Nothing
            assertion.is_true(device_pool_manager(Of base_item).get(key, leased1))
            assertion.is_true(device_pool_manager(Of base_item).release(key, leased1, p_iface))
            assertion.reference_equal(p_iface, p)

            Dim leased2 As idevice(Of base_item) = Nothing
            assertion.is_true(device_pool_manager(Of base_item).get(key, leased2))
            assertion.is_true(
                device_pool_manager(Of base_item).release(Of singleton_device_pool(Of base_item))(key, leased2, p_typed))
            assertion.reference_equal(p_typed, p)
        Finally
            device_pool_manager(Of base_item).retire(key)
            sentinel.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class device_exporter_exported_count_test
    Private NotInheritable Class item
    End Class

    <attributes.test>
    Private Shared Sub manual_exporter_rejected_inject_closes_and_does_not_increment_exported()
        Dim m As New manual_device_exporter(Of item)()
        Dim d1 As idevice(Of item) = (New item()).make_device()
        assertion.is_false(m.inject(d1))
        assertion.is_true(d1.closed())
        assertion.equal(m.exported(), uint32_0)

        AddHandler m.new_device_exported, Sub(d As idevice(Of item), ByRef export_result As Boolean)
                                              export_result = False
                                          End Sub
        Dim d2 As idevice(Of item) = (New item()).make_device()
        assertion.is_false(m.inject(d2))
        assertion.is_true(d2.closed())
        assertion.equal(m.exported(), uint32_0)

        Dim m2 As New manual_device_exporter(Of item)()
        AddHandler m2.new_device_exported, Sub(d As idevice(Of item), ByRef export_result As Boolean)
                                               export_result = True
                                           End Sub
        Dim d3 As idevice(Of item) = (New item()).make_device()
        assertion.is_true(m2.inject(d3))
        assertion.is_false(d3.closed())
        assertion.equal(m2.exported(), uint32_1)
        d3.close()
    End Sub

    <attributes.test>
    Private Shared Sub auto_exporter_retries_after_rejected_exports()
        Dim creator As idevice_creator(Of item) =
            delegate_device_creator.[New](Function() As item
                                              Return New item()
                                          End Function)
        Dim e As auto_device_exporter(Of item) =
            auto_device_exporter.[New](creator,
                                       check_interval_ms:=10,
                                       failure_wait_ms:=10,
                                       max_concurrent_generations:=1)
        Dim attempts As New atomic_int()
        Dim accepted As New atomic_int()
        Dim rejected As New qless2(Of idevice(Of item))()
        Dim accepted_devs As New qless2(Of idevice(Of item))()
        AddHandler e.new_device_exported, Sub(d As idevice(Of item), ByRef export_result As Boolean)
                                              If attempts.increment() <= 2 Then
                                                  rejected.emplace(d)
                                                  export_result = False
                                              Else
                                                  accepted_devs.emplace(d)
                                                  accepted.increment()
                                                  export_result = True
                                              End If
                                          End Sub
        assertion.is_true(e.start())
        Try
            e.require(CUInt(2))
            Dim deadline As Int64 = nowadays.milliseconds() + seconds_to_milliseconds(5)
            While e.exported() < CUInt(2) AndAlso nowadays.milliseconds() < deadline
                Thread.Yield()
            End While
        Finally
            assertion.is_true(e.stop())
            e.wait_for_stop()
        End Try

        assertion.equal(+attempts, 4)
        assertion.equal(+accepted, 2)
        assertion.equal(e.exported(), CUInt(2))

        Dim dev As idevice(Of item) = Nothing
        Dim rejected_count As Int32 = 0
        While rejected.pop(dev)
            assertion.is_true(dev.closed())
            rejected_count += 1
        End While
        assertion.equal(rejected_count, 2)

        Dim accepted_count As Int32 = 0
        While accepted_devs.pop(dev)
            assertion.is_false(dev.closed())
            dev.close()
            accepted_count += 1
        End While
        assertion.equal(accepted_count, 2)
    End Sub

    <attributes.test>
    Private Shared Sub container_create_fallback_on_exhausted_pool()
        Dim key As String = guid_str()
        Dim pool As delay_generate_device_pool(Of item) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As item
                                                                               Return New item()
                                                                           End Function),
                                             uint32_1)
        Dim held As idevice(Of item) = Nothing
        assertion.is_true(pool.get(held))
        assertion.equal(pool.free_count(), uint32_0)
        assertion.is_true(device_pool_manager(Of item).register(key, pool))
        Try
            Dim out_dev As idevice(Of item) = Nothing
            Dim out_pool As idevice_pool(Of item) = Nothing
            assertion.is_false(device_pool_manager(Of item).get(key, out_dev, out_pool))
            assertion.is_null(out_pool)

            Dim sentinel_pool As delay_generate_device_pool(Of item) =
                delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As item
                                                                                   Return New item()
                                                                               End Function),
                                                 uint32_1)
            Dim typed_pool As delay_generate_device_pool(Of item) = sentinel_pool
            assertion.is_false(device_pool_manager(Of item).get(key, out_dev, typed_pool))
            assertion.reference_equal(typed_pool, sentinel_pool)
            sentinel_pool.close()

            Dim fallback_item As New item()
            assertion.is_true(manager(Of item).register(key, fallback_item))
            Try
                Dim c As container(Of item) = Nothing
                assertion.is_true(container(Of item).create(key, c))
                assertion.reference_equal(c.instance(), fallback_item)
                assertion.is_null(c.device_pool())
                assertion.is_null(c.device())
                c.release()
                assertion.equal(pool.free_count(), uint32_0)
            Finally
                manager(Of item).erase(key)
            End Try

            Dim fallback_dev As idevice(Of item) = (New item()).make_device()
            assertion.is_true(device_manager(Of item).register(key, fallback_dev))
            Try
                Dim c As container(Of item) = Nothing
                assertion.is_true(container(Of item).create(key, c))
                assertion.reference_equal(c.device(), fallback_dev)
                assertion.reference_equal(c.instance(), fallback_dev.get())
                assertion.is_null(c.device_pool())
                c.release()
                assertion.equal(pool.free_count(), uint32_0)
                assertion.equal(pool.total_count(), uint32_1)
            Finally
                device_manager(Of item).retire(key)
            End Try
        Finally
            pool.release(held)
            device_pool_manager(Of item).retire(key)
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class device_creator_output_preservation_test
    <attributes.test>
    Private Shared Sub create_valid_device_preserves_output_on_failure()
        Dim sentinel As idevice(Of Int32) = (100).make_device()
        Dim o As idevice(Of Int32) = sentinel
        Try
            Dim fail_dummy As idevice(Of Int32) = (1).make_device()
            Dim failing_creator As idevice_creator(Of Int32) =
                delegate_device_creator.[New](Function(ByRef d As idevice(Of Int32)) As Boolean
                                                  d = fail_dummy
                                                  Return False
                                              End Function)
            assertion.is_false(failing_creator.create_valid_device(o))
            assertion.reference_equal(o, sentinel)
            fail_dummy.close()

            Dim null_creator As idevice_creator(Of Int32) =
                delegate_device_creator.[New](Function(ByRef d As idevice(Of Int32)) As Boolean
                                                  d = Nothing
                                                  Return True
                                              End Function)
            assertion.is_false(null_creator.create_valid_device(o))
            assertion.reference_equal(o, sentinel)

            Dim close_count As Int32 = 0
            Dim invalid_dev As idevice(Of Int32) =
                (2).make_device(validator:=Function(ByVal x As Int32) As Boolean
                                               Return False
                                           End Function,
                                closer:=Sub(ByVal x As Int32)
                                            close_count += 1
                                        End Sub)
            Dim invalid_creator As idevice_creator(Of Int32) =
                delegate_device_creator.[New](Function(ByRef d As idevice(Of Int32)) As Boolean
                                                  d = invalid_dev
                                                  Return True
                                              End Function)
            assertion.is_false(invalid_creator.create_valid_device(o))
            assertion.reference_equal(o, sentinel)
            assertion.equal(close_count, 1)

            Dim valid_dev As idevice(Of Int32) = (3).make_device()
            Dim valid_creator As idevice_creator(Of Int32) =
                delegate_device_creator.[New](Function(ByRef d As idevice(Of Int32)) As Boolean
                                                  d = valid_dev
                                                  Return True
                                              End Function)
            assertion.is_true(valid_creator.create_valid_device(o))
            assertion.reference_equal(o, valid_dev)
            valid_dev.close()
        Finally
            sentinel.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class delegate_device_status_retriever_test
    Private NotInheritable Class tracked_item
        Public validator_calls As Int32
        Public closer_calls As Int32
        Public identifier_calls As Int32
        Public checker_calls As Int32
    End Class

    Private NotInheritable Class item_validator
        Inherits __do(Of tracked_item, Boolean)

        Public Overrides Function at(ByRef k As tracked_item) As Boolean
            k.validator_calls += 1
            Return True
        End Function
    End Class

    Private NotInheritable Class item_closer
        Inherits __void(Of tracked_item)

        Public Overrides Sub at(ByRef i As tracked_item)
            i.closer_calls += 1
        End Sub
    End Class

    Private NotInheritable Class item_identifier
        Inherits __do(Of tracked_item, String)

        Public Overrides Function at(ByRef k As tracked_item) As String
            k.identifier_calls += 1
            Return "tracked-id"
        End Function
    End Class

    Private NotInheritable Class item_checker
        Inherits __void(Of tracked_item)

        Public Overrides Sub at(ByRef i As tracked_item)
            i.checker_calls += 1
        End Sub
    End Class

    <attributes.test>
    Private Shared Sub typed_retriever_forwards_checker_and_all_callbacks()
        Dim r As delegate_device_status_retriever(Of tracked_item, item_validator, item_closer, item_identifier, item_checker) =
            delegate_device_status_retriever(Of tracked_item, item_validator, item_closer, item_identifier, item_checker).instance
        Dim direct_item As New tracked_item()
        assertion.is_true(r.validate(direct_item))
        assertion.equal(r.identity(direct_item), "tracked-id")
        r.check(direct_item)
        r.close(direct_item)
        assertion.equal(direct_item.validator_calls, 1)
        assertion.equal(direct_item.identifier_calls, 1)
        assertion.equal(direct_item.checker_calls, 1)
        assertion.equal(direct_item.closer_calls, 1)

        Dim dev_item As New tracked_item()
        Dim dd As New delegate_device(Of tracked_item, item_validator, item_closer, item_identifier, item_checker)(dev_item)
        assertion.is_true(dd.idevice_is_valid())
        assertion.equal(DirectCast(dd, idevice(Of tracked_item)).identity(), "tracked-id")
        dd.idevice_check()
        dd.idevice_close()
        assertion.equal(dev_item.validator_calls, 2)
        assertion.equal(dev_item.identifier_calls, 1)
        assertion.equal(dev_item.checker_calls, 1)
        assertion.equal(dev_item.closer_calls, 1)

        Dim made_item As New tracked_item()
        Dim md As idevice(Of tracked_item) =
            _delegate_device.make_device(Of tracked_item, item_validator, item_closer, item_identifier, item_checker)(made_item)
        assertion.is_true(md.is_valid())
        assertion.equal(md.identity(), "tracked-id")
        md.check()
        md.close()
        assertion.equal(made_item.validator_calls, 2)
        assertion.equal(made_item.identifier_calls, 1)
        assertion.equal(made_item.checker_calls, 1)
        assertion.equal(made_item.closer_calls, 1)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class container_value_type_test
    <attributes.test>
    Private Shared Sub create_supports_value_types_across_all_managers()
        Dim pool_key As String = guid_str()
        Dim dev_key As String = guid_str()
        Dim zero_key As String = guid_str()
        Dim val_key As String = guid_str()
        Dim pool As delay_generate_device_pool(Of Int32) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Int32
                                                                               Return 42
                                                                           End Function),
                                             uint32_1)
        Dim dev As idevice(Of Int32) = (77).make_device()
        assertion.is_true(device_pool_manager(Of Int32).register(pool_key, pool))
        assertion.is_true(device_manager(Of Int32).register(dev_key, dev))
        assertion.is_true(manager(Of Int32).register(zero_key, 0))
        assertion.is_true(manager(Of Int32).register(val_key, 99))
        Try
            Dim c As container(Of Int32) = Nothing
            assertion.is_true(container(Of Int32).create(pool_key, c))
            assertion.equal(+c, 42)
            assertion.equal(c.instance(), 42)
            assertion.reference_equal(c.device_pool(), pool)
            assertion.is_not_null(c.device())
            assertion.equal(c.device().get(), 42)
            assertion.equal(pool.free_count(), uint32_0)
            c.release()
            assertion.is_true(c.released())
            assertion.equal(pool.free_count(), uint32_1)

            c = Nothing
            assertion.is_true(container(Of Int32).create(dev_key, c))
            assertion.equal(+c, 77)
            assertion.equal(c.instance(), 77)
            assertion.reference_equal(c.device(), dev)
            assertion.is_null(c.device_pool())
            c.release()

            c = Nothing
            assertion.is_true(container(Of Int32).create(zero_key, c))
            assertion.equal(+c, 0)
            assertion.equal(c.instance(), 0)
            assertion.is_null(c.device())
            assertion.is_null(c.device_pool())
            c.release()

            c = Nothing
            assertion.is_true(container(Of Int32).create(val_key, c))
            assertion.equal(+c, 99)
            assertion.equal(c.instance(), 99)
            assertion.is_null(c.device())
            assertion.is_null(c.device_pool())
            c.release()

            Dim sentinel As container(Of Int32) = c
            assertion.is_false(container(Of Int32).create(guid_str(), c))
            assertion.reference_equal(c, sentinel)
        Finally
            device_pool_manager(Of Int32).retire(pool_key)
            device_manager(Of Int32).retire(dev_key)
            manager(Of Int32).erase(zero_key)
            manager(Of Int32).erase(val_key)
        End Try
    End Sub

    <type_attribute()>
    Private NotInheritable Class adapt_src
        Shared Sub New()
            type_attribute.of(Of adapt_src)().set(New Object())
        End Sub
    End Class

    Private NotInheritable Class stub_async_creator
        Implements iasync_device_creator(Of adapt_src)

        Public next_result As Boolean
        Public next_dev As idevice(Of async_getter(Of adapt_src))

        Public Function create(ByRef o As idevice(Of async_getter(Of adapt_src))) As Boolean _
                              Implements idevice_creator(Of async_getter(Of adapt_src)).create
            o = next_dev
            Return next_result
        End Function
    End Class

    Private NotInheritable Class tracking_src_device
        Implements idevice(Of async_getter(Of adapt_src))

        Private ReadOnly ag As async_getter(Of adapt_src)
        Public close_count As Int32

        Public Event closing() Implements idevice.closing

        Public Sub New(ByVal ag As async_getter(Of adapt_src))
            Me.ag = ag
        End Sub

        Public Sub close() Implements idevice.close
            close_count += 1
            RaiseEvent closing()
        End Sub

        Public Function closed() As Boolean Implements idevice.closed
            Return close_count > 0
        End Function

        Public Function identity() As String Implements idevice.identity
            Return "tracking-src"
        End Function

        Public Function is_valid() As Boolean Implements idevice.is_valid
            Return Not closed()
        End Function

        Public Sub check() Implements idevice.check
        End Sub

        Public Function [get]() As async_getter(Of adapt_src) Implements idevice(Of async_getter(Of adapt_src)).get
            Return ag
        End Function
    End Class

    <attributes.test>
    Private Shared Sub iasync_device_creator_adapter_rejects_null_and_closes_on_adapt_failure()
        Dim src As New stub_async_creator()
        Dim adapter As idevice_creator(Of String) =
            device_creator_adapter.[New](Of adapt_src, String)(
                src,
                Function(ByVal x As adapt_src) As String
                    Return "ok"
                End Function,
                Function(ByVal g As async_getter(Of String)) As String
                    Return "adapted"
                End Function)
        Dim sentinel As idevice(Of String) = "keep".make_device()
        Try
            Dim out_dev As idevice(Of String) = sentinel
            src.next_result = True
            src.next_dev = Nothing
            assertion.is_false(adapter.create(out_dev))
            assertion.reference_equal(out_dev, sentinel)

            Dim null_ag_dev As New tracking_src_device(Nothing)
            src.next_dev = null_ag_dev
            assertion.is_false(adapter.create(out_dev))
            assertion.equal(null_ag_dev.close_count, 1)
            assertion.reference_equal(out_dev, sentinel)

            Dim throwing_adapter As idevice_creator(Of String) =
                device_creator_adapter.[New](Of adapt_src, String)(
                    src,
                    Function(ByVal x As adapt_src) As String
                        Return "ok"
                    End Function,
                    Function(ByVal g As async_getter(Of String)) As String
                        Throw New InvalidOperationException("injected_adapt_error")
                    End Function)
            Dim valid_ag As async_getter(Of adapt_src) =
                New async_thread_safe_lazier(Of adapt_src)(Function(ByVal r As ref(Of adapt_src)) As osi.root.procedure.event_comb
                                                               Return osi.root.procedure.sync_async(Sub()
                                                                                                        r.set(New adapt_src())
                                                                                                    End Sub)
                                                           End Function)
            Dim throw_dev As New tracking_src_device(valid_ag)
            src.next_dev = throw_dev
            Dim threw As Boolean = False
            Try
                throwing_adapter.create(out_dev)
            Catch ex As InvalidOperationException
                threw = (ex.Message() = "injected_adapt_error")
            End Try
            assertion.is_true(threw)
            assertion.equal(throw_dev.close_count, 1)
            assertion.reference_equal(out_dev, sentinel)

            Dim ok_dev As New tracking_src_device(valid_ag)
            src.next_dev = ok_dev
            assertion.is_true(adapter.create(out_dev))
            assertion.equal(ok_dev.close_count, 0)
            assertion.equal(out_dev.get(), "adapted")
            out_dev.close()
            assertion.equal(ok_dev.close_count, 1)
        Finally
            sentinel.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
