学校の喫煙所(屋上)3Dモデル

models/ 内のOBJは、物ごとに分かれたモデルです(原点=その物の地面の中心、単位m、Y軸が上)。
  Gravel(砂利の地面) / WhiteWall(白い壁+コンクリートの縁) / FenceSection(木の柵1区間)
  WhiteRail(白い手すり) / WoodBox(木の箱) / AshOval(楕円の灰皿) / AshRound(細い丸い灰皿)
  AshArch(角の灰皿・アーチ天板) / AshWhite(白い灰皿) / SlabL・SlabM・SlabS(コンクリート板)
  smoking_area.mtl は全部のOBJが使う共通の色ファイルです(同じフォルダに置く)。
smoking_area_all.obj は、並べた全体を1つにしたものです(models フォルダと一緒に置く)。
default_layout.txt は、並べ方(Unityでの位置と向き)です。

Unityでは、OBJを1つずつSceneにドラッグして好きな位置に置けます。
壁が暗く見えるときは、OBJを選んで Model タブ > Normals を Calculate にして Apply。
ブラウザで配置を試す: smoking_area_3d.html(インターネット接続が必要)。
