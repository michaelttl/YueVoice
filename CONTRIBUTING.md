# Contributing / 參與開發

Build on Windows x64 with PowerShell using Build.ps1. Run python -m unittest discover with the dependencies in requirements.txt. Test an upgrade and fresh install in a disposable account before changing setup. Keep inference offline and preserve the original text on editing failures.

回報問題時請提供版本、Windows 版本、CPU 或 GPU 模式、重現步驟及已遮去個人資料的錯誤訊息。請勿附上真實錄音、私人文字、詞庫或帳戶資料。

For bug reports include version, Windows build, CPU/GPU mode, reproduction steps and redacted errors. Omit private recordings, transcripts, vocabulary and account data.

## Windows CI

Use Windows PowerShell from the repository root. Install Python 3.10 and opencc-python-reimplemented 0.1.7 for the offline unit tests. Run python -X utf8 -m unittest discover -v, then .\Build.ps1 and .\ci\Verify.ps1. No microphone, model download or GPU is required for CI. See the [Code signing policy](CODE_SIGNING_POLICY.md) before preparing a release.
