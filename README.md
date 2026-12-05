# claude-code-context-menu

Windows Explorerの右クリックメニューに、そのフォルダでClaude Codeを起動する項目を追加するアプリ。設定画面で項目の追加・削除・並べ替えができ、起動する実行ファイルと引数を自由に指定できる。

![設定画面](docs/screenshot.png)

## 機能

- 右クリックメニューに「Claude Code」サブメニューを追加し、その中に起動項目を並べる
- 項目ごとに表示名・実行ファイル・引数・アイコンを指定
- Windows Terminal、PowerShell、コマンドプロンプト向けのプリセット
- 表示する場所を「フォルダの背景」「フォルダ」「ドライブ」から選択
- 登録済みのメニュー（`HKCU\Software\Classes\*\shell\ClaudeCode`）を初回起動時に取り込み
- 設定画面からフォルダを選んでテスト実行
- 管理者権限は不要（`HKEY_CURRENT_USER`にだけ書き込む）

## 動作環境

- Windows 10 / 11（x64、ARM64）
- Claude Code（`claude`コマンドにPATHが通っていること）

## インストール

[Releases](https://github.com/suzutan/claude-code-context-menu/releases)から実行ファイルを取得し、好きな場所に置いて起動する。インストーラーは無い。

| ファイル | 内容 |
| --- | --- |
| `ClaudeContextMenu-win-x64.exe` | .NETランタイム同梱版（そのまま動く） |
| `ClaudeContextMenu-win-x64-framework-dependent.exe` | 軽量版（[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)が必要） |

ARM64向けは`win-arm64`の付いたファイルを使う。

## 使い方

1. `ClaudeContextMenu.exe`を起動する
2. 左の一覧で項目を選び、右側で表示名・実行ファイル・引数を編集する
3. 「保存してExplorerに反映」を押す

一覧のチェックを外した項目はメニューに出ない。メニューを消すときは「Explorerから削除」を押す。設定ファイルは残るため、あとで再度反映できる。

### 引数の書き方

| 記法 | 意味 |
| --- | --- |
| `{dir}` | 右クリックしたフォルダのパス。レジストリには`%V\.`として登録する |
| `%V` | Explorerが渡すフォルダのパス（そのまま登録する） |
| `%LOCALAPPDATA%`など | 環境変数。実行時に展開する |

`{dir}`はダブルクォートで囲んで使う。末尾に`\.`を付けて登録するのは、ドライブ直下（`C:\`）を`"C:\"`と渡すと閉じクォートがエスケープされて壊れるため。

例: Windows Terminal + PowerShell 7で`claude --continue`を起動する

- 実行ファイル: `%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe`
- 引数: `-d "{dir}" pwsh.exe -NoLogo -NoExit -Command claude --continue`

### コマンドラインからの反映

設定ファイルを用意済みなら、画面を開かずに反映・削除できる。dotfilesから適用するときに使う。

```text
ClaudeContextMenu.exe --apply    設定ファイルの内容をExplorerに反映
ClaudeContextMenu.exe --remove   Explorerからメニューを削除
```

### 設定ファイル

`%APPDATA%\claude-code-context-menu\config.json`に保存する。

```json
{
  "registryKeyName": "ClaudeCode",
  "menuTitle": "Claude Code",
  "icon": "",
  "showOnBackground": true,
  "showOnDirectory": true,
  "showOnDrive": false,
  "entries": [
    {
      "enabled": true,
      "label": "claude",
      "executable": "%LOCALAPPDATA%\\Microsoft\\WindowsApps\\wt.exe",
      "arguments": "-d \"{dir}\" pwsh.exe -NoLogo -NoExit -Command claude",
      "icon": ""
    }
  ]
}
```

`registryKeyName`は画面から変更できない。変更するときは、先に「Explorerから削除」で古いキーを消してから書き換える。

## 制限事項

- Windows 11の新しい右クリックメニューには出ない。「その他のオプションを確認」（Shift+F10）で開くクラシックメニューに表示する。新メニューへの登録にはパッケージ化されたシェル拡張が必要なため、対応していない
- 反映のたびに`registryKeyName`配下を削除して作り直す。同じキー名を手で編集していた場合は上書きする

## ビルド

.NET 10 SDKが必要。

```text
dotnet build
dotnet test
dotnet publish src/ClaudeContextMenu -c Release -r win-x64 -p:PublishSingleFile=true
```

コミット前の検査は[lefthook](https://github.com/evilmartians/lefthook)で行う。`lefthook install`で有効にする。

## ライセンス

[MIT](LICENSE)
