# Code signing policy

截至 v1.7.0，粵聲未有 Windows Authenticode 簽署。請核對 SHA-256 及 GitHub 建置來源證明。

## Status and scope

All releases through v1.7.0 are unsigned. The project does not have a SignPath certificate. The Foundation application was declined for insufficient public visibility. The project may reapply later. No paid service is required.

For v1.7.0, GitHub Actions generates a build provenance attestation on pushes to the main branch of this public repository. The separate attestation job does not execute downloaded binaries. Check the exact release file using GitHub CLI.

    gh attestation verify YueVoice-Setup-1.7.0-x64.exe --repo michaelttl/YueVoice

This verifies the build origin. Windows publisher verification and antivirus scanning are independent.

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
3. After approval of the program, sign the app and uninstaller first, verify both, then package those exact files in the installer. Submit the installer separately for manual signing approval. Recompute release hashes after signing. These steps are prospective.
4. Verify the certificate chain, publisher, timestamp, versions and checksums before publication. Mark unsigned releases explicitly. Never sign externally supplied executables or unreviewed PR artifacts.

Report unexpected signatures or release mismatches through [GitHub issues](https://github.com/michaelttl/YueVoice/issues) with the version and SHA-256 only. Do not post private recordings, transcripts or credentials. Pause affected releases and cooperate with the Foundation in investigating incidents.
