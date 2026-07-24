# FLaunch アーキテクチャ移行計画書

作成日: 2026-07-24
対象: FLaunch v2.0.1(.NET Framework 4.6 / WinForms)

---

## 1. 目的

- サポート基盤を **.NET 10 (LTS)** へ移行し、2028年11月までのセキュリティ更新を確保する
- UIを **WPF** へ刷新し、MVVMによるUI/ロジック分離でテスタビリティを確保する
- セキュリティ上問題のある **BinaryFormatter** を廃止する
- リポジトリからビルド時に再生成可能なファイル・不要なバイナリを排除する

## 2. ターゲット選定

### ランタイム: .NET 10 (LTS)

| 候補 | サポート期限 | 判定 |
|---|---|---|
| .NET Framework 4.6 | 2022年4月に単体サポート終了(4.6.2以降に包含) | 現状。脱却対象 |
| .NET 8 | **2026年11月10日** | 移行直後にEOS。不採用 |
| .NET 10 (LTS) | 2028年11月10日 | **採用** |

.NET 8/9は2026年11月に同時にサポート終了するため、今から移行するなら .NET 10 一択。

### UIフレームワーク: WPF(WinUI 3と比較)

| 観点 | WPF | WinUI 3 |
|---|---|---|
| タスクトレイ(NotifyIcon) | ネイティブなし。ただし H.NotifyIcon.Wpf 等が成熟 | ネイティブなし。H.NotifyIcon.WinUI 等で可能だがタスクバー再生成対応など注意点が多い |
| グローバルホットキー | RegisterHotKey + HwndSource の確立パターンあり | Win32 interop が必要。事例が少ない |
| 起動速度・配布 | 軽量。単一exe発行可 | Windows App SDK ランタイム依存(自己完結も可だがサイズ増) |
| 成熟度 | 高い | デスクトップユーティリティ用途では発展途上 |

FLaunchは「トレイ常駐 + グローバルホットキー + 高速表示」が生命線のユーティリティであり、この3点すべてでWPFに分がある。**WPF + .NET 10 を採用**する。

## 3. 現行アーキテクチャの課題(分析結果)

1. **旧形式csproj** — ClickOnce設定、`R:\Flaunch_Deploy\` へのPublishUrl、pfx署名キー参照(`FLaunch_一時キー.pfx`、ファイル不在)などの遺物
2. **BinaryFormatter** (`SettingManager`) — 既知の脆弱性により .NET 9 以降ランタイムから削除済み。移行の必須ブロッカー
3. **UIとロジックの密結合** — `ShortcutUtil` が `TreeView`/`ImageList` を直接操作しており単体テスト不可
4. **手動 `GC.Collect()`×2** (`MainForm.HideWindow`) — アンチパターン
5. **バイナリのコミット** — サンプル `.lnk`(`shortcut/Paint.lnk`、`shortcut/tool/Calc.lnk`)がリポジトリに含まれる
6. **テスト・CIなし**

## 4. 目標アーキテクチャ

```
src/
  FLaunch/                     # WPF アプリ(SDKスタイル csproj, net10.0-windows)
    App.xaml / App.xaml.cs     # Mutex二重起動防止、例外ハンドラ、DI構築
    Views/
      MainWindow.xaml          # ショートカットツリー表示
    ViewModels/
      MainViewModel.cs         # ツリー状態、コマンド
      ShortcutNodeViewModel.cs
    Interop/
      HotKeyManager.cs         # RegisterHotKey (HwndSource経由)
      TrayIconService.cs       # H.NotifyIcon.Wpf ラッパー
      IconExtractor.cs         # Icon.ExtractAssociatedIcon → ImageSource
  FLaunch.Core/                # UI非依存ロジック(net10.0, テスト対象)
    ShortcutScanner.cs         # shortcut フォルダ走査 → ShortcutNode ツリー生成
    ShortcutLauncher.cs        # Process.Start(UseShellExecute = true)
    Models/ShortcutNode.cs
    Settings/
      AppSettings.cs
      JsonSettingsStore.cs     # System.Text.Json、実行フォルダ直下の settings.json
  FLaunch.Core.Tests/          # xUnit
```

設計方針:

- **ポータブル設計(前提)**: 本アプリはユーザーのドキュメントフォルダ等に配置して実行する。実行ファイル・設定ファイル・`shortcut` フォルダはすべて実行フォルダ配下に置き、フォルダごとコピーすれば環境移行が完了する構成を維持する。パスはすべて `AppContext.BaseDirectory` 起点の相対解決とし、絶対パスを設定に保存しない
- **shortcut フォルダは実フォルダ構成をそのまま反映**: ユーザーがエクスプローラーで `shortcut` 配下にサブフォルダ・`.lnk`/`.url` を自由に配置し、それがツリー表示にそのまま対応する現行仕様を維持。「フォルダを開く」(Ctrl+O)と「更新」で気軽にメンテナンスできる導線も維持する
- **Core分離**: フォルダ走査・設定管理をUI非依存の `FLaunch.Core` に抽出し、xUnitで単体テスト。走査結果は `TreeView` ではなくPOCOのツリー(`ShortcutNode`)を返す
- **MVVM**: CommunityToolkit.Mvvm を採用(`ObservableProperty` / `RelayCommand`)
- **設定はJSON化**: BinaryFormatter → `System.Text.Json`。保存先は現行どおり実行フォルダ直下(`settings.json`)とし、ポータビリティを維持する(ドキュメントフォルダ配置のため書き込み権限の問題なし)
- **`GC.Collect()` は削除**: ウィンドウ非表示時の手動GCは行わない
- **`Process.Start`**: .NET Core 以降は既定で `UseShellExecute = false` のため、`.lnk`/`.url`/フォルダを開く箇所は明示的に `UseShellExecute = true` を指定(挙動互換の必須修正点)

## 5. 移行フェーズ

### フェーズ0: リポジトリ整備(0.5日)

- サンプル `.lnk` バイナリをリポジトリから削除し、初回起動時の `DirCheck()` によるフォルダ自動生成とREADMEでの案内に置換
- `.gitignore` に `bin/`, `obj/`, `*.user`, `publish/` を確認・補強(ビルド成果物・NuGet取得物はコミットしない)
- アイコン(`.ico`)は既存どおり Git LFS 管理を継続

### フェーズ1: 基盤移行(1〜2日)

- SDKスタイル csproj を新規作成(`net10.0-windows`, `UseWPF=true`)。ClickOnce/pfx遺物は持ち込まない
- `FLaunch.Core` プロジェクト作成、`ShortcutUtil`・`SettingManager`・`CommonConst` のロジックを移植
- BinaryFormatter → JSON移行。旧 `setting` ファイルは互換読み込みせず、初回起動時にデフォルト値で新規作成(設定はウィンドウ位置・サイズのみのため移行コスト不要と判断)

### フェーズ2: WPF UI構築(2〜4日)

- `MainWindow`: `TreeView` + `HierarchicalDataTemplate` でショートカットツリー表示、アイコンは `IconExtractor` で `ImageSource` 化
- トレイ常駐: H.NotifyIcon.Wpf(コンテキストメニュー: 最小化/フォルダを開く/更新/位置保存/About/終了)
- ホットキー: `HwndSource.AddHook` + RegisterHotKey(Ctrl+Shift+H、DEBUG時 Ctrl+Shift+J)
- キーバインド維持: Enter(開く)、Ctrl+A(フォルダ内一括起動)、Ctrl+W、Ctrl+O、Ctrl+S
- 二重起動防止(Mutex)、未処理例外ハンドラを `App.xaml.cs` へ移植

### フェーズ3: テスト・CI(1〜2日)

- `ShortcutScanner`(階層構造・ソート順)、`JsonSettingsStore`(往復整合)の単体テスト
- GitHub Actions: `windows-latest` で `dotnet build` + `dotnet test`
- 手動確認チェックリスト: ホットキー、トレイ操作、`.lnk`/`.url` 起動、一括起動、位置保存、二重起動防止、高DPI表示

### フェーズ4: 配布(0.5日)

ポータブル運用(フォルダごとコピーで移行完了)を前提に、単一exe発行とする。

- 推奨: `dotnet publish -r win-x64 --self-contained true /p:PublishSingleFile=true`(自己完結・単一exe)。コピー先PCに.NETランタイムが不要で真にポータブル。サイズは増える(目安60〜100MB、`/p:PublishTrimmed` はWPF非対応のため不可)
- 代替: `--self-contained false`(フレームワーク依存)。exeは数MBだが実行先PCに .NET 10 ランタイムのインストールが必要
- 単一exe発行時のパス解決は `Application.StartupPath` 相当ではなく `AppContext.BaseDirectory` を使用(展開先一時フォルダではなくexe配置フォルダを返す設定 `IncludeAllContentForSelfExtract` 等の挙動を発行後に必ず実機確認)

発行フォルダ構成(=配布物そのもの):

```
FLaunch/
  FLaunch.exe
  settings.json      # 初回起動時に自動生成
  shortcut/          # 初回起動時に自動生成。ユーザーが自由に構成
    tool/
      xxx.lnk
```
- 旧WinForms版ソースは移行完了後に削除(履歴はGitに残る)

**総工数目安: 5〜9人日**

## 6. リスクと対策

| リスク | 対策 |
|---|---|
| `Process.Start` の挙動差(UseShellExecute既定値変更) | フェーズ1で `ShortcutLauncher` に集約し明示指定。テスト必須 |
| `Icon.ExtractAssociatedIcon` はWindows専用API | `net10.0-windows` ターゲットなら System.Drawing.Common 利用可。問題なし |
| 高DPIでのアイコン・レイアウト崩れ | WPFは基本DPI対応。手動確認項目に追加 |
| WPF起動がWinFormsよりわずかに遅い | ReadyToRun発行(`/p:PublishReadyToRun=true`)で緩和可 |
| 旧設定ファイル(バイナリ)の非互換 | 設定項目が位置・サイズのみのため切り捨てを許容 |
| ドキュメントフォルダがOneDrive同期下にある場合のファイルロック・二重同期 | settings.json の書き込みは保存操作時のみ(Ctrl+S)で頻度が低く実害は小さい。問題が出た場合は同期除外を案内 |
| 単一exe発行時のベースパス解決 | `AppContext.BaseDirectory` に統一し、発行後に shortcut/settings の生成先を実機確認 |

## 7. 参考情報

- .NET 10はLTSとして2028年11月10日までサポート(.NET 8/9は2026年11月10日にEOS)
  - https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/
  - https://dotnet.microsoft.com/en-us/platform/support/policy
- WinUI 3にはネイティブのNotifyIconがなくWin32回避策が必要
  - https://albertakhmetov.com/posts/2025/using-notifyicon-in-winui-3/
  - https://www.nuget.org/packages/H.NotifyIcon.WinUI
- WPFでのグローバルホットキーはRegisterHotKey P/Invokeの確立パターンあり
  - https://blog.magnusmontin.net/2015/03/31/implementing-global-hot-keys-in-wpf/
