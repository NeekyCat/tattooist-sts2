# Scar The Tattooist ｜ ルーン彫師スカー

**日本語** · [English](README.en.md)　｜　[カード一覧](docs/CARDS.md) · [更新履歴](docs/CHANGELOG.md) · [制作に参加する](CONTRIBUTING.md) · [配布物の照合](docs/VERIFY.md#日本語)

[GitHub](https://github.com/NeekyCat/tattooist-sts2) · [Releases](https://github.com/NeekyCat/tattooist-sts2/releases) · [Issues](https://github.com/NeekyCat/tattooist-sts2/issues) · [Pull requests](https://github.com/NeekyCat/tattooist-sts2/pulls)

<img align="right" width="85" src="docs/workshop/image.png" alt="スカーのゲーム内アイコン">

**Scar The Tattooist** は Slay the Spire 2 にプレイアブルキャラクターを追加する非公式・無料の MOD です。カードにルーンを刻んで魔力を込め、時には自身にルーンを彫って力を得る、インクレットの変異体「スカー」とともに登塔を目指してください。

| Scar | 対象環境 | 必須 MOD | ゲーム内の言語 |
| --- | --- | --- | --- |
| [v0.1.0 初回公開版](docs/CHANGELOG.md) | Windows Steam 版 v0.115.0 | [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) 3.4.10 以上 | 日本語・英語・簡体字中国語・韓国語 |

専用カード **82 種**、新規エンチャント **13 種**、レリック **4 種**、ポーション **1 種**を追加します。カードには本編のエンチャント枠を使います。コレクションは本編と同じく、プレイ中に発見したものから埋まっていきます。

## インストール

**Workshop と手動導入のどちらか一方を選んでください。** 進行中のランを終えるかセーブをバックアップし、ゲームを閉じてから導入します。既存セーブとの互換性、マルチプレイ、他のゲーム版での動作は未確認です。

### Steam Workshop

1. [GitHub Releases](https://github.com/NeekyCat/tattooist-sts2/releases) で対象の版を開き、Scar の Workshop リンクをたどります。リンクがまだない場合は公開準備中です。
2. [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) と Scar をサブスクライブします。
3. ダウンロード後、ゲームの MOD 画面で両方を有効にし、必要に応じて再起動します。

### 手動導入

1. [BaseLib v3.4.10](https://github.com/Alchyr/BaseLib-StS2/releases/tag/v3.4.10) 以上を用意します。
2. [GitHub Releases](https://github.com/NeekyCat/tattooist-sts2/releases) から通常版の `Scar-0.1.0.zip` をダウンロードします。GitHub が自動生成する「Source code」は開発用です。
3. ZIP を展開し、`mods/Scar` フォルダーを `SlayTheSpire2.exe` と同じ階層の `mods` 内にコピーします。`mods/Scar/` の直下に `Scar.json`、`Scar.dll`、`Scar.pck` があることを確認し、ゲームで両方の MOD を有効にします。

削除するときはランを終えてゲームを閉じ、購読を解除するか、手動版の `mods/Scar` をゲームの外に移します。他の MOD が使う BaseLib は残してください。

## イラストを描いてくださる方を特に募集しています

**カード 1 枚のラフから歓迎します。** [GitHub の Issues](https://github.com/NeekyCat/tattooist-sts2/issues/new/choose) で描きたいカード名と構図を教えてください。翻訳の修正、プレイ報告、バランス調整、コードや文書の改善も歓迎します。悪意あるコードや不審なファイルの混入を防ぐため、管理者が変更内容を一件ずつ手作業で確認し、承認します。返信やマージまで時間がかかることがあります。

企画・アイデア・キャラクター原案は作者自身のものです。初版の Scar 独自のコードと画像はすべて Codex で生成しました。日本語が原文で、英語・簡体字中国語・韓国語はすべて Codex による翻訳です。不自然な表現や効果の読み違いに気づいたら、言語、カード名、現在の文、修正案をお知らせください。

[イラスト・翻訳・開発の参加方法](CONTRIBUTING.md) · [制作者と利用条件](CREDITS.md) · [セキュリティ報告](SECURITY.md)

## Workshop 版と GitHub 版の照合

リリース用のタグ `v0.1.0` から一度だけビルドし、同じ `Scar` フォルダーを両方に配布します。Releases にはコミット ID、Workshop ID、通常版 ZIP と SHA-256 一覧を掲載します。Steam の審査や同期中は配信版に差が出るため、手元の `Scar.json` と同じ版の Release を選んでください。ファイル単位の照合方法と、照合で分かる範囲は[配布物の確認](docs/VERIFY.md)にまとめています。

## 開発とライセンス

公開ソースには原画を含めていません。PowerShell 7、.NET 9 SDK、対象のゲーム本体を用意し、`./build.ps1 -CodeOnly` でコードと翻訳をテストできます。原画を使ったパッケージ作成は作者が担当します。[開発環境とテスト](CONTRIBUTING.md#開発環境)

Scar 独自のコード・文書・翻訳は [MIT](LICENSE)、独自画像は [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/deed.ja) です。許諾できる権利の範囲で適用します。本編や第三者の権利は各権利者に帰属します。Mega Crit とは無関係の非公式作品で、[同社の方針](https://megacrit.com/content-policy/)により寄付を除く MOD の収益化は禁止されています。[適用範囲とクレジット](CREDITS.md)をご確認ください。
