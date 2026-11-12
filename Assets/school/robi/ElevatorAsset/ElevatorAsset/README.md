# エレベーター扉・呼び出しボタン（Unity VR用）

## 中身
```
Models/   Elevator.fbx   … Unity用（パーツ分割・階層付き・テクスチャ埋め込み）
          Elevator.obj/.mtl … 汎用（パーツ分割、ただし階層・ピボットなし）
          Elevator.blend … 元データ（Blenderで形を直したいとき用）
Textures/ 御影石・網入りガラス・階数表示(0〜9)・方向矢印・車椅子マーク
Scripts/  ElevatorDoorController.cs / ElevatorCallButton.cs（簡易トリガー開閉）
```

## パーツ構成（FBX）
```
Elevator_Root
├ Frame            … Frame_Granite_L / R / Top（御影石の三方枠）
│                    Frame_Jamb_L / R / Top（ステンレス枠）, Frame_Sill（敷居）
├ Doors            … Door_L, Door_R（各扉）
│                    └ Door_*_Glass（網入りガラス）, Door_*_WindowTrim（窓枠）
└ CallPanel        … 乗場ボタン盤（黒）
   ├ Indicator_Window / Indicator_Digit（階数「1」）/ Indicator_Direction（上矢印）
   ├ Button_Up            └ _Bezel, _Cap(└ _Arrow), _Lamp
   ├ KeySwitch, WheelchairSign
   └ Button_Up_Wheelchair └ _Bezel, _Cap(└ _Arrow), _Lamp
```
ピボット（原点）は各パーツの中心にあり、個別に動かしたり拡大縮小したりできます。

## 寸法（写真から推定。1単位＝1m）
- 扉の開口：幅0.80 × 高さ2.00（扉は左右に1枚ずつ開くセンターオープン）
- 御影石枠：外寸 幅1.08 × 高さ2.14、奥行0.16
- ボタン盤：幅0.10 × 高さ0.70、床から0.80〜1.50、開口中心から右へ0.74
- 原点 = 床面・開口の中央・壁の表面。壁は Elevator_Root を基準に置いてください

## Unityへの取り込み（URP）
1. `Models/Elevator.fbx` と `Textures` フォルダを Assets に入れます。
2. FBXのインポート設定 → Model タブで **Bake Axis Conversion** にチェックを入れて Apply（Root の X -90° 回転が消えます）。
3. Materials タブ → **Extract Materials** でマテリアルを取り出します（URP/Lit になります）。
4. マテリアルの調整：
   - `M_WiredGlass`：Surface Type を **Transparent** に変更
   - `M_IndicatorDigit`：Emission をオンにし、色を赤、テクスチャを T_Digit_1
   - `M_ButtonArrow` / `M_IndicatorDirection`：Emission をオン（色は黒のままでOK。点灯はスクリプトが行います）
5. 正面（人が立つ側）は **+Z 方向** を向いています。向きが逆なら Y を180°回転してください。
6. 扉が開いた奥は空っぽなので、かごの内装か暗い箱を置いてください。

## 開閉スクリプト（簡易トリガー）
1. `Elevator_Root` に **ElevatorDoorController** を付けます（Door_L/R は自動で見つかり、BoxCollider も自動で付きます）。
2. `Button_Up` と `Button_Up_Wheelchair` に **ElevatorCallButton** を付けます。
3. VRの手に **Collider ＋ Rigidbody（Is Kinematic）** を付けます。手がボタンに触れると押し込まれて矢印が点灯し、扉が開きます。数秒後に自動で閉まります。
   - 手以外で反応してほしくないときは、ボタンの `Hand Tag` に手のタグ名を入れてください。
   - 開く距離・速さ・自動で閉まるまでの時間は Inspector で変えられます。
- スクリプトは **FBX版でのみ** 動きます（OBJは階層とピボットがないため）。
