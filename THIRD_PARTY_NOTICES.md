# 第三方元件 / Third-party notices

YueVoice 的 MIT 授權只涵蓋本專案原創部分。模型、工具、套件、字型及執行庫各有其授權。安裝程式按需要從上游下載相依項目。重新分發前請核對各版本附帶的條款。

The project license covers original YueVoice code. Dependencies and models are obtained separately. Consult the licenses in the installed packages and upstream distributions before redistributing them.

- [Whisper large-v3 conversion](https://huggingface.co/Systran/faster-whisper-large-v3), [faster-whisper](https://github.com/SYSTRAN/faster-whisper), [CTranslate2](https://github.com/OpenNMT/CTranslate2), [ONNX Runtime](https://github.com/microsoft/onnxruntime) — MIT.
- [OpenCC Python](https://github.com/yichen0831/opencc-python), [Qwen3-1.7B GGUF](https://huggingface.co/unsloth/Qwen3-1.7B-GGUF) — Apache-2.0. [llama.cpp](https://github.com/ggml-org/llama.cpp) — MIT. See also licenses in ai/b13893.
- [Python](https://www.python.org/psf/license/) — PSF. [uv](https://github.com/astral-sh/uv) — MIT or Apache-2.0. [sounddevice](https://github.com/spatialaudio/python-sounddevice) and [PortAudio](https://www.portaudio.com/) — MIT-style.
- [NumPy](https://numpy.org/), [PyAV](https://github.com/PyAV-Org/PyAV) — BSD-style. Bundled [FFmpeg](https://ffmpeg.org/legal.html) libraries have separate terms.
- [NVIDIA CUDA libraries](https://developer.nvidia.com/cuda-toolkit) and Microsoft Visual C++ Redistributable are subject to their respective vendor terms.
- Icon glyph from Noto Sans HK (SIL Open Font License 1.1). See [Noto CJK](https://github.com/notofonts/noto-cjk).
- See requirements.txt and cuda.txt for Python dependencies and runtime/Lib/site-packages for package-specific notices.

## Signing scope and dependency review

The Windows installer embeds YueVoice executables, project scripts, icons, documentation, dependency lists and hashes. It fetches third-party software separately. The CI payload check compares the embedded files against the source tree and the two newly built executables.

### Python dependencies

Review of the installed Windows x64 package metadata against the 35 pins in [requirements.txt](requirements.txt) and two in [cuda.txt](cuda.txt). Each project's own license files control, including separate notices for bundled native libraries.

| Declared license family | Packages |
| --- | --- |
| MIT | anyio, coloredlogs, ctranslate2, exceptiongroup, faster-whisper, filelock, h11, humanfriendly, onnxruntime, PyYAML, sounddevice, tomli, truststore |
| MIT-0 | cffi |
| BSD family | av, click, colorama, fsspec, httpcore2, httpx2, idna, mpmath, numpy, protobuf, pycparser, pyreadline3, sympy |
| Apache-2.0 | flatbuffers, hf-xet, huggingface_hub, opencc-python-reimplemented, tokenizers |
| Apache-2.0 OR BSD-2-Clause | packaging |
| MPL-2.0 AND MIT | tqdm |
| PSF-2.0 | typing_extensions |
| NVIDIA proprietary | nvidia-cublas-cu12, nvidia-cudnn-cu12 |

The Windows PyAV 17.1.0 wheel inspected here reports LGPL version 3 or later for libavcodec. The PyAV wrapper's BSD license does not cover FFmpeg. Preserve separate notices and review source and relinking obligations before redistributing binaries. Check bundled math libraries, PortAudio, dictionaries and model notices separately if changing packaging.

### Eligibility questions for the Foundation

- [NVIDIA cuBLAS](https://docs.nvidia.com/cuda/eula/index.html) and [cuDNN](https://docs.nvidia.com/deeplearning/cudnn/backend/latest/reference/eula.html) are optional proprietary dependencies on compatible NVIDIA systems. CPU dictation works without either. They are acquired from the package index at install time.
- [Microsoft Visual C++ Redistributable](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist) is a vendor runtime retrieved from Microsoft only if required. The Windows framework and system libraries retain their own terms.
- These binaries are outside the proposed signed payload. Eligibility under the Foundation's [open-source and system library conditions](https://signpath.org/terms) requires its review. Separate downloading alone does not settle eligibility. Do not submit these upstream binaries for signing.

本清單核對指定版本嘅套件資料同安裝包內容，未涵蓋每個相依元件內嵌嘅所有次級授權。NVIDIA 及 Microsoft 元件沿用供應商條款，唔會用粵聲嘅名義簽署。基金會仍需確認資格。
