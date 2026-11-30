
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml.onebound(Of Char)
Imports trainer = osi.service.ml.wordbreaker.cjk.trainer

Namespace wordbreaker.cjk
    <test>
    Public NotInheritable Class trainer_test
        <test>
        Private Shared Sub trains_cjk_bigrams_only()
            Dim m As model = trainer.train("北京欢迎你, hello 上海!")
            assertion.equal(m.affinity("北"c, "京"c), 1)
            assertion.equal(m.affinity("京"c, "欢"c), 1)
            assertion.equal(m.affinity("欢"c, "迎"c), 1)
            assertion.equal(m.affinity("迎"c, "你"c), 1)
            assertion.equal(m.affinity("上"c, "海"c), 1)
            assertion.equal(m.affinity("你"c, "上"c), 0)
            assertion.equal(m.affinity("h"c, "e"c), 0)
            assertion.equal(m.affinity("e"c, "l"c), 0)
            assertion.equal(m.affinity(","c, " "c), 0)
        End Sub

        <test>
        <command_line_specified>
        Private Shared Sub from_training_file()
            Dim m As model = trainer.train(IO.File.ReadLines("cjk.training.txt"))
            m.dump("cjk.model.bin")
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
