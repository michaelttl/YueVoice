import base64
import io
import unittest
import tempfile
from pathlib import Path
from unittest.mock import patch, Mock
import listener
import editor


class Features(unittest.TestCase):
    def setUp(self):
        root = tempfile.TemporaryDirectory()
        self.addCleanup(root.cleanup)
        change = patch.object(listener, "ROOT", Path(root.name))
        change.start()
        self.addCleanup(change.stop)

    def test_substitute(self):
        rules = [["git", "Git"], ["Git Hub", "GitHub"], ["GitHub", "GH"],
                 ["月聲", "粵聲"], ["C++", "CPP"], ["dot.net", ".NET"]]
        self.assertEqual(listener.substitute("月聲用git hub, GITHUB digital a_git git C++ dot.net", rules),
                         "粵聲用GitHub, GH digital a_git Git CPP .NET")
        self.assertEqual(listener.substitute("abc", [["abc", ""]]), "")
        with self.assertRaises(ValueError):
            listener.substitute("A", [["A", "b"], ["a", "c"]])

    def test_order_and_original(self):
        (listener.ROOT/"rules.json").write_text('{"Enabled":true,"Rows":[["月聲","粵聲"]]}',encoding="utf8")
        with patch.object(listener, "send") as send,patch.object(editor,"edit_long",return_value=("月聲測試",False)):
            listener.deliver("原文","formal simplified")
            self.assertEqual([c.args for c in send.call_args_list],[("editing","原文"),("edited","粤声测试")])
            listener.deliver("月聲","raw")
            self.assertEqual([c.args for c in send.call_args_list[-2:]],[("source","月聲"),("text","粵聲")])

    def test_device_identity(self):
        sd = Mock()
        sd.query_hostapis.return_value=[dict(name="Windows WASAPI")]
        dev=dict(max_input_channels=1,name="咪",hostapi=0)
        sd.query_devices.return_value=[dict(max_input_channels=0),dev]
        name="咪 [Windows WASAPI]"
        (listener.ROOT/"preferences.ini").write_text("mic="+base64.b64encode(name.encode()).decode())
        self.assertEqual(listener.selected_device(sd,listener.mic_name()),1)
        self.assertIsNone(listener.selected_device(sd,""))
        with self.assertRaises(ValueError):
            listener.selected_device(sd,"not connected")
        sd.query_devices.return_value=[dev,dev]
        with self.assertRaises(ValueError):
            listener.selected_device(sd,name)

    def test_meter(self):
        from unittest.mock import MagicMock
        import struct
        sd=MagicMock()
        sd.query_devices.return_value={"default_samplerate":48000}
        sd.RawInputStream.return_value.__enter__.return_value.read.return_value=(struct.pack("ff",0.25,0),False)
        with patch("sys.stdout",new_callable=io.StringIO) as lines:
            listener.meter(sd,"")
        self.assertEqual(lines.getvalue().splitlines(),["50"]*75)
        self.assertEqual(list(listener.ROOT.iterdir()),[])

    def test_cancel_and_missing(self):
        sd=Mock()
        sd.query_devices.return_value={"default_samplerate":44100}
        with patch.dict("sys.modules",sounddevice=sd), patch.object(listener,"launch"), patch.object(listener,"send") as send, patch.object(listener,"transcribe") as transcribe:
            with patch("sys.stdin",io.StringIO("start raw\ncancel\nquit\n")):
                listener.listen()
            self.assertEqual([c.args[0] for c in send.call_args_list],["ready","record","idle"])
            sd.query_devices.return_value=[]
            with patch.object(listener,"mic_name",return_value="missing"),patch("sys.stdin",io.StringIO("start raw\nstop\nquit\n")):
                listener.listen()
            self.assertEqual(send.call_args.args,("micerror",))
            sd.RawInputStream.assert_called_once()
            transcribe.assert_not_called()
