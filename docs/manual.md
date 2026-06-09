# Spotify Hotkey — 使い方

Spotify で再生中の曲を、グローバルホットキー一発で指定プレイリストへ追加する常駐ツール（Windows）。

## 事前準備

### 1. Spotify アプリ登録（無料）
1. [Spotify Developer Dashboard](https://developer.spotify.com/dashboard) で「Create app」。
2. **Client ID** を控える（PKCE 方式のため Client Secret は不要）。
3. **Redirect URI** に `http://127.0.0.1:5777/callback` を登録（ループバック必須）。
   - 別ポートにする場合は config の `redirectUri` と一致させる。

### 2. 追加先プレイリストの ID
- プレイリストの「共有 → リンクをコピー」 → `https://open.spotify.com/playlist/<ここがID>?...` の `<ID>` 部分。

## セットアップ
1. アプリを一度起動すると、設定ファイルの雛形が生成され、エディタで開く:
   `%APPDATA%\SpotifyHotkey\config.json`
2. 値を編集して保存:
   ```json
   {
     "clientId": "（あなたの Client ID）",
     "redirectUri": "http://127.0.0.1:5777/callback",
     "playlistId": "（お気に入り＝フォールバック先のプレイリストID）",
     "useCurrentPlaylist": true,
     "hotkey": "Ctrl+Alt+L",
     "checkDuplicates": true,
     "maxDuplicatePages": 20
   }
   ```
   - `playlistId`: **お気に入り(フォールバック)プレイリスト**。下記「追加先の決まり方」を参照。
   - `useCurrentPlaylist`: `true` なら**再生中のプレイリスト**を優先追加先にする。
   - `hotkey`: `Ctrl` / `Alt` / `Shift` / `Win` ＋ `A-Z` / `0-9` / `F1-F24`（例 `Ctrl+Alt+L`, `Shift+F8`）。
   - `checkDuplicates`: 追加前に重複確認するか。
   - `maxDuplicatePages`: 重複確認で走査する最大ページ数（1ページ=100曲）。巨大プレイリストの暴走防止。
3. 再起動するとタスクトレイにアイコンが常駐する。

### 追加先の決まり方
`useCurrentPlaylist: true` のとき、以下の順で追加先を決める:
1. **再生中のプレイリスト**（あなたが編集できる＝自分の所有 or コラボの場合）。
2. 上記が使えないとき（プレイリスト以外＝アルバム/いいね/ラジオから再生中、または
   Discover Weekly 等の編集不可プレイリスト）→ **`playlistId`（お気に入り）** へ追加。

`useCurrentPlaylist: false` のときは常に `playlistId` へ追加する。
通知の末尾に追加先（`→再生中` / `→お気に入り`）が表示される。

## 使い方
- 曲の再生中に **ホットキー（既定 `Ctrl+Alt+L`）** を押す → プレイリストへ追加し、バルーンで通知。
  - 初回のホットキー押下時はブラウザが開き、Spotify の認可を求める（以後は不要）。
- **トレイアイコン**:
  - 右クリック → `状態を表示` / `ログを開く` / `再認証` / `終了`。
  - ダブルクリック → 直近の状態を表示。
- ログ: `%APPDATA%\SpotifyHotkey\logs\app-YYYYMMDD.log`。

## 開発・ビルド
- 必要: .NET SDK 10。
- ビルド/テスト/実行:
  ```pwsh
  dotnet build src/SpotifyHotkey.slnx
  dotnet test  src/SpotifyHotkey.slnx
  dotnet run   --project src/SpotifyHotkey.App
  ```
- 配布用の単体 exe（Native AOT）は MSVC（Visual C++ ビルドツール）導入後:
  ```pwsh
  dotnet publish src/SpotifyHotkey.App -c Release -r win-x64
  ```
  （未導入でも開発・テスト・通常実行は可能。）

## 保存場所まとめ
| 種類 | パス |
|---|---|
| 設定 | `%APPDATA%\SpotifyHotkey\config.json` |
| トークン（DPAPI暗号化） | `%APPDATA%\SpotifyHotkey\tokens.dat` |
| ログ | `%APPDATA%\SpotifyHotkey\logs\app-YYYYMMDD.log` |
