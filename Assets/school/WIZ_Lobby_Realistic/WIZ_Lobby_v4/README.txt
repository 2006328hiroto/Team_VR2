WIZ風ロビー リアル版 (v4: 棚の残り・掲示板・パーティション等を追加)
=====================================================
単位: メートル / Y軸が上 / 部屋は 20m x 14m, 天井高 4.2m

■ 中身
  lobby.obj / lobby.mtl   … ロビー全体(209パーツ)。Unityで各パーツが子オブジェクトに分かれます
  parts/                  … パーツ別OBJ(位置はワールド座標のまま。原点に置けば全体と同じ位置)
  Textures/               … 御影石の床・壁、パイン板、集成材、天井のテクスチャ(+法線マップ)
  Editor/WizLobbySetup.cs … Unity用の一発セットアップスクリプト
  build_lobby.py          … 形状の生成スクリプト(寸法を変えて作り直せます)
  shelf_props.py          … 展示棚と小物の生成スクリプト(小物の位置は build_shelves() を編集)
  make_textures.py        … テクスチャの生成スクリプト
  make_prop_textures.py   … 認定証・書類・ポスター等のテクスチャ生成
  lobby_extras.py         … ホワイトボード・パーティション・バナー・イーゼル・吊り下げポスター
  make_extra_textures.py  … 合格率の掲示・ハロウィン切り抜き・表彰状・目録・バナー等のテクスチャ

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
  展示棚: Display_Shelf_01〜09 … 台形の側板(上ほど奥行きが浅い)、斜め張りの引き出し、
          傾斜板に立てかけた認定証(額縁付き)、上段の斜め張り背板、中段は石の壁が見える吹き抜け
  棚の小物 (すべて Prop_ で始まる個別オブジェクト。動かす・消すのも自由):
    Prop_Poster_Stand(+_Acrylic) ゲームコンテストのポスター / Prop_Folder_01〜07 紺の三つ折り書類
    Prop_Tablet_01〜05 木のスタンド付きタブレット / Prop_White_Monitor
    Prop_Excavator_01,02 ショベルカー / Prop_WheelLoader / Prop_Truck_01〜03 / Prop_Boxed_Car(+_Acrylic)
    Prop_Pumpkin_Bucket ハロウィンバケツ / Prop_Pumpkin_Pail / Prop_Witch_Hat_01〜03
    Prop_Maple_01,02 紅葉 / Prop_Persimmon_01〜03 柿 / Prop_Chestnuts 栗 / Prop_Succulent 多肉植物
    Prop_IT_Pop / Prop_Speaker / Prop_White_Cube / Prop_Controller / Prop_Rotary_Phone 黒電話
    Prop_Award_Frame / Prop_Fire_Alarm 火災報知器の展示 / Plant_Potted ドラセナの鉢植え
  追加した棚の小物 (5〜9列目):
    Prop_Felt_Hat_Black / Prop_Felt_Hat_Purple 顔付きフェルト帽子, Prop_Award_Hyoushou 表彰状, Prop_Chestnut_Burr いが栗
    Prop_Acrylic_Figure, Prop_Router, Prop_Jack_O_Lantern, Prop_Clear_Case, Prop_Keychains
    Prop_Envelope_Mokuroku 目録, Prop_Mini_Furniture 模型の家具, Prop_Fire_Alarm 火災報知器(ランプ・スピーカー・押しボタン)
    Prop_Drone_Big 大型ドローン, Prop_Drone_Small_01/02, Prop_VR_Goggles, Prop_Arch_Model 建築模型
    Prop_Temple_Model_01/02 寺の模型, Prop_Spire_Model 大聖堂の模型, Prop_Card_01〜03 説明カード
  掲示板まわり:
    Whiteboard_Panel_01〜04, Board_Notices 合格率の掲示8枚, Board_Felt_Halloween, Board_ThankYou_Poster,
    Board_Maple_Branch / Board_Maple_Leaves 紅葉の飾り, Sign_Wall_Black + Sign_Logo_Plate_02(ロゴを貼る板)
    Folding_Partition 木目パーティション, Rollup_Banner ロールアップバナー, Easel_Poster, Hanging_Poster 吊り下げポスター
  ※ ロゴや校名が入る物(ロールアップバナー、ロゴの板)は柄だけにしてあります。
     Textures/Lobby_Banner.png などを実物の写真に差し替えてください。
  ※ ハロウィン・紅葉など季節物は Prop_Pumpkin_*, Prop_Witch_Hat_*, Prop_Felt_Hat_*, Prop_Jack_O_Lantern, Prop_Maple_*, Prop_Persimmon_*, Prop_Chestnut*, Board_Felt_Halloween, Board_Maple_* を消せばOK
  ※ ポスター・認定証・書類の絵は Textures/Lobby_Poster.png などを差し替えれば変わります(実物の写真に替えてもOK)
  家具: Table_01〜06, Chair_01〜24
  外の景色: Exterior_*(ガラス越しの道路・建物。不要なら削除)
