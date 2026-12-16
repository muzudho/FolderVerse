# コンピュータープレイ操作ログ

CPUのゲーム上の判断・結果は `Replays`、観戦画面の表示操作は `ComputerPlayLogs`、人間の入力は従来の操作ログへ分けて記録する。

## 保存と照合

通常実行では `%LOCALAPPDATA%/FolderVerse/ComputerPlayLogs/computer-play_日時_session.jsonl` に自動保存する。最初のCPU観戦イベントで作成し、各行を即時書き出す。タイトルのデモでは記録しない。実行中のアプリには注入されず、追加コードを含むビルドの次回起動から有効。

各行は日時・セッション・連番を持ち、computer_play の data に以下を保存する。

- action / outcome：表示操作と、その結果・省略・失敗。
- worldSeed / castSeed / placementSeed / turn / phase / ruler：対象ゲームと手番。
- humanOperationLog：同じ実行の人間用操作ログ。
- replayFile / replaySequence / snapshotSequence：その時点で直近のリプレイ記録と状態。
- state：画面、対象地点、インスペクター、格納庫、ポインター、観戦段階。
- detail：組立対象、出撃命令など、その操作の情報。

版は session_start に記録する。リプレイ番号は直近の参照であり、その操作の実行結果そのものを指すとは限らない。ゲームと手番を合わせて前後のスナップショットを比較する。書込中のファイルを読む場合は FileShare.ReadWrite を指定する。

## 記録対象と限界

内政の観戦開始・地点フォーカス・地点庁舎/格納庫の表示・組立の選択と配置・地点チェック・閉じる操作、出撃プレビューの段階、終了/スキップ/表示対象なしを記録する。ポインター補間の毎フレーム記録は行わない。

`presentationOnly=true` は観戦の表示処理を表す。プレビュー成功は実際の輸送・戦争の成功を意味しない。観戦は代表地点などを選んで表示するため、CPU全行動がこのログに並ぶわけではない。表示省略やログ未生成だけで「CPUがプレイしていない」と判定しない。実際の予約・配送・戦闘の確認にはドメインリプレイを使う。

ログのI/O失敗はゲーム進行を止めず記録を停止する。完全なUI再生機能や全候補の思考理由は対象外。

## 検証

`tests/ComputerPlayLog` は隔離ホストで、記録の有効条件、デモ除外、別ファイル、世界とUI文脈、リプレイ/スナップショット参照、人間用ファイル名の互換、ドメインリプレイ非変更を確認する。CONTENT_RUNTIME に配布ランタイム、PROBE_OUTPUT に隔離出力先を設定し、GameDll / RuntimeDir を渡して実行する。

2026-12-16：NAS tmp/delete-after-2026-12-17/computer-play-log で Compile 警告0・エラー0、回帰検証PASS。定期調査へ３種ログの照合を追加済み。既存の実ゲームは再起動していない。