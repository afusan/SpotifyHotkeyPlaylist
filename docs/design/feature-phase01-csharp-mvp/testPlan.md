# testPlan — feature/phase01-csharp-mvp

## small（自動・xUnit）※実装済み・全green
| 対象 | 確認内容 |
|---|---|
| `PkceGenerator` | verifier 長(43-128) / challenge=base64url(sha256) / RFC7636テストベクタ / 安全文字 |
| `HotKeyDefinition` | "Ctrl+Alt+L" 等の解析 / F・数字キー / 不正入力で例外 |
| `AppConfig` | 妥当性検証（プレースホルダ・空・非ループバックを弾く） |
| `JsonConfigStore` | 雛形生成 / 未編集は invalid / 編集値の往復 |
| `AddCurrentTrackUseCase` | 再生中なし/重複/新規追加/重複確認OFF/401→要再認証/一般例外→失敗 |
| `SpotifyApiClient` | currently-playing パース / 204→null / 401→例外 / 重複ページング / 追加POST本文 |

## middle（手元・任意）
| 対象 | 確認内容 |
|---|---|
| `DpapiTokenStore` | 保存→読込の往復（DPAPI 暗号化、別プロセスでも復号可） |
| トレイ表示 | アイコン常駐・右クリックメニュー・バルーン表示（目視） |

## large（実機 E2E・CI 非対象）
| シナリオ | 手順 / 期待 |
|---|---|
| 初回認可 | 設定後、初回ホットキーでブラウザ認可 → トークン保存 |
| 追加（正常系） | 再生中にホットキー → プレイリストに追加 → バルーン「追加しました」 |
| 重複 | 同じ曲で再度ホットキー → 「追加済み」通知、二重登録されない |
| 再生なし | 停止中にホットキー → 「再生中の曲がありません」 |
| 再認証 | トレイ→再認証 → 次回ホットキーで再度ブラウザ認可 |
| フォーカス不問 | 別アプリ最前面でもホットキーが効く・Spotify は前面化しない |
