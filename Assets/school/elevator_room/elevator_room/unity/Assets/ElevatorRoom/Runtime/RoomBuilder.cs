// 部屋のルート。設定ファイルのパスと、読み込んだ設定(配列定義・マテリアル)を保持する。
// 生成・保存などの処理は Editor/RoomBuilderUtil.cs にある(エディタ専用)。
using UnityEngine;

namespace ElevatorRoom
{
    [DisallowMultipleComponent]
    public class RoomBuilder : MonoBehaviour
    {
        [Tooltip("設定ファイル(JSON)のパス。プロジェクトフォルダからの相対パスか絶対パス")]
        public string jsonPath = "Assets/ElevatorRoom/Config/elevator_room.json";

        [Tooltip("生成したマテリアルの保存先")]
        public string materialFolder = "Assets/ElevatorRoom/Generated/Materials";

        [Tooltip("推定パーツを色分け表示する(橙=目視推定 / 青=JIS規格)")]
        public bool highlightEstimated;

        [Tooltip("structure/door に MeshCollider を付ける(VRで歩く・触る用)")]
        public bool addColliders = true;

        /// <summary>最後に読み込んだ設定。配列定義・マテリアル・メタ情報の保持用。</summary>
        public RoomConfig config = new RoomConfig();
    }
}
