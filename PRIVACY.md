# 粵聲私隱說明 / Privacy

錄音、轉錄、繁簡轉換及 AI 整理全程在本機進行。粵聲不會將錄音、文字、設定或詞庫上傳至伺服器，亦不會主動保存音訊檔或建立逐字稿日誌。最近一次原文與輸出會留在記憶體，方便複製，直至取代、清除或退出。模型休眠不會清除上次文字。

本機會保留模型、依賴、下載暫存、個人設定、terms.txt 詞庫、engine.status（快捷鍵、就緒狀態、程序編號）、owned.txt（安裝檔案相對路徑）、捷徑及 Windows 安裝登記。程式不會自動查詢更新。安裝或你選擇下載、修復及打開外部連結時，相關網站會收到正常網絡請求，包括 IP 地址。作業系統、剪貼簿歷程、備份和接收文字的應用程式可能另行保存或同步資料。

Audio, transcription, script conversion and editing run locally. YueVoice does not upload audio, text, preferences or vocabulary, save recording files or log transcripts. The last original and result stay in memory for copying until replaced, cleared or closed, including during model sleep.

Local data includes models, dependencies, caches, settings, vocabulary, a readiness file (shortcut, state and process ID), a relative file inventory, shortcuts and Windows installation metadata. No automatic update queries. Setup, requested downloads, repairs and external links make ordinary web requests that expose your IP address. Windows, clipboard history, backups and destination apps can retain or sync data separately.

## Download services / 下載服務

When installing, repairing or following links, the relevant providers may process network and request metadata under their own policies. 安裝、修復或開啟連結時，相關供應商可按各自政策處理網絡請求資料。

[GitHub](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement) · [Python Package Index](https://policies.python.org/privacy-policy/) · [Hugging Face](https://huggingface.co/privacy) · [Microsoft](https://privacy.microsoft.com/privacystatement)

Build and signing services only receive project source, build artifacts and related release metadata. Installed copies of YueVoice do not contact SignPath.

## v1.7 選用功能 / Optional features

咪高峰測試只計算即時音量。指定咪高峰名稱保留於本機。替換清單存於 rules.json。手動匯出設定包含自訂詞庫及替換規則，唔包含硬件資料、錄音或逐字稿。選擇只複製或手動複製會寫入系統剪貼簿。預覽取消唔會自動輸入，上次文字仍可於通知區清除。效能數據只喺記憶體內使用。

The microphone test processes live levels without writing audio files. The selected input name stays local. Local rules are stored in rules.json. Optional exports contain vocabulary and replacements but no device selections, audio or transcripts. Clipboard-only mode and manual copying use the Windows clipboard. Cancelling preview stops insertion. Clear the last text from the tray menu if needed. Performance readings are not logged.
