# 粵聲 YueVoice 1.3.0

Windows 11 x64 廣東話語音輸入。F8 開始錄音，再按 F8 轉錄並輸入，唔會自動送出。錄音期間顯示 Esc 時可取消。

## 安裝或修復
1. 如粵聲仍在運行，先從通知區退出。下載 Releases 裡的 YueVoice-Setup-1.3.0-x64.exe，核對 SHA256SUMS.txt。程式未有數碼簽署。
2. 雙擊 EXE，首次安裝需連網下載 uv、Python 3.10、依賴同約 3 GB 模型。建議預留 12 GB。若欠缺 VC++ 執行庫，Microsoft 安裝程式會要求管理員授權。下載中斷可以再執行安裝程式。
3. 自動安裝至 %LOCALAPPDATA%\Programs\YueVoice，沿用校驗通過嘅模型及現有詞庫。Intel Arc、AMD 同無 NVIDIA 嘅機用 CPU INT8，唔需要 CUDA。支援 CUDA 嘅 NVIDIA 顯示卡可以自動加速。安裝完成會啟動粵聲，見到「粵聲就緒」即可按 F8。
4. 桌面、開始功能表、登入啟動捷徑分別建立。若某個位置被封鎖，可用 Win + R 開啟 %LOCALAPPDATA%\Programs\YueVoice\YueVoice.exe。毋須先移除舊版。

## 登入時自動啟動
右擊通知區「粵」圖示，按「登入 Windows 時自動啟動」切換。剔號代表本程式嘅登入捷徑存在。全新安裝預設開啟，更新時保留現有設定。如果 Windows 工作管理員另行停用咗啟動項目，請喺「啟動應用程式」重新啟用。

## 智能休眠
右擊通知區「粵」→「智能休眠」。預設閒置 5 分鐘釋放模型，可選 1、5、15 分鐘、每次完成後立即釋放或保持載入。亦可手動釋放，下一次 F8 會重新載入。選擇會儲存至 sleep-minutes.txt。閒置由轉錄完成或取消起計，錄音及轉錄期間唔會自動釋放。
除非選擇保持載入，啟動時只準備錄音。首次或休眠後按 F8，見到紅色錄音提示就可以講，模型會同步載入。選單會顯示上次載入時間，不包括轉錄。休眠會結束模型程序，保留 F8、錄音控制程序同上次文字。

## 操作及私隱
使用 Windows 預設咪高峰。轉錄期間保持原來游標位置，同一視窗內轉分頁未必偵測到。避免在密碼欄使用。部分程式可能拒絕模擬輸入。雙擊通知區圖示會將上一段複製到剪貼簿。右擊可清除文字、退出或修改 terms.txt 頭 350 個字嘅提示詞。錄音同轉錄結果唔會寫入記錄檔。請自行核對專有名詞及同音字。
如要移除，退出後刪除上述安裝目錄、桌面、開始功能表及 shell:startup 內嘅粵聲捷徑。先備份自訂詞庫。

## 建置
在 Windows PowerShell 執行 .\Build.ps1。輸出位於 dist。原碼包不含模型、Python 環境或已編譯程式。
使用 [faster-whisper](https://github.com/SYSTRAN/faster-whisper)、[Whisper Large V3](https://huggingface.co/Systran/faster-whisper-large-v3)、OpenCC、sounddevice 及 NVIDIA 運算庫。各依賴及模型按原授權條款使用。
CPU 版安裝目錄約 3.3 GiB，模型約佔 2.88 GiB。無 NVIDIA 驅動時，修復安裝會移除粵聲專用虛擬環境內舊版嘅 cuBLAS 同 cuDNN 套件，唔會更改系統驅動。
