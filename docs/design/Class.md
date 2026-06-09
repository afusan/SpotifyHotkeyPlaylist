# Class / モジュール詳細

各クラスの役割一覧（レイヤ単位の責務は [Architecture.html](Architecture.html) を参照）。
言語/基盤: C# / .NET 10、UI フレームワーク非依存（Win32 を P/Invoke）。

## Domain 層（モデル）
| クラス | 役割 |
|---|---|
| `CurrentTrack` | 再生中トラックの不変モデル。API DTO から必要項目のみ抽出。再生元プレイリストID(`PlaylistContextId`)も導出。 |
| `AddResult` / `AddOutcome` | 「追加」操作の結果（追加/重複/再生中なし/要再認証/失敗）。 |

## Application 層（ユースケース＋ポート）
| クラス | 役割 |
|---|---|
| `AddCurrentTrackUseCase` | 「取得→追加先解決(再生中→お気に入り)→(重複確認)→追加→通知/ログ」を統括。UI/API 実体に非依存。 |
| `ISpotifyClient` (port) | 本ツールが必要とする Spotify 操作の抽象。 |
| `IAuthService` (port) | 有効なアクセストークン供給の抽象（PKCE/更新を隠蔽）。 |
| `INotifier` (port) | ユーザ通知の抽象（Shell が実装）。 |
| `ILog` (port) | ログ出力の抽象（Infrastructure が実装）。 |

## Infrastructure 層（ポートの実装・外部 I/O）
| クラス | 役割 |
|---|---|
| `SpotifyApiClient` (`ISpotifyClient`) | Web API 呼び出し。再生中取得・編集可否判定(所有/コラボ)・重複確認(ページング)・追加。 |
| `SpotifyAuthService` (`IAuthService`) | PKCE 初回認可とリフレッシュ更新。Secret 不使用。 |
| `LoopbackAuthListener` | 初回認可でブラウザを開き、ループバックで認可コードを受領。 |
| `PkceGenerator` | code_verifier / code_challenge(S256) を生成する純粋関数群。 |
| `DpapiTokenStore` (`ITokenStore`) | トークンを DPAPI 暗号化してローカル保存。 |
| `StoredTokens` | 保存・実行時に共有するトークン情報（期限判定込み）。 |
| `JsonConfigStore` / `AppConfig` | 設定 JSON の読み書きと検証。未作成なら雛形生成。 |
| `FileLogger` (`ILog`) | 日付別ファイルへ追記するスレッドセーフロガー。 |
| `AppJsonContext` | System.Text.Json ソース生成コンテキスト（AOT/トリム安全）。 |
| Spotify DTO 群 | API の JSON 構造（snake_case）に対応する内部 DTO。 |

## Shell / Presentation 層（常駐・最小 UI・OS 入力）
| クラス | 役割 |
|---|---|
| `Program` | 合成ルート。設定読込・依存結線・常駐開始。 |
| `TrayApplication` | 窓/トレイ/ホットキーを束ね、押下→ユースケース、メニュー操作を仲介。 |
| `MessageWindow` | 非表示ウィンドウ＋メッセージループ。WM_HOTKEY/トレイ callback をイベント化。 |
| `HotKeyManager` | グローバルホットキーの登録/解除と押下コールバック割当。 |
| `HotKeyDefinition` | "Ctrl+Alt+L" 等を Win32 修飾子＋仮想キーへ解析する値オブジェクト。 |
| `TrayIcon` (`INotifier`) | トレイアイコン・バルーン通知・右クリックメニューの提示。 |
| `NativeMethods` | Win32 API の P/Invoke 宣言・定数・構造体（境界宣言のみ）。 |
