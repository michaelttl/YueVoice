# 粵聲 YueVoice 1.0.0

Windows 11 x64 廣東話語音輸入。F8 開始錄音，再按 F8 轉錄並輸入，唔會自動送出。錄音期間顯示 Esc 時可取消。

## 安裝
1. 從 Releases 下載 YueVoice-1.0.0-win-x64.zip，核對 SHA256SUMS.txt。程式未簽署。確認來源及內容後，如 Windows 封鎖下載檔，可在 ZIP 內容頁解除封鎖再解壓。
2. 雙擊 Install.cmd。首次安裝需連網下載 uv、Python 3.10、套件及約 3 GB 模型。建議預留 12 GB 空間。安裝位置為 %LOCALAPPDATA%\Programs\YueVoice。安裝程式會建立桌面及登入啟動捷徑，保留指向其他位置嘅同名捷徑。
3. 開啟 YueVoice.exe，等 GPU 或 CPU 就緒。建議 NVIDIA CUDA 12 相容驅動。如欠缺 Windows 執行庫，安裝 Microsoft Visual C++ 2015–2022 x64 Redistributable。完成後可離線使用。

## 操作及私隱
使用 Windows 預設咪高峰。轉錄期間保持原來游標位置，同一視窗內轉分頁未必偵測到。避免在密碼欄使用。部分程式可能拒絕模擬輸入。雙擊通知區圖示會將上一段複製到剪貼簿。右擊可清除文字、退出或修改 terms.txt 頭 350 個字嘅提示詞。錄音同轉錄結果唔會寫入記錄檔。請自行核對專有名詞及同音字。
如要移除，退出後刪除上述安裝目錄、桌面及 shell:startup 內嘅粵聲捷徑。先備份自訂詞庫。

## 建置
在 Windows PowerShell 執行 .\Build.ps1。輸出位於 dist。原碼包不含模型、Python 環境或已編譯程式。
使用 [faster-whisper](https://github.com/SYSTRAN/faster-whisper)、[Whisper Large V3](https://huggingface.co/Systran/faster-whisper-large-v3)、OpenCC、sounddevice 及 NVIDIA 運算庫。各依賴及模型按原授權條款使用。
