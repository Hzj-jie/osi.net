
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.selector
Imports osi.service.sharedtransmitter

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

    Private Sub New()
    End Sub
End Class
