# NarouDownloader

[日本語](README.md)

A Windows tool to batch-download novels from multiple Japanese web novel sites and save them as **EPUB** or **TXT**.

## Supported sites

| Site | URL |
|---|---|
| 小説家になろう | https://syosetu.com/ |
| ノクターンノベルズ | http://noc.syosetu.com/ |
| ムーンライトノベルズ | http://mnlt.syosetu.com/ |
| ミッドナイトノベルズ | http://mid.syosetu.com/ |
| ハーメルン | https://syosetu.org/ |
| Arcadia | http://www.mai-net.net/ |
| 暁 | http://www.akatsuki-novels.com/ （※works with more than 300 episodes are not supported） |
| カクヨム | https://kakuyomu.jp/ |

## Requirements

- Windows 7 SP1 or later / Windows 10 / Windows 11
- .NET Framework 4.8

## Download

Get `NarouDownloader.exe` from the [Releases](https://github.com/CjangCjengh/NarouDownloader/releases) page.

## GUI usage

1. Run `NarouDownloader.exe`.
2. Paste the novel's top-page URL into the "Novel URL" field.  
   Example: `https://ncode.syosetu.com/n6316bn/`
3. Set the output format (EPUB / TXT), save folder, chapter range, thread count, etc.
4. Click the **Download** button.

### Language switch

Use the dropdown at the top of the window. The default is **Japanese**.

## Command-line / headless usage

When launched with arguments, the tool downloads one novel from the console without showing the GUI.

```batch
NarouDownloader --url <NOVEL_URL> [options]
```

### Main options

| Option | Description |
|---|---|
| `--out <path>` | Output file path (auto if omitted) |
| `--dir <path>` | Output directory (file name auto) |
| `--epub` / `--txt` | Output format (default: epub) |
| `--threads <n>` | Parallel thread count (default: 5) |
| `--interval <sec>` | Interval between batches in seconds (default: 0) |
| `--retry <n>` | Retry count (default: 3) |
| `--from <n>` | Start chapter |
| `--to <n>` | End chapter |
| `--no-image` | Do not download images |
| `--no-compress` | Do not compress EPUB |
| `--keep-html` | Keep HTML tags in TXT output |
| `--strip-blanks` | Remove blank lines in TXT output |
| `--vertical` | Output EPUB in vertical writing (default: on) |
| `--horizontal` | Output EPUB in horizontal writing |
| `--gothic` | Use Gothic font for EPUB body text (default: off) |
| `--mincho` | Use Mincho font for EPUB body text (default: on) |
| `--stop-on-error` | Stop on first error |
| `--lang <code>` | UI language (ja/en/zh-CN/zh-TW/ko/vi/th/id, default: ja) |
| `--cookie <string>` | Extra Cookie sent with every request |
| `--list-sites` | Show supported sites |

### Examples

```batch
NarouDownloader.exe --url "https://ncode.syosetu.com/n6316bn/" --epub --from 1 --to 10 --dir C:\Downloads
```

```batch
NarouDownloader.exe --url "https://kakuyomu.jp/works/4852201425154905871" --epub --from 1 --to 3
```

### Sites protected by Cloudflare

Sites such as Hameln (`syosetu.org`) may be blocked by bot detection.  
You can sometimes work around this by passing a `cf_clearance` cookie obtained from your browser.

```batch
NarouDownloader.exe --url "https://syosetu.org/novel/38552/" --cookie "cf_clearance=xxxxx"
```

## Build

You can build with Visual Studio 2019+ or MSBuild.

```batch
msbuild NarouDownloader.csproj -p:Configuration=Release
```

## Disclaimer

- This tool is intended for personal use only. Please follow each site's terms of service.
- Excessive access can overload servers; adjust the thread count and interval accordingly.
- Site-side changes may break scraping.

## License

MIT License
