# Code signing policy

粵聲 1.6.0 及之前嘅版本未經數碼簽署。以下係申請中擬採用嘅政策。只有基金會批准、完成設定及驗證後，先會將個別版本標示為已簽署。

## Status and scope

YueVoice releases through v1.6.0 are unsigned. The following attribution is conditional on acceptance and activation of the free program. It does not claim an existing certificate or endorsement.

> Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

Only YueVoice.exe, Uninstall.exe and YueVoice-Setup-*-x64.exe built from the [public source](https://github.com/michaelttl/YueVoice) may be submitted. Models, Python, GPU libraries, Microsoft runtimes and other upstream binaries are outside the signing scope. See the [dependency review](THIRD_PARTY_NOTICES.md) and [privacy policy](PRIVACY.md).

## People and responsibilities

| Role | Member | Responsibility |
| --- | --- | --- |
| Author and committer | [michaelttl](https://github.com/michaelttl) | Maintain and merge source, dependencies and build definitions. |
| Reviewer | [michaelttl](https://github.com/michaelttl) | Review every external contribution before merging, including changes to build scripts and workflows. |
| Signing approver | [michaelttl](https://github.com/michaelttl) | Check release provenance and manually approve each signing request. |

This is a single-maintainer project. All members must use multi-factor authentication for GitHub and SignPath before signing. Automated tools cannot approve requests.

## Build and release controls

1. The [Windows workflow](.github/workflows/windows.yml) runs tests, compiles the three programs and verifies their product metadata and the embedded payload. Pull requests receive no signing credentials. CI artifacts are unsigned review builds.
2. Before enabling signing, configure SignPath to verify the GitHub repository, trusted build origin and file names. Enforce the product name **粵聲 YueVoice** and the same product version across all three binaries. Use a reviewed release commit with a matching version tag.
3. After approval of the program, sign the app and uninstaller first, verify both, then package those exact files in the installer. Submit the installer separately for manual signing approval. Recompute release hashes after signing. This integration is pending.
4. Verify the certificate chain, publisher, timestamp, versions and checksums before publication. Mark unsigned releases explicitly. Never sign externally supplied executables or unreviewed PR artifacts.

Report unexpected signatures or release mismatches through [GitHub issues](https://github.com/michaelttl/YueVoice/issues) with the version and SHA-256 only. Do not post private recordings, transcripts or credentials. Pause affected releases and cooperate with the Foundation in investigating incidents.
