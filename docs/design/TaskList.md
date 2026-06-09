# TaskList（全体）

## Phase 01: C# MVP（feature/phase01-csharp-mvp）
- [x] 構成方式の決定（C# / .NET 10、Win32 P/Invoke、常駐、PKCE）
- [x] レイヤ設計（Shell / Application / Domain / Infrastructure）
- [x] Domain: `CurrentTrack` / `AddResult`
- [x] Application: ポート群 ＋ `AddCurrentTrackUseCase`
- [x] Infrastructure: 設定 / PKCE / トークン(DPAPI) / 認可 / API クライアント / ログ / JSON ソース生成
- [x] Shell: メッセージ窓 / ホットキー / トレイ（通知・メニュー） / 合成ルート
- [x] small テスト（PKCE / ホットキー解析 / 設定 / ユースケース / API クライアント）
- [ ] 実機 E2E（実 Spotify アカウントで認可〜追加〜重複〜再認証）※手元確認
- [ ] ユーザ提供の Client ID / Playlist ID での動作確認

## 将来（pendList と連動）
- [x] 「再生中のプレイリスト」への動的追加（context 利用・編集可否で お気に入りへフォールバック）
- [ ] Native AOT publish の確立（MSVC 前提）と単体 exe 配布
- [ ] 設定 GUI（現状は config.json 手編集）
- [ ] レイテンシ計測・カバレッジ目標の設定
