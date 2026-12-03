
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.selector
Imports osi.service.sharedtransmitter
Imports osi.service.transmitter

<test>
Public NotInheritable Class default_functor_test
    Private NotInheritable Class dummy_sender
        Inherits sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).exclusive_sender

        Public Sub New(ByVal dev As ref_instance(Of Object), ByVal remote As const_pair(Of Byte, Byte))
            MyBase.New(dev, remote)
        End Sub

        Public Overrides Function send(ByVal i As Int32) As event_comb
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class test_functor
        Inherits sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).default_functor

        Public return_null As Boolean

        Public Overrides Function is_valid_port(ByVal id As Byte) As Boolean
            Return True
        End Function

        Public Overrides Function accept_new_component(ByVal p As Int32) As Boolean
            Return True
        End Function

        Public Overrides Function create_component(ByVal p As Int32,
                                                   ByVal id As Byte,
                                                   ByRef o As Object) As Boolean
            o = New Object()
            Return True
        End Function

        Public Overrides Sub dispose_component(ByVal c As Object)
        End Sub

        Protected Overrides Function create_sender(
                ByVal dev As ref_instance(Of Object),
                ByVal remote As const_pair(Of Byte, Byte)) _
                As sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).exclusive_sender
            If return_null Then
                Return Nothing
            End If
            Return New dummy_sender(dev, remote)
        End Function
    End Class

    <test>
    Private Shared Sub create_sender_returns_false_when_override_returns_nothing()
        Dim f As New test_functor()
        Dim dev As ref_instance(Of Object) = ref_instance.[New](Function() As Object
                                                                    Return New Object()
                                                                End Function)
        Dim remote As const_pair(Of Byte, Byte) = const_pair.emplace_of(CByte(1), CByte(2))
        Dim o As sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).exclusive_sender = Nothing

        f.return_null = True
        assertion.is_false(f.create_sender(0, CByte(1), dev, remote, o))
        assertion.is_null(o)

        f.return_null = False
        assertion.is_true(f.create_sender(0, CByte(1), dev, remote, o))
        assertion.is_not_null(o)
    End Sub

    Private NotInheritable Class failing_collection
        Implements sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).collection

        Public Function [New](ByVal p As Int32,
                              ByRef local_port As Byte,
                              ByRef o As ref_instance(Of Object)) As Boolean _
                             Implements sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).collection.[New]
            Return False
        End Function

        Public Function [New](ByVal p As Int32,
                              ByVal local_port As Byte,
                              ByVal i As ref_instance(Of Object),
                              ByRef dispenser As dispenser(Of Int32, const_pair(Of Byte, Byte))) As Boolean _
                             Implements sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).collection.[New]
            Return False
        End Function
    End Class

    <test>
    Private Shared Sub creator_with_functor_handles_missing_remote_and_failed_collection()
        Dim f As New test_functor()
        Dim remote As const_pair(Of Byte, Byte) = const_pair.emplace_of(CByte(1), CByte(2))

        Dim no_remote As sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator =
            sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator.[New]().with_functor(f)
        assertion.is_false(no_remote.valid())
        assertion.is_false(no_remote.create().is_valid())

        Dim failed_collection As sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator =
            sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator.[New]().
                with_remote(remote).
                with_collection(New failing_collection()).
                with_functor(f)
        assertion.is_false(failed_collection.valid())
        assertion.is_false(failed_collection.create().is_valid())

        Dim dev As ref_instance(Of Object) = ref_instance.[New](Function() As Object
                                                                    Return New Object()
                                                                End Function)
        Dim dev_no_remote As sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator =
            sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator.[New]().
                with_component_ref(dev).
                with_functor(f)
        assertion.is_false(dev_no_remote.valid())
        assertion.is_false(dev_no_remote.create().is_valid())
    End Sub

    Private NotInheritable Class recording_accepter
        Inherits dispenser(Of Int32, const_pair(Of Byte, Byte)).accepter

        Public Overrides Function accept(ByVal remote As const_pair(Of Byte, Byte)) As Boolean
            Return True
        End Function
    End Class

    <test>
    Private Shared Sub disposer_detaches_and_unsubscribes_before_disposing_component()
        Dim pump As New slimqless2_event_sync_T_pump(Of pair(Of Int32, const_pair(Of Byte, Byte)))()
        Dim disp As dispenser(Of Int32, const_pair(Of Byte, Byte)) =
            dispenser.[New](event_sync_T_pump_T_receiver_adapter.[New](pump), 10)
        Dim acc As New recording_accepter()
        Dim remote As const_pair(Of Byte, Byte) = const_pair.emplace_of(CByte(1), CByte(2))

        Dim component_disposed As Boolean = False
        Dim binding_count_at_dispose As UInt32 = max_uint32
        Dim dev As ref_instance(Of Object) = ref_instance.[New](
            Function() As Object
                Return New Object()
            End Function,
            uint32_0,
            Sub(ByVal o As Object)
                component_disposed = True
                binding_count_at_dispose = disp.binding_count()
            End Sub)

        Dim st As sharedtransmitter(Of Byte, Byte, Object, Int32, Int32) =
            sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).creator.[New]().
                with_component_ref(dev).
                with_local_port(CByte(1)).
                with_remote(remote).
                with_sender(New dummy_sender(dev, remote)).
                with_accepter(acc).
                with_dispenser(disp).
                create()
        assertion.is_true(st.is_valid())
        assertion.equal(disp.binding_count(), uint32_1)

        acc.raise(42, remote)
        assertion.is_true(async_sync(st.receiver.sense(0)))
        Dim received As New ref(Of Int32)()
        assertion.is_true(async_sync(st.receiver.receive(received)))
        assertion.equal(+received, 42)

        st.dispose()
        disp.wait_for_stop()

        assertion.is_true(component_disposed)
        assertion.equal(binding_count_at_dispose, uint32_0)
        assertion.equal(disp.binding_count(), uint32_0)

        acc.raise(99, remote)
        assertion.is_false(async_sync(st.receiver.sense(0)))
    End Sub

    Private NotInheritable Class ip_test_functor
        Inherits sharedtransmitter(Of UInt16, Net.IPAddress, Object, Int32, Int32).default_functor

        Public Overrides Function is_valid_port(ByVal id As UInt16) As Boolean
            Return True
        End Function

        Public Overrides Function accept_new_component(ByVal p As Int32) As Boolean
            Return True
        End Function

        Public Overrides Function create_component(ByVal p As Int32,
                                                   ByVal id As UInt16,
                                                   ByRef o As Object) As Boolean
            o = New Object()
            Return True
        End Function

        Public Overrides Sub dispose_component(ByVal c As Object)
        End Sub

        Protected Overrides Function create_sender(
                ByVal dev As ref_instance(Of Object),
                ByVal remote As const_pair(Of Net.IPAddress, UInt16)) _
                As sharedtransmitter(Of UInt16, Net.IPAddress, Object, Int32, Int32).exclusive_sender
            Return Nothing
        End Function
    End Class

    <test>
    Private Shared Sub default_accepter_handles_non_comparable_address_type()
        Dim f As New ip_test_functor()
        Dim acc As dispenser(Of Int32, const_pair(Of Net.IPAddress, UInt16)).accepter =
            f.new_accepter(0, const_pair.emplace_of(Net.IPAddress.Parse("127.0.0.1"), 8080US))
        assertion.is_not_null(acc)
        assertion.is_true(acc.accept(const_pair.emplace_of(Net.IPAddress.Parse("127.0.0.1"), 8080US)))
        assertion.is_false(acc.accept(const_pair.emplace_of(Net.IPAddress.Parse("127.0.0.2"), 8080US)))
        assertion.is_false(acc.accept(const_pair.emplace_of(Net.IPAddress.Parse("127.0.0.1"), 8081US)))
        assertion.is_false(acc.accept(Nothing))
    End Sub

    Private NotInheritable Class controllable_collection
        Implements sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).collection

        Public ReadOnly created_component As ref_instance(Of Object)
        Public ReadOnly created_dispenser As dispenser(Of Int32, const_pair(Of Byte, Byte))
        Public fail_dispenser As Boolean

        Public Sub New(ByVal created_component As ref_instance(Of Object),
                       ByVal created_dispenser As dispenser(Of Int32, const_pair(Of Byte, Byte)))
            Me.created_component = created_component
            Me.created_dispenser = created_dispenser
        End Sub

        Public Function [New](ByVal p As Int32,
                              ByRef local_port As Byte,
                              ByRef o As ref_instance(Of Object)) As Boolean _
                             Implements sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).collection.[New]
            local_port = CByte(7)
            o = created_component
            Return True
        End Function

        Public Function [New](ByVal p As Int32,
                              ByVal local_port As Byte,
                              ByVal i As ref_instance(Of Object),
                              ByRef dispenser As dispenser(Of Int32, const_pair(Of Byte, Byte))) As Boolean _
                             Implements sharedtransmitter(Of Byte, Byte, Object, Int32, Int32).collection.[New]
            If fail_dispenser Then
                Return False
            End If
            dispenser = created_dispenser
            Return True
        End Function
    End Class

    <test>
    Private Shared Sub collection_new_preserves_outputs_when_dispenser_creation_fails()
        Dim sentinel_comp As ref_instance(Of Object) = ref_instance.[New](Function() As Object
                                                                              Return New Object()
                                                                          End Function)
        Dim created_comp As ref_instance(Of Object) = ref_instance.[New](Function() As Object
                                                                             Return New Object()
                                                                         End Function)
        Dim sentinel_pump As New slimqless2_event_sync_T_pump(Of pair(Of Int32, const_pair(Of Byte, Byte)))()
        Dim sentinel_disp As dispenser(Of Int32, const_pair(Of Byte, Byte)) =
            dispenser.[New](event_sync_T_pump_T_receiver_adapter.[New](sentinel_pump), 10)
        Dim created_pump As New slimqless2_event_sync_T_pump(Of pair(Of Int32, const_pair(Of Byte, Byte)))()
        Dim created_disp As dispenser(Of Int32, const_pair(Of Byte, Byte)) =
            dispenser.[New](event_sync_T_pump_T_receiver_adapter.[New](created_pump), 10)
        Try
            Dim coll As New controllable_collection(created_comp, created_disp)
            Dim comp As ref_instance(Of Object) = sentinel_comp
            Dim disp As dispenser(Of Int32, const_pair(Of Byte, Byte)) = sentinel_disp

            coll.fail_dispenser = True
            assertion.is_false(coll.[New](0, comp, disp))
            assertion.reference_equal(comp, sentinel_comp)
            assertion.reference_equal(disp, sentinel_disp)

            coll.fail_dispenser = False
            assertion.is_true(coll.[New](0, comp, disp))
            assertion.reference_equal(comp, created_comp)
            assertion.reference_equal(disp, created_disp)
        Finally
            sentinel_disp.wait_for_stop()
            created_disp.wait_for_stop()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
