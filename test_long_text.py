import re
import unittest
from unittest.mock import patch
import editor
import listener


class LongText(unittest.TestCase):
    def test_boundaries(self):
        for text in ["甲"*319+"API_3.14.2"+"乙"*500, "甲"*170+"。"+"乙"*200,
                     "甲"*299+"... "+ "乙"*400, "我哋開會。"*1500,
                     "明天 3 點。\r\n\n  Next time?  ", "冇"*10000, "A"*1500]:
            parts=list(editor.segments(text))
            self.assertEqual("".join(parts),text)
            self.assertTrue(all(parts))
            if "API" in text:self.assertTrue(any("API_3.14.2" in p for p in parts))
            if "..." in text:self.assertTrue(any("..." in p for p in parts))
        self.assertEqual(next(editor.segments("甲"*170+"。"+"乙"*200)),"甲"*170+"。")

    def test_one_result(self):
        for length in (449,450,451,3000,12000):
            text="甲"*length
            with patch.object(editor,"_edit_piece",side_effect=lambda s,m:s.replace("甲","乙")),patch.object(listener,"send") as send:
                listener.deliver(text,"formal")
                results=[c.args for c in send.call_args_list if c.args[0]!="progress"]
                self.assertEqual(results,[("editing",text),("edited","乙"*length)])

    def test_failed_piece_only(self):
        text="甲"*210+"。\n"+"乙"*230+"。\n"+"丙"*270+"。"
        def model(s,m):
            if s.startswith("乙"):raise TimeoutError
            return s.replace("甲","丁").replace("丙","戊")
        with patch.object(editor,"_edit_piece",side_effect=model),patch.object(listener,"send") as send:
            listener.deliver(text,"yue")
            self.assertEqual(send.call_args.args,("mixed",text.replace("甲","丁").replace("丙","戊")))
            self.assertEqual([c.args[1] for c in send.call_args_list if c.args[0]=="progress"],["1 / 3","2 / 3","3 / 3"])

    def test_numbers_and_english(self):
        with patch.object(editor,"_edit_piece",return_value="唔好改 API 5.3。"):
            self.assertEqual(editor.edit("唔好改 API 3.5。","formal"),"唔好改 API 3.5。")

    def test_simplified(self):
        for mode in ("raw","formal","yue"):
            with patch.object(listener,"send") as send,patch.object(editor,"edit_long",return_value=("開會 API 3.5",False)):
                listener.deliver("聽日…","%s simplified"%mode)
                self.assertEqual(send.call_args_list[0].args[1],"聽日...")
                self.assertEqual(send.call_args.args[1],"听日..." if mode=="raw" else "开会 API 3.5")

    def test_unedited(self):
        with patch.object(listener,"send") as send,patch.object(editor,"edit_long") as edit:
            listener.deliver("三點…","raw")
            send.assert_called_once_with("text","三點...")
            edit.assert_not_called()


if __name__=="__main__":
    unittest.main()
