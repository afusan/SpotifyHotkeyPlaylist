# Plan — feature/phase01-csharp-mvp

## ゴール
Spotify で再生中の曲を、グローバルホットキー一発で指定プレイリストに追加する
**C# 常駐ツール (UI 最小)** の MVP を作る。

- 言語/基盤: C# / .NET 10、UI フレームワーク非依存（Win32 を P/Invoke）。
- 配布: ランタイム不要の単体 exe を狙える構成（Native AOT 互換コードで書く。
  AOT publish には MSVC が必要なため、当面は通常ビルドで開発・テスト）。
- 認可: Authorization Code + PKCE（Client Secret を配布物に含めない）。
- 常駐: タスクトレイにアイコン表示（生存確認）＋バルーン通知＋ログ＋簡易ステータス。

## レイヤ構成（役割ベース）

```
Shell/Presentation 層 ── 常駐・最小UI・OS入力
  Program(合成ルート) / TrayApplication / TrayIcon / NativeMessageWindow / HotKeyManager
        │ HotKeyPressed
        ▼
Application 層 ── ユースケース（手順の統括）
  AddCurrentTrackUseCase  + ポート: ISpotifyClient / INotifier / ILog
        │
        ▼
Domain 層 ── モデル
  CurrentTrack / AddResult(Outcome)
        ▲ 実装
Infrastructure 層 ── 外部I/O（ポートの実装）
  SpotifyApiClient(ISpotifyClient) / SpotifyAuthService(IAuthService)
  DpapiTokenStore(ITokenStore) / JsonConfigStore(IConfigStore)
  FileLogger(ILog) / PkceGenerator / LoopbackAuthListener
```

依存方向: Shell → Application → Domain。Infrastructure は Application が定義する
ポート（インタフェース）を実装する。Program が合成ルートで全結線する。

## 処理フロー（ホットキー押下時）
1. HotKeyManager が WM_HOTKEY を検知 → HotKeyPressed 発火。
2. TrayApplication がユースケースを非同期起動。
3. AddCurrentTrackUseCase:
   a. ISpotifyClient.GetCurrentTrack → 無ければ「再生中なし」通知。
   b. （任意）PlaylistContains で重複確認 → 重複なら「追加済み」通知。
   c. AddToPlaylist で追加 → 「追加しました: 曲 - 主アーティスト」通知。
   d. 例外は捕捉してエラー通知＋ログ。
4. 認可は SpotifyApiClient が IAuthService 経由で Bearer を付与。
   初回はブラウザで PKCE 認可、以後は refresh token を DPAPI 暗号化保存して再利用。

## 設定 / 秘密情報
- 設定ファイル: `%APPDATA%\SpotifyHotkey\config.json`
  - clientId / redirectUri / playlistId / hotkey / checkDuplicates。
  - 無ければ雛形を生成し、ユーザに編集を促して終了。
- トークン: `%APPDATA%\SpotifyHotkey\tokens.dat`（DPAPI でユーザ単位暗号化）。
- ログ: `%APPDATA%\SpotifyHotkey\logs\app-YYYYMMDD.log`。
- いずれもリポジトリには含めない（.gitignore + APPDATA 配置）。

## テスト方針（小さく多く）
- small: PkceGenerator（verifier 長/challenge=base64url(sha256)）、
  AppConfig 検証、AddCurrentTrackUseCase（fake で分岐網羅）、
  SpotifyApiClient（fake HttpMessageHandler でURL/パース）。
- middle: DpapiTokenStore 往復（OS DPAPI + FS）。
- large: 実 Spotify アカウントでの E2E（CI 非対象・手元確認のみ）。

## 非対象（今回やらない）
- 「再生中のプレイリスト」への動的追加（context 利用）。将来拡張。
- AOT publish の自動化（MSVC 前提のため pendList 管理）。
- 設定 GUI（当面は config.json 手編集）。
