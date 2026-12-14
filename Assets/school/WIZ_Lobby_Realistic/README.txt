WIZ風ロビー リアル版 (v2)
=========================
単位: メートル / Y軸が上 / 部屋は 20m x 14m, 天井高 4.2m

■ 中身
  lobby.obj / lobby.mtl   … ロビー全体(134パーツ)。Unityで各パーツが子オブジェクトに分かれます
  parts/                  … パーツ別OBJ(位置はワールド座標のまま。原点に置けば全体と同じ位置)
  Textures/               … 御影石の床・壁、パイン板、集成材、天井のテクスチャ(+法線マップ)
  Editor/WizLobbySetup.cs … Unity用の一発セットアップスクリプト
  build_lobby.py          … 形状の生成スクリプト(寸法を変えて作り直せます)
  make_textures.py        … テクスチャの生成スクリプト

■ Unityでの手順 (Built-in / URP 対応)
  1. このフォルダごと Assets に入れる(Editor フォルダもそのまま)
  2. lobby.obj をシーンに置いて、Hierarchyで選択
  3. メニュー Tools > WIZ Lobby > 1. Setup を実行
       - マテリアル作成(Assets/WizLobby_Materials)と割り当て
         床はツヤあり(映り込み)、ガラスは透明、天井パネルは発光
       - 天井の照明パネル・ダウンライトの位置にライトを自動配置 + 外光
       - 部屋サイズの Reflection Probe(Box Projection)を配置 → 床に照明や棚が映り込みます
       - Lightmap UV 生成をONにしてStatic設定
  4. Tools > WIZ Lobby > 2. Bake Lighting で間接光をベイク(数分かかります)
  5. さらにリアルにするなら(URP): Volume を置いて Bloom / Tonemapping(ACES) / SSAO を追加

  ※ HDRP はマテリアルの基本設定だけ対応です(ライトの明るさは調整が必要)

■ よく触りそうなパーツ名
  受付: Reception_Counter_Body/Base/Band/Top, Reception_Canopy, Reception_Canopy_Poles
  事務室: Office_Block, Office_Door, Office_Window_Counter, Sign_Wall_Wood
          Sign_Logo_Plate … ロゴ画像を貼る板(学校のロゴの写真をテクスチャにして貼ってください)
  テレビ: TV_Screen … 画面だけ別オブジェクト。UVが0〜1なので Video Player の出力をそのまま貼れます
  照明: LightPanel_01〜, Downlight_01〜(消すとライトも配置されません)
  展示: Display_Shelf_01〜09, Display_Items, Whiteboard_Panel_01〜04
  家具: Table_01〜06, Chair_01〜24
  季節物: Display_Halloween_Hats(不要なら削除)
  外の景色: Exterior_*(ガラス越しの道路・建物。不要なら削除)
