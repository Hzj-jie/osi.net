
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.envs
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class processor_test
    <test>
    Private Shared Sub address_width_matches_flags()
        assertion.equal(cpu_address_width, IntPtr.Size() * 8)
        assertion.equal(x64_cpu, Environment.Is64BitProcess())
        assertion.equal(x32_cpu, Not Environment.Is64BitProcess())
        assertion.not_equal(x64_cpu, x32_cpu)
    End Sub

    Private Sub New()
    End Sub
End Class
