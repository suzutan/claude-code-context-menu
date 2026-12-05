# context-menu-launcher

Windows Explorerの右クリックメニューに、選んだフォルダで任意のコマンドを実行する項目を追加するアプリ。設定画面で項目の追加・削除・並べ替えができ、起動する実行ファイルと引数を自由に指定できる。Claude CodeやCodexのようなCLIツールを、フォルダから直接ターミナルで開く用途を想定している。

![設定画面](docs/screenshot.png)

## 機能

- 右クリックメニューにサブメニューを追加し、その中に起動項目を並べる
- 項目ごとに表示名・実行ファイル・引数・アイコンを指定
- Windows Terminal、PowerShell、コマンドプロンプトで開くプリセット（実行するコマンドを残したまま起動方法を切り替え）
- 表示する場所を「フォルダの背景」「フォルダ」「ドライブ」から選択
- 登録済みのメニューをレジストリキー名を指定して取り込み
- 設定画面からフォルダを選んでテスト実行
- 管理者権限は不要（`HKEY_CURRENT_USER`にだけ書き込む）

## 動作環境

- Windows 10 / 11（x64、ARM64）

## インストール

[Releases](https://github.com/suzutan/context-menu-launcher/releases)から実行ファイルを取得し、好きな場所に置いて起動する。インストーラーは無い。

| ファイル | 内容 |
| --- | --- |
| `ContextMenuLauncher-win-x64.exe` | .NETランタイム同梱版（そのまま動く） |
| `ContextMenuLauncher-win-x64-framework-dependent.exe` | 軽量版（[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)が必要） |

ARM64向けは`win-arm64`の付いたファイルを使う。

## 使い方

1. `ContextMenuLauncher.exe`を起動する
2. 親メニューの表示名（例: `Claude Code`）を決める
3. 左の一覧で項目を選び、右側で表示名・実行ファイル・引数を編集する
4. 「保存してExplorerに反映」を押す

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

例: VS Codeでフォルダを開く

- 実行ファイル: `%LOCALAPPDATA%\Programs\Microsoft VS Code\Code.exe`
- 引数: `"{dir}"`

### プリセット

プリセットは「どのターミナルでフォルダを開くか」のテンプレートで、末尾に実行するコマンドを付けて使う。プリセットで作った項目に別のプリセットを適用すると、`claude --continue`のようなコマンド部分を残したまま起動方法だけを差し替える。

| プリセット | 引数（`claude`を実行する場合） |
| --- | --- |
| Windows Terminal + PowerShell 7 | `-d "{dir}" pwsh.exe -NoLogo -NoExit -Command claude` |
| Windows Terminal + Windows PowerShell | `-d "{dir}" powershell.exe -NoLogo -NoExit -Command claude` |
| Windows Terminal + コマンドプロンプト | `-d "{dir}" cmd.exe /k claude` |
| Windows Terminal（既定のプロファイル） | `-d "{dir}" claude` |
| PowerShell 7（単独ウィンドウ） | `-NoLogo -NoExit -WorkingDirectory "{dir}" -Command claude` |
| コマンドプロンプト（単独ウィンドウ） | `/k cd /d "{dir}" && claude` |

### レジストリキー名

メニューは`HKCU\Software\Classes\{Directory\Background,Directory,Drive}\shell\<レジストリキー名>`に登録する。既定は`ContextMenuLauncher`。

- キー名を変えて反映すると、前のキーを削除して新しいキーに登録する
- 既に存在するキー名を指定して反映するときは、上書きの確認を出す
- 「このキーから取り込む」で、登録済みのメニュー（手で作ったものを含む）を編集中の内容として読み込める

初回起動時は、`ContextMenuLauncher`と`ClaudeCode`（v0.1.0の既定）の順に登録済みのメニューを探して取り込む。

### コマンドラインからの反映

設定ファイルを用意済みなら、画面を開かずに反映・削除できる。dotfilesから適用するときに使う。

```text
ContextMenuLauncher.exe --apply    設定ファイルの内容をExplorerに反映
ContextMenuLauncher.exe --remove   Explorerからメニューを削除
```

### 設定ファイル

`%APPDATA%\context-menu-launcher\config.json`に保存する。

```json
{
  "registryKeyName": "ContextMenuLauncher",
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

## 制限事項

- Windows 11の新しい右クリックメニューには出ない。「その他のオプションを確認」（Shift+F10）で開くクラシックメニューに表示する。新メニューへの登録にはパッケージ化されたシェル拡張が必要なため、対応していない
- 親メニューは1つだけ登録できる
- 反映のたびにレジストリキー名配下を削除して作り直す。同じキーを手で編集していた場合は上書きする

## ビルド

.NET 10 SDKが必要。

```text
dotnet build
dotnet test
dotnet publish src/ContextMenuLauncher -c Release -r win-x64 -p:PublishSingleFile=true
```

コミット前の検査は[lefthook](https://github.com/evilmartians/lefthook)で行う。`lefthook install`で有効にする。

## ライセンス

[MIT](LICENSE)
