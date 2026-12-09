# SQL クエスト（穴埋めで学ぶ SQL / Unity）

## 起動
1. Unity Hub でこのフォルダ（`C:\AI\SQLGame`）を開く（確認済み: Unity 6000.0.73f1）
2. 好きなシーン（空の SampleScene で OK）で ▶ Play → ゲームが自動で起動

## 遊び方
- **ステージモード**: SQL の空欄を埋めて「実行」(Enter)。プレイヤーの SQL を実際にデータベースで実行し、
  模範解答の実行結果と一致すれば正解（文字列比較ではないので、同じ結果になる別解も正解）。
- **フリーSQL モード**: 自由に SQL を実行できるサンドボックス。
- 進行状況は PlayerPrefs に保存。

## 構成
- シーン: `Menu`（メニュー） / `Main`（SQL クエスト） / `Scratch`（ブロックでプログラミング）
- UI はヒエラルキー上の Canvas（uGUI）。位置・色・文字はインスペクターで自由に編集できます。
  各シーンの `〜Controller` オブジェクトが UI の参照を持っています（オブジェクトを削除すると動かなくなるので注意）。
- ステージ一覧・表・ブロックなど数が変わる部分は、実行時に `Content` の下へ自動生成されます。
- レイアウトを初期状態に作り直す: 上部メニュー **SQLGame → レイアウトを作成（全シーン）**（手での変更は消えます）
- `Assets/Scripts/MiniSql/` — C# だけで書いた SQL エンジン
- `Assets/Scripts/Game/` — SQL クエスト（`Stages.cs` 問題, `Textbook.cs` 教科書, `SqlController.cs` 画面）
- `Assets/Scripts/BlockGame/` — ブロックゲーム（`BlockCore.cs` ステージ・ノート, `BlockController.cs` 画面）
- `Assets/Scripts/Common/` — メニュー, UI 部品ヘルパー（`UiKit.cs`）
- `Tools/gen_art.py` — 背景・UI 画像の生成スクリプト
