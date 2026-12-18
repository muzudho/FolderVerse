# チャンネルの隔離検証

出力はNASの新しい作業別ディレクトリーへ置きます。既存の `channel.json` やセーブを検証用に指定しないでください。

1. `ChannelFakeGame.csproj` を `--artifacts-path <NAS>/fake` でビルドします。
2. 出力の `ChannelFakeGame.exe` を同フォルダーの `FolderVerse.exe` へコピーし、ゲームの `channel-protocol.json` も置きます。他のDLL・runtimeconfigはそのまま保持します。
3. `Channel.csproj` を `--artifacts-path <NAS>/checks` でビルドします。
4. `dotnet <checks出力>/Channel.dll <新しい結果保存フォルダー> <fakeの実行フォルダー>` を実行します。

通信はメモリー上のHTTP応答へ差し替え、実際のGitHubリリースを取得しません。検証専用プロセスだけが起動し、通常のゲーム・セーブ・チャンネル設定には触れません。フォームは画面外で描画します。子プロセスは55秒で自己終了し、試験側も完了時に専用子プロセスを終了します。

検査対象：正式版/Pre-release/非対応版の選別、サイズとSHA-256、ZIPのパス逸脱、セーブのコピー取り込み、初回起動確認、実行中の同じ子への再接続、安全終了コード、失敗新版の保存を保全した旧版への復帰、自動運転停止時にゲームが生存すること、画面画像。

ゲーム本体の連携は別の `tests/GameChannel` を使います。GameDll・RuntimeDir・DependencyDirを指定して隔離ビルドし、`FOLDERVERSE_PROBE_CONTENT_BASE`をContentの親、引数を新しい作業出力先に指定します。ロードした試験用世界を専用パスへ保存し、一時停止/手動保護と自動セーブ成功時だけの更新終了、保存グラフの復元を確認します。45秒打切りです。
