# NarouDownloader

[![English](README_en.md)](README_en.md)

複数の日本語小説投稿サイトから小説を一括ダウンロードし、**EPUB** / **TXT** 形式で保存する Windows 向けツールです。

## 対応サイト

| サイト | URL |
|---|---|
| 小説家になろう | https://syosetu.com/ |
| ノクターンノベルズ | http://noc.syosetu.com/ |
| ムーンライトノベルズ | http://mnlt.syosetu.com/ |
| ミッドナイトノベルズ | http://mid.syosetu.com/ |
| ハーメルン | https://syosetu.org/ |
| Arcadia | http://www.mai-net.net/ |
| 暁 | http://www.akatsuki-novels.com/ （※300章以上ある作品は未対応） |
| カクヨム | https://kakuyomu.jp/ |

## 必要環境

- Windows 7 SP1 以降 / Windows 10 / Windows 11
- .NET Framework 4.8

## ダウンロード

[Releases](https://github.com/CjangCjengh/NarouDownloader/releases) から `NarouDownloader.exe` を取得してください。

## 使い方（GUI）

1. `NarouDownloader.exe` を起動します。
2. 「小説URL」欄に、ダウンロードしたい作品のトップページ URL を入力します。  
   例：`https://ncode.syosetu.com/n6316bn/`
3. 出力形式（EPUB / TXT）、保存フォルダ、章範囲、並列スレッド数などを設定します。
4. 「ダウンロード」ボタンを押します。

### 言語の切り替え

画面上部のドロップダウンから表示言語を切り替えられます。  
初期状態は **日本語** です。

## 使い方（コマンドライン / 無頭モード）

引数を付けて実行すると、コンソールから 1 作品をダウンロードできます。

```batch
NarouDownloader --url <小説URL> [オプション]
```

### 主なオプション

| オプション | 説明 |
|---|---|
| `--out <パス>` | 出力ファイルパス（省略時は自動） |
| `--dir <パス>` | 出力ディレクトリ（ファイル名は自動） |
| `--epub` / `--txt` | 出力形式（既定：epub） |
| `--threads <n>` | 並列スレッド数（既定：5） |
| `--interval <秒>` | バッチ間隔秒（既定：0） |
| `--retry <n>` | リトライ回数（既定：3） |
| `--from <n>` | 開始章 |
| `--to <n>` | 終了章 |
| `--no-image` | 画像をダウンロードしない |
| `--no-compress` | EPUB を圧縮しない |
| `--keep-html` | TXT 出力時に HTML を保持 |
| `--strip-blanks` | TXT 出力時に空行を除去 |
| `--vertical` | EPUB を縦書きで出力する（既定：有効） |
| `--horizontal` | EPUB を横書きで出力する |
| `--gothic` | EPUB の本文フォントをゴシック体にする（既定：無効） |
| `--mincho` | EPUB の本文フォントを明朝体にする（既定：有効） |
| `--stop-on-error` | エラー時に中断 |
| `--lang <コード>` | 表示言語（ja/en/zh-CN/zh-TW/ko/vi/th/id、既定：ja） |
| `--cookie <文字列>` | 全リクエストに追加する Cookie |
| `--list-sites` | 対応サイト一覧を表示 |

### 使用例

```batch
NarouDownloader.exe --url "https://ncode.syosetu.com/n6316bn/" --epub --from 1 --to 10 --dir C:\Downloads
```

```batch
NarouDownloader.exe --url "https://kakuyomu.jp/works/4852201425154905871" --epub --from 1 --to 3
```

### Cloudflare 保護下のサイトについて

ハーメルン（`syosetu.org`）などは Cloudflare などのボット検知でアクセスがブロックされることがあります。  
ブラウザで取得した `cf_clearance` Cookie を `--cookie` で渡すことで回避できる場合があります。

```batch
NarouDownloader.exe --url "https://syosetu.org/novel/38552/" --cookie "cf_clearance=xxxxx"
```

## ビルド

Visual Studio 2019 以降、または MSBuild があればビルドできます。

```batch
msbuild NarouDownloader.csproj -p:Configuration=Release
```

## 免責事項

- 本ツールは個人の利用を目的としています。各サイトの利用規約を遵守してください。
- 過度なアクセスはサーバーに負荷をかけるため、スレッド数や間隔を調整してください。
- サイト側の仕様変更により取得できなくなることがあります。

## License

MIT License
