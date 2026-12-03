using UnityEngine;
using System.Collections.Generic;
/// <summary>
/// カメラのロックオンを管理するクラス
/// </summary>
public class CameraLockOnChack : MonoBehaviour
{
    private List<GameObject> m_lockOnTargets = new List<GameObject>(); // ロックオン対象のリスト

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // ロックオン対象を追加するメソッド
    // target： 追加するロックオン対象のGameObject
    public void AddLockOnTarget(GameObject target)
    {
        if (!m_lockOnTargets.Contains(target)) // 追加する前に、ダブっていないか確認
        {
            m_lockOnTargets.Add(target);
        }
    }

    // ロックオン対象を削除するメソッド
    // target： 削除するロックオン対象のGameObject
    public void RemoveLockOnTarget(GameObject target)
    {
        if (m_lockOnTargets.Contains(target)) // 削除する前に、リストに存在するか確認
        {
            m_lockOnTargets.Remove(target);
        }
    }

    // ロックオン対象のリストを取得するメソッド(コピーを渡すよ)
    public List<GameObject> GetLockOnTargets()
    {
        return new List<GameObject>(m_lockOnTargets);
    }
}
