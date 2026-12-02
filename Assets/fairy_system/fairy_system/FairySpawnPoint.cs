using UnityEngine;

// 妖精が隠れる場所の目印。置く場所の種類(床・台の上・壁)を設定する。
//  Floor : 床に置く物(観葉植物、椅子、消火器など)
//  Table : 机やカウンターの上に置く物(小物、賞状の額など)
//  Wall  : 壁に掛ける物(時計、額縁、テレビなど)。壁から外へ向かって、青い矢印(Z)を向ける
public enum SpawnSurface { Any, Floor, Table, Wall }

public class FairySpawnPoint : MonoBehaviour
{
    public SpawnSurface surface = SpawnSurface.Floor;

    void OnDrawGizmos()
    {
        Gizmos.color = surface == SpawnSurface.Wall ? Color.cyan
                     : surface == SpawnSurface.Table ? Color.yellow
                     : surface == SpawnSurface.Floor ? Color.green : Color.white;
        Gizmos.DrawWireSphere(transform.position, 0.12f);
        Gizmos.DrawRay(transform.position, transform.forward * 0.3f);
    }
}
