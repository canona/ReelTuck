# Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

> *Tiếng Việt:* ReelTuck được ký số miễn phí nhờ chương trình hỗ trợ mã nguồn mở của SignPath.io,
> với chứng chỉ do SignPath Foundation cấp. Vì vậy mục *Publisher* của `ReelTuck.exe` hiển thị **SignPath Foundation**.

## What is signed

- Only `ReelTuck.exe` from the official releases on [GitHub Releases](https://github.com/canona/ReelTuck/releases)
  is signed.
- Signed binaries are built **only** by the public GitHub Actions workflow
  [`.github/workflows/build.yml`](.github/workflows/build.yml), on GitHub-hosted runners, from the source code in this
  repository at a release tag (`vX.Y.Z`). Binaries built anywhere else are never submitted for signing.
- Third-party tools (yt-dlp, FFmpeg, Node.js, …) are **not** shipped or signed by this project.
  See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
- The SignPath artifact configuration used for signing is kept in
  [`.signpath/artifact-configuration.xml`](.signpath/artifact-configuration.xml).

## Team roles

| Role | Members |
|---|---|
| Committers and reviewers | [canona](https://github.com/canona) |
| Approvers | [canona](https://github.com/canona) |

Every release signing request is manually approved by an approver in SignPath.
All team members use multi-factor authentication for GitHub and SignPath.

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user
or the person installing or operating it.

ReelTuck has no telemetry, analytics or advertising. It connects to the network only when the user asks it to:

- **Downloading a video:** the URL entered by the user is passed to yt-dlp, which contacts that platform
  (YouTube, Facebook or TikTok) to download the video.
- **Downloading or updating yt-dlp:** on the first download, or when the user clicks *Cập nhật yt-dlp* (Update yt-dlp),
  ReelTuck downloads the official `yt-dlp.exe` from the yt-dlp GitHub releases (`github.com` / `api.github.com`).

Settings and download history are stored only on the user's computer (see below) and are never uploaded.

## Uninstallation

ReelTuck is portable and makes no system-wide changes. To remove it completely:

1. Delete the folder that contains `ReelTuck.exe`.
2. Delete `%APPDATA%\ReelTuck` (settings, history) and `%LOCALAPPDATA%\ReelTuck` (downloaded `yt-dlp.exe`, error log).

Downloaded videos remain in the folder the user chose (by default the Windows *Downloads* folder).
