国際情報工科自動車大学校 3F単体 Unityパッケージ

全体版(IICT_Unity.zip)と同じプロジェクトに入れても、ぶつからないように名前を分けてあります。
  スクリプト名  : IICT3FBuilder(全体版は IICTBuildingBuilder)
  メニュー      : Tools > IICT > Build 3F / Delete 3F(全体版は Build Building / Delete Building)
  作る物の名前  : IICT_3F(全体版は IICT_Building)
  保存フォルダ  : Assets/IICT_3F(全体版は Assets/IICT)
  モデル/プレハブ: Assets/IICT_3F_Models, Assets/IICT_3F_Prefab(全体版は Assets/IICT_Models)
単位=メートル / 原点(0,0,0)=エレベーター中心の3Fの床の高さ(床の上面が y=0)。

【プレハブ(おすすめ・一番かんたん)】
  Assets/IICT_3F_Prefab/ に、完成済みのプレハブが2つ入っています。プロジェクトに合うほうを使う。
    IICT_3F_BuiltIn.prefab … 普通の「3D」プロジェクト用(標準シェーダー)
    IICT_3F_URP.prefab     … URPプロジェクト用
  使い方: ProjectのプレハブをSceneにドラッグするだけ。
  中身は 3F > 種類(Wall / Floor / ...) > パーツ(241個)。各パーツは箱(Cube)で、Inspector の
  Position / Rotation / Scale と Box Collider がそのまま使える(板の大きさは Scale)。
  プレハブ自体を直したいときは、プレハブをダブルクリック(Prefab Mode)で開いて編集 → 保存。
  色が全部ピンクなら、もう片方のプレハブを使う。ガラスは半透明(Transparent)になっている。
  ※ Unityが読み込めなかったとき(Consoleにエラーが出る)は、下のBのスクリプトで作れる。

【バラせるファイルの種類】
  IICT_3F_*.prefab  … ★完成品。パーツごとに位置・回転・大きさ・当たり判定つき。
  iict_3f_parts.dae … パーツごとに位置・回転・大きさを持つ(Unityが標準で読める)。
  iict_3f.obj       … パーツごとに別オブジェクトだが、OBJは各パーツの中心を持てない(回転は原点まわり)。
  IICT3FBuilder.cs  … ボタン1つでパーツを全部作る(Unity内で完結)。

【A. .dae を使う】
1. Assets/IICT_3F_Models/iict_3f_parts.dae をUnityに入れ、Sceneにドラッグ。
2. Hierarchy に IICT_3F_Parts ができる。パーツを選ぶと Inspector に 位置 / 回転 / 大きさ。
3. ガラスが不透明なら、.dae を選んで Materials タブでマテリアルを抽出し、Transparent にする。
4. 編集前に右クリック > Prefab > Unpack Completely をしておくと安全。

【B. スクリプトで作る】
1. Assets/Editor/IICT3FBuilder.cs を入れる(Assets/Editor フォルダ)。
2. 右下の回転マークが消えるまで待つ。Console(Window > General > Console)に赤いエラーが無いこと。
3. Tools > IICT > Build 3F を実行 → Console に「IICT 3F built. parts=241 ...」と出れば成功。
   Hierarchy に IICT_3F ができる。Inspector で位置・回転・大きさを編集できる。
   ※ もう一度 Build 3F を実行すると作り直し(手で直した分は消える)。先にPrefab化して保存する。
   ※ Tools > IICT > Delete 3F は3Fだけを消す(全体版の IICT_Building は消えない)。

【C. OBJ】 iict_3f.obj をドラッグ。パーツ241個が子オブジェクトに分かれて並ぶ。
   暗いときは Model タブ > Normals を Calculate にして Apply。

【ブラウザで見る】 iict_3f_3d.html(インターネット接続が必要)。パーツをタップして座標・サイズを編集できる。

【困ったとき】
- Tools が出ない → Assets/Editor にあるか、Console の赤いエラーを確認。
- 全部ピンク → もう片方のプレハブを使う(BuiltIn ↔ URP)。
