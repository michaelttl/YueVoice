# 粵聲 YueVoice

**Free, offline Cantonese dictation for Windows.** Speak Cantonese mixed with English, then press your shortcut again to type Traditional or Simplified Chinese into the active text field. [English guide](#english-guide) · [Download](https://github.com/michaelttl/YueVoice/releases/latest)

Windows 11 x64 嘅離線廣東話語音輸入工具，支援中英夾雜同繁簡中文。撳一次 **F8** 開始錄音，再撳一次就會將成段文字輸入游標所在位置，唔會自動送出。

**[下載 v1.7.0 安裝程式](https://github.com/michaelttl/YueVoice/releases/download/v1.7.0/YueVoice-Setup-1.7.0-x64.exe)** · [版本說明及校驗碼](https://github.com/michaelttl/YueVoice/releases/tag/v1.7.0) · [私隱說明](#私隱說明)

首次安裝同首次加裝 AI 整理元件要上網，之後可以離線用。唔使 API key、訂閱或 NVIDIA 顯示卡。**所有語音同文字處理都喺你部電腦執行。粵聲唔會將你嘅內容上傳到任何伺服器，亦唔會儲存錄音或建立轉錄歷史。**

## Code signing policy

[Code signing policy](CODE_SIGNING_POLICY.md) · [Windows CI](https://github.com/michaelttl/YueVoice/actions/workflows/windows.yml) · [Privacy policy](PRIVACY.md)

現有 v1.7.0 安裝包未有數碼簽署。現階段提供 GitHub 建置來源證明及 SHA-256。GitHub Actions 測試版只供核對建置。請從 Releases 下載正式版本。

The v1.7.0 installer is unsigned. The release includes GitHub build provenance and a SHA-256 checksum. CI artifacts are for build verification. Download releases from the Releases page.

## v1.7 使用指南

右擊「粵」→「更多選項」。英文介面請揀 **More options**，簡體介面請揀 **更多选项**。儲存設定後套用。

| 分類 | 操作 |
| --- | --- |
| 一般 | 介面語言支援繁體中文、简体中文同 English。初次使用按 Windows 顯示語言揀選，其他語言預設英文。介面語言唔影響粵語辨識或輸出字形。 |
| 錄音 | F8 預設按兩次。可改為按住講，放開主鍵或任何必要組合鍵即停止。等紅色提示先講，極短誤按會取消。可揀咪高峰、重新整理及試音約 6 秒。測試只顯示音量。指定裝置無法辨認時會提示重新選擇。 |
| 文字輸出 | 自動輸入、只複製到剪貼簿、預覽及編輯。預覽可查看原文、複製、取消或輸入。若無法確認原視窗及輸入欄，雙擊圖示複製。 |
| 詞庫 | 常用詞提示以外，可啟用最多 250 條替換規則，例如 Git Hub → GitHub。AI 整理之後、簡體轉換之前套用一次，優先較長詞語，英文忽略大小寫並按完整單詞匹配。原有文字上限 128 字元，替換文字上限 256 字元，留空表示刪除。 |
| 錄音提示 | 設定位置、顯示方式及螢幕。 |
| 儲存空間 | 勾選「顯示效能資訊」展開即時資料。RAM 係介面、錄音及語音模型程序工作集總和，可能重複計算共享記憶體。轉錄時間唔包括模型載入及 AI 整理。 |
| 進階 | 匯出 JSON 設定備份，包含個人詞庫同替換規則，請妥善保管。匯入後按儲存先套用。唔會帶走咪高峰、CPU 偏好、登入啟動、模型、錄音或轉錄內容。AI 未安裝時會用原汁原味。 |

今版沿用 Large V3。錄音期間可載入模型，停止錄音先轉錄。無需額外語音模型。

## 快捷鍵與模型管理

右擊通知區「粵」→ **更多選項**。設定期間暫停錄音。

- **一般**　預設 F8。可選 F1–F11、Ctrl 或 Ctrl+Shift 配 F1–F11、Alt 配 F1–F11（排除 Alt+F4），或者 Ctrl+Alt 配 A–Z。全域快捷鍵可能蓋過其他程式嘅按鍵，註冊失敗會保留原有快捷鍵。下文 F8 指你設定嘅錄音鍵。
- **輸出字形**　亦可以喺右鍵選單切換。三個模式都係辨識粵語，完成後先轉簡體。例如「我哋聽日喺中環開會」會變成「我哋听日喺中环开会」。部分粵語字寫法相同。
- **錄音提示**　完整、精簡或隱藏，九個位置，可預覽。預設喺輸入視窗所在螢幕下方中央，亦可以固定喺主螢幕。隱藏時睇通知區紅色圖示確認正在錄音。
- **儲存空間**　查看容量，核對語音及 AI 檔案 SHA-256，按需下載、修復或移除。清理暫存會移除安裝壓縮檔同未完成下載。移除語音模型後要重新下載先錄到音，移除 AI 會切回原汁原味。管理操作即時生效。
- **只使用 CPU**　勾選後儲存可保留加速元件。想釋放空間可另外移除粵聲專用 NVIDIA 元件。要裝返，取消只用 CPU、儲存、退出再執行安裝程式。
- **進階**　恢復預設會用返 F8、原汁原味、繁體、完整提示、跟隨螢幕、閒置 5 分鐘、自動選擇運算裝置同登入啟動。清除記憶體內上次文字，保留模型，另可選擇清空常用詞。

## 三種輸出模式

右擊通知區「粵」→「輸出模式」，揀一次就會記住。以下係同一句說話嘅輸出例子，實際結果會因轉錄及模型而異。

| 模式 | 輸出例子 |
| --- | --- |
| 原汁原味（預設） | 嗯，我哋我哋聽日下晝 3 點喺中環開會。 |
| 智能整理廣東話（口窒模式） | 我哋聽日下晝 3 點喺中環開會。 |
| 正式書面語 | 我們明天下午 3 點在中環開會。 |

三種模式都會將省略號「…」轉成「...」，唔會將時間「三點」當作標點指令。原汁原味唔會用文字模型。

**首次使用 AI 整理**會先提示下載兩種模式共用嘅 [Qwen3 1.7B Q4_K_M](https://huggingface.co/unsloth/Qwen3-1.7B-GGUF) 同 [llama.cpp](https://github.com/ggml-org/llama.cpp/releases/tag/b13893)，合共約 1.14 GB。下載期間暫停錄音。下載完後兩種模式都喺本機 CPU 處理，短句測試額外需約 3–5 秒。文字模型每次整理後釋放，唔會跟住語音模型常駐。以下容量同記憶體表未計呢個選配功能。

### 長文自動分段

兩個 AI 模式都取消咗全篇 450 字元限制。按第二次 F8 後，粵聲會優先喺段落同句末分段，其次揀逗號、空格或轉折位。遇到長段冇標點嘅內容，會按長度切開。畫面會顯示整理進度，例如「第 2 / 5 段」。

**全部整理完先按原有次序合併，一次過輸入，唔會逐段送出。** 長文需時較長，請保持游標喺原來嘅輸入框。如果輸入位置變咗，雙擊通知區「粵」複製完整結果再貼上。

**校對同原文**　AI 可能改錯意思。程式會檢查英文、阿拉伯數字同部分否定詞。模型輸出未通過檢查時，會嘗試用基本去重或常用詞轉換。如果某段仍然未通過檢查、逾時或發生錯誤，會保留該段原文，其他段落繼續整理。右擊「粵」→「複製上次原文」可取回未經 AI 整理嘅文字。請核對重要內容先送出。

## 安裝前要預幾多空間？

安裝程式本身少於 1 MB，打開後先會下載模型同所需元件。建議系統碟預留 **12 GB 可用空間**，畀安裝程式下載、解壓同暫存檔案。

| 項目 | 大約容量 | 包括咩 |
| --- | ---: | --- |
| Whisper Large V3 模型 | 3.09 GB（2.88 GiB） | 兩種模式都用同一個模型，已計入下面嘅安裝總量 |
| CPU 模式安裝目錄 | 3.3 GiB | 模型、Python、語音引擎同工具 |
| NVIDIA 加速模式安裝目錄 | 4.7 GiB | 上述內容加約 1.4 GiB 嘅 cuBLAS 同 cuDNN |

實際下載量會受已有檔案同套件快取影響。安裝總量只計粵聲資料夾，唔包括系統共用元件同下載快取。GB 以十進制計，GiB 以二進制計。

## 運行時用幾多 RAM？

Intel Arc、AMD 顯示卡或冇 NVIDIA 嘅電腦會用 **CPU** 轉錄。支援 CUDA 嘅 NVIDIA 電腦會嘗試用 **GPU** 加速。兩種模式預設都係第一次按 F8 先載入模型，閒置 5 分鐘後釋放。

| 實測階段 | CPU 模式 RAM | NVIDIA 模式 RAM | NVIDIA 顯存（VRAM） |
| --- | ---: | ---: | ---: |
| 啟動後未用，或模型休眠後 | 約 40 MiB | 約 40 MiB | 模型已釋放 |
| 載入期間觀察到嘅 RAM 高峰 | 約 3.0 GiB | 約 3.3 GiB | — |
| 模型剛載入 | 約 1.6 GiB | 約 270 MiB | 約 1.6 GiB |
| 完成一次轉錄，未休眠 | 約 1.6 GiB | 約 790 MiB | 約 1.7 GiB |

測試用 Ryzen 9 5900X、RTX 3070 8 GB、32 GB RAM，同一段約 9 秒嘅廣東話夾英文合成錄音。RAM 係錄音控制同模型程序嘅工作集總和，可能重複計算共享記憶體，未計通知區介面。顯存按全卡用量變化估算。以上係單機參考值，長錄音、驅動版本同其他程式都會影響用量。

**要等幾耐先講得？** 見到紅色錄音提示就可以講。測試機載入模型約需 8–10 秒，錄音同載入會同步進行。如果講完時模型未就緒，程式會等載入完成再轉錄。右擊「粵」→「更多選項」→「一般」可以睇上次載入時間，當中唔包括轉錄時間。

## 安裝、更新或修復

1. **更新前先退出舊版。** 右擊 Windows 通知區嘅「粵」→「退出粵聲」。唔使先移除舊版，安裝程式會保留自訂詞庫、休眠設定同已通過校驗嘅模型。
2. **下載並核對安裝程式。** 喺 [Releases](https://github.com/michaelttl/YueVoice/releases/latest) 下載 EXE 同 `SHA256SUMS.txt`。安裝程式未有數碼簽署。可以喺下載資料夾開 PowerShell，執行下面指令，核對輸出同校驗檔是否一致。

   ```powershell
   Get-FileHash .\YueVoice-Setup-1.7.0-x64.exe -Algorithm SHA256
   ```

3. **雙擊 EXE。** 安裝程式會下載 uv、獨立 Python 3.10 環境、語音引擎同模型，唔使自行安裝 Python 或 CUDA。若欠缺 Microsoft VC++ 執行庫，Windows 可能會要求管理員授權。下載中斷可重新執行安裝程式。
4. **試錄第一段。** 安裝完成後粵聲會自動啟動。見到「粵聲就緒」，點入記事本，按 F8，見到錄音提示後講一句，再按 F8。轉錄期間請保持游標位置，避免切換分頁或對話。

預設安裝位置係 `%LOCALAPPDATA%\Programs\YueVoice`。如果桌面捷徑建立失敗，試下開始功能表，或者按 **Win + R**，貼上以下路徑再按 Enter。

```text
%LOCALAPPDATA%\Programs\YueVoice\YueVoice.exe
```

## 日常操作

| 想做咩 | 點操作 |
| --- | --- |
| 開始或完成錄音 | 按 F8。靛藍色「粵」代表待機，紅色代表錄音 |
| 取消錄音 | 錄音期間見到 Esc 提示時按 Esc |
| 搵返上次文字 | 雙擊「粵」複製，再用 Ctrl + V 貼上，會覆蓋剪貼簿 |
| 加入常用英文名詞 | 右擊「粵」→「更多選項」→「詞庫」，用頓號分隔。只採用 `terms.txt` 頭 350 個字作提示 |
| 設定登入啟動 | 右擊「粵」→「更多選項」→「一般」→「登入 Windows 時自動啟動」。全新安裝預設開啟，更新會保留原有設定 |
| 釋放 RAM 同顯存 | 右擊「粵」→「更多選項」→「一般」→「立即釋放模型」。下次按 F8 會重新載入 |
| 查看版本及下載更新 | 右擊「粵」→「關於粵聲」，查看版本號、發佈日期同 GitHub 連結 |

### 智能休眠

預設由轉錄完成或取消起計 **5 分鐘**。錄音或轉錄期間唔會自動休眠。右擊「粵」→「更多選項」→「一般」更改，設定會保存喺 `sleep-minutes.txt`。

- **想慳記憶體**　揀「每次完成後立即釋放」或閒置 1 分鐘。
- **間中會連續講幾段**　揀閒置 5 或 15 分鐘，期間可以重用已載入嘅模型。
- **經常輸入短句**　揀「保持載入」，啟動時預先載入模型，會持續佔用記憶體。

## 私隱說明

**錄音、語音辨識、繁簡轉換、AI 整理、分段同合併全部喺本機執行。粵聲唔會將任何錄音、原文、整理結果、自訂詞庫或設定上傳到任何伺服器。** 正常使用唔需要雲端服務，裝好所需模型後可以斷網使用。

安裝、更新、修復或首次加裝 AI 元件時，需要連線下載檔案。開啟「關於粵聲」本身唔會連線，撳 GitHub 或下載連結先會由預設瀏覽器開啟網站。下載站同網站會收到一般網絡請求，例如 IP 地址同所請求嘅檔案名稱。

- **錄音**　撳 F8 先開始錄音。音訊喺記憶體內處理，轉錄完成或取消後，粵聲會清空錄音緩衝區。
- **上次文字**　為方便重新複製，記憶體會暫存最近一次成功轉錄嘅原文同輸出文字。模型休眠時仍會保留。下次成功轉錄會取代佢，亦可以右擊「粵」→「清除上次文字」或退出粵聲。
- **剪貼簿同其他程式**　自動輸入唔會用剪貼簿。選擇只複製或手動複製會覆蓋剪貼簿。Windows 剪貼簿同接收文字嘅程式可能按各自設定保存或同步內容，喺粵聲清除文字唔會刪除呢啲副本。
- **本機檔案**　粵聲會保存模型、設定、自訂詞庫同引擎狀態，唔會將錄音或轉錄內容寫入日誌。

## 常見問題

**按 F8 冇反應，或者收唔到聲？** 確認通知區有「粵」，檢查 F8 有冇畀其他程式佔用。粵聲預設用 Windows 預設輸入裝置，請檢查咪高峰選擇同桌面應用程式嘅咪高峰權限。

**錄完冇出字？** 部分程式會拒絕模擬輸入，亦可能係輸入位置已改變。雙擊「粵」複製上次文字，核對後手動貼上。同一視窗內切換分頁未必偵測到，請避免喺密碼欄使用。

**已剔選自動啟動，但登入後冇開？** 剔號代表啟動捷徑存在。如果 Windows 另行停用咗粵聲，請到工作管理員嘅「啟動應用程式」重新啟用。

**冇 NVIDIA，點解舊版佔咗近 5 GiB？** 舊版可能裝咗額外嘅 CUDA 套件。冇 NVIDIA 驅動時，重新執行新版安裝程式會嘗試移除粵聲專用環境內嘅 cuBLAS 同 cuDNN，唔會更改系統驅動。

**防毒軟件彈出警告？** 未簽署嘅安裝程式可能被誤報，單憑提示無法判斷。先停止執行，核對來源、SHA-256、偵測名稱同路徑，更新病毒定義再掃描。唔好關閉防護或盲目還原檔案。可以向[防毒軟件供應商申報](https://www.bitdefender.com/consumer/support/answer/2576/)。校驗一致只代表檔案相符。

## 移除

右擊「粵」→「更多選項」→「進階」，或者 Windows 設定 → 應用程式 → 已安裝的應用程式 → 粵聲 YueVoice。可揀保留或移除語音模型、AI、暫存、設定同詞庫，確認前會顯示估算容量。預設保留個人設定同詞庫。只處理粵聲管理嘅檔案，其他檔案或未列入清單嘅舊版殘留可能留低。

安裝程式用目前 Windows 帳戶登記，更新沿用舊位置，同版本可修復，支援版本檢查嘅安裝程式會拒絕降級。舊版用戶要先升級一次先會見到解除安裝選項。

## 從原碼建置

喺 Windows PowerShell 進入原碼目錄，執行 `.\Build.ps1`。編譯結果同 SHA-256 校驗檔會放喺 `dist`。原碼包唔包含模型或 Python 環境。

主要元件包括 [Whisper Large V3](https://huggingface.co/Systran/faster-whisper-large-v3)、[faster-whisper](https://github.com/SYSTRAN/faster-whisper)、[OpenCC](https://github.com/yichen0831/opencc-python)、[sounddevice](https://github.com/spatialaudio/python-sounddevice) 同 [uv](https://github.com/astral-sh/uv)。各元件按原授權條款使用。

## 授權、風險與致謝

[MIT](LICENSE) © 2027 michaelttl · [第三方元件](THIRD_PARTY_NOTICES.md) · [私隱](PRIVACY.md) · [免責聲明](DISCLAIMER.md) · [更新紀錄](CHANGELOG.md)

粵聲按現狀提供。轉錄、AI 整理同模擬輸入都可能出錯，請核對內容及輸入位置先發送。多謝 **OpenAI Codex** 協助開發、測試同撰寫文件。

## English guide

YueVoice is a free Windows 11 x64 tray app. Speech recognition and optional AI editing run locally. No account, API key, subscription or NVIDIA GPU is required. The app, installer and uninstaller support Traditional Chinese, Simplified Chinese and English. The interface follows Windows by default. Change it in More options → General. Recognition remains Cantonese.

### Install or upgrade

1. Exit the running copy via **退出粵聲**. Download the x64 installer and SHA256SUMS.txt from [Releases](https://github.com/michaelttl/YueVoice/releases/latest). The installer is unsigned. Compare the published hash with the PowerShell output.

       Get-FileHash .\YueVoice-Setup-1.7.0-x64.exe -Algorithm SHA256

2. Allow around 12 GB free for setup. Run the EXE online. It downloads uv, Python, dependencies and the speech model. Windows may request elevation for the Microsoft VC++ runtime. The default location is %LOCALAPPDATA%\Programs\YueVoice. Updates reuse verified models and preserve preferences. Rerun the same version to repair.
3. Click a text field, press **F8**, wait for the red tray icon, speak, then press F8 again. Stay in the same field until the text appears. YueVoice does not press Enter. Press Esc during recording to cancel when available. To recover a result, double-click the tray icon and paste with Ctrl+V.

### New in v1.7

Right-click the tray icon → **More options**. Click **Save settings** to apply changes.

- **Recording** — Choose a shortcut and either press twice or hold to talk. Wait for the red icon. Release any required key to stop. Very short taps cancel. Refresh the microphone list after connecting a device. The level test lasts about six seconds and does not save audio. If the selected input cannot be identified, choose a new one.
- **Text output** — Automatically insert, copy only or preview and edit. Preview lets you review the original, copy, insert or cancel. Check the input target before inserting.
- **Vocabulary** — Add up to 250 literal replacement pairs. Longer matches win and English matches whole words without regard to case. Rules run once after AI editing and before script conversion. A blank replacement deletes the match.
- **Storage** — Expand performance details for approximate process RAM, model status and the most recent speech loading and transcription times. Transcription timing excludes AI editing and loading.
- **Advanced** — Export or import JSON preferences, including your private vocabulary and rules. Keep the file safe. Settings apply after saving. Hardware choices, sign-in launch, audio, transcripts and models are excluded. Missing AI models are never downloaded on import.
- **Build verification** — Compare the SHA-256 checksum and verify GitHub provenance with GitHub CLI. This does not give the EXE an Authenticode signature.

      gh attestation verify YueVoice-Setup-1.7.0-x64.exe --repo michaelttl/YueVoice

### Tray menu and settings

| Menu | Purpose |
| --- | --- |
| 輸出模式 | 原汁原味 keeps the transcript, 智能整理廣東話 removes hesitations, 正式書面語 rewrites in formal Chinese. Long text is edited in sections and inserted together. Failed sections can retain the original. |
| 輸出字形 | 繁體 (default) or 簡體 changes the final script. Recognition remains Cantonese. |
| 複製上次原文 / 複製上次文字 / 清除上次文字 | Copy the original, copy the result or clear both from app memory. |
| 更多選項 → 錄音 / 一般 | Choose F1–F11, Ctrl or Ctrl+Shift with those keys, Alt with those keys except F4, or Ctrl+Alt+A–Z. Configure sign-in launch, CPU-only mode and sleep (immediate, 1, 5 or 15 minutes, or keep loaded). |
| 錄音提示 / 詞庫 | Preview full, compact or hidden status, pick one of nine anchors and follow the input display or use the primary screen. Add vocabulary hints (first 350 characters). |
| 儲存空間 | Review sizes, verify SHA-256, download, repair or remove models, clear setup caches or remove private NVIDIA libraries. These actions apply immediately. To restore GPU support, disable CPU-only, save, exit and rerun setup. |
| 進階 | Reset to defaults and optionally clear vocabulary. Uninstall here or via Windows Installed apps. Choose which models, cache, settings and vocabulary to remove. |
| 關於粵聲 | View version and manually open GitHub for updates. |

### Resource use and troubleshooting

Whisper large-v3 is about 3.09 GB. Plan for about 3.3 GiB installed on CPU (including Intel Arc and AMD systems) or 4.7 GiB with NVIDIA acceleration. Optional AI cleanup downloads about 1.14 GB on confirmation. Both editing modes share one CPU model.

On a Ryzen 9 5900X and RTX 3070 test PC, speech loading took roughly 8–10 seconds alongside recording. CPU inference used around 1.6 GiB RAM after loading, peaking near 3 GiB during loading. GPU mode used about 790 MiB RAM and 1.7 GiB VRAM after transcription. The engine dropped to roughly 40 MiB RAM after sleep (default 5 minutes). Measurements exclude the tray UI and optional editing. Actual usage varies.

If nothing happens, check shortcut conflicts, Windows microphone permissions and the default input device. If insertion fails, copy manually. Avoid password fields. Antivirus alerts can be false positives. Stop, check the source, hash, detected file and scan results, and consult the vendor before proceeding. Keep protection enabled.

### Privacy, license and credits

YueVoice does not upload your audio, text, vocabulary or preferences, save recordings or log transcripts. The last original and result stay in memory for copying until replaced, cleared or closed. Other apps and clipboard history may retain copies. Installation, requested downloads, repairs and external links use the internet. No automatic update checks.

Build from source in Windows PowerShell with .\Build.ps1. Outputs are in dist. [MIT](LICENSE) © 2027 michaelttl. Thanks to **OpenAI Codex** for development, testing and documentation assistance. Review important text before sending. See [privacy](PRIVACY.md), [disclaimer](DISCLAIMER.md) and [third-party notices](THIRD_PARTY_NOTICES.md).
