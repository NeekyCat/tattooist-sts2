# 配布物の確認 / Verifying a release

[日本語](#日本語) · [English](#english)

## 日本語

**手元の Steam 版が、同じ版の GitHub Release と一致するか**を調べます。Steam の審査・自動更新中は最新版が異なることがあります。`main` は開発中の内容です。

1. ゲームを閉じ、Steam のダウンロード完了を待ちます。Scar の Workshop URL の `?id=` に続く数字が **項目 ID** です。`2868840` は本編、`3737335127` は BaseLib の ID です。
2. ゲームを入れた Steam ライブラリの `steamapps/workshop/content/2868840/項目ID/Scar/Scar.json` を開き、`id` が `Scar` であることと `version` を確認します。
3. そのバージョンの [GitHub Release](https://github.com/NeekyCat/tattooist-sts2/releases) で項目 ID、タグ、コミットを確認し、**通常版 ZIP** と `Scar-0.1.0-SHA256SUMS.txt` を同じフォルダーに保存します。GitHub が自動作成する Source code、BaseLib 同梱版は照合対象外です。
4. 次の例のパス・版・ID を置き換えます。PowerShell 7 で、確認済みの同じタグのソースを開きます。外部から入手したスクリプトを実行したくない場合は、下の手動確認を使えます。

## English

**Check whether your installed Steam copy matches the GitHub Release of the same version.** Review and download delays can put the channels on different versions. The `main` branch is for development.

1. Close the game and wait for Steam downloads to finish. Find Scar’s **item ID** after `?id=` in its Workshop URL. `2868840` identifies the game and `3737335127` identifies BaseLib.
2. Open `steamapps/workshop/content/2868840/ITEM_ID/Scar/Scar.json` in the Steam library containing the game. Confirm the `id` is `Scar` and read the `version`.
3. Check the item ID, tag and commit in the corresponding [GitHub Release](https://github.com/NeekyCat/tattooist-sts2/releases). Download its **standard ZIP** and `Scar-0.1.0-SHA256SUMS.txt` into the same folder. The automatically generated source archives and BaseLib bundle are outside this check.
4. Adjust the paths, version and ID below. Run PowerShell 7 from a reviewed copy of the matching source tag, or use the manual option below without running downloaded scripts.

## PowerShell 7

```powershell
$version = '0.1.0'
$downloads = "$HOME\Downloads"
$itemId = Read-Host 'Scar Workshop ID'
$content = "D:\SteamLibrary\steamapps\workshop\content\2868840\$itemId"
$sums = "$downloads\Scar-$version-SHA256SUMS.txt"
$zip = "$downloads\Scar-$version.zip"
./tools/verify-release.ps1 -Checksums $sums -Zip $zip -Content $content
```

`-Content` は `Scar` の **親** です。ZIP のみなら `-Content`、Steam のみなら `-Zip` を省略できます。両方を指定した場合は 2 行の `PASS` が必要です。

`-Content` is the **parent** of `Scar`. Omit `-Content` for a ZIP-only check or `-Zip` for Steam only. Expect two `PASS` lines when checking both.

### スクリプトを使わない確認 / Manual check

上の変数を設定し、最後のスクリプト呼び出しの代わりに次を実行します。

Set the variables above and replace the script invocation with these commands.

```powershell
Get-Content -LiteralPath $sums
Get-FileHash -Algorithm SHA256 -LiteralPath $zip | Format-List
Get-ChildItem -LiteralPath $content -Recurse -Force | Select-Object FullName
Get-ChildItem -LiteralPath "$content\Scar" -File -Force |
    Get-FileHash -Algorithm SHA256 | Format-List
```

- 一覧の 1 行目は ZIP 全体、続く 5 行は `Scar/Scar.json`、`Scar/Scar.dll`、`Scar/Scar.pck`、`Scar/LICENSE`、`Scar/CREDITS.md` です。パスごとに 64 桁すべてを照合し、余分なファイルがないことを確認します。必要なら確認済み ZIP を空の場所に展開し、`mods/Scar` にも同じ確認を行います。
- The first line covers the whole ZIP. The next five cover the manifest, DLL, PCK, license and credits in `Scar/`. Compare all 64 hex digits by filename and look for unexpected files. To check the ZIP payload manually, extract the verified ZIP into an empty folder and repeat for `mods/Scar`.

### 不一致と限界 / Mismatches and limits

同じソースから別々にビルドすると、DLL や PCK の SHA-256 が異なることがあります。公開時には、1 回のビルドで作成した通常版 ZIP と Workshop 用フォルダーを一組で使います。

一致が示すのは、取得したファイルが信頼するハッシュ一覧と同じ内容ということです。ソースから同じバイト列を再生成できること、ソースとバイナリの対応、安全性、公開者本人であることまでは証明できません。GitHub の変更不可リリースや署名は、配布後の差し替え対策や出所の確認に役立ちます。

不一致なら起動せず、版・項目 ID・ダウンロード先・二重導入を確認します。更新を待って再取得しても違う場合は[非公開で報告](../SECURITY.md)してください。

Separate builds of the same source can produce different DLL and PCK hashes. Each release uses the standard ZIP and Workshop files from one build.

A match establishes byte equality against a trusted checksum list. It does not establish reproducible builds, source-to-binary correspondence, safety or publisher identity. Immutable GitHub releases and signatures can help protect publication records.

On a mismatch, stop before launching the mod. Check the version, item ID, library path and duplicate installs. Let Steam finish updating and download again. If the mismatch persists, [report it privately](../SECURITY.md#english).
