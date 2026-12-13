using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting;
/// <summary>
/// 対象に取るためのリストを管理するクラス
/// </summary>

public class TargetListManager : MonoBehaviour
{
    private List<GameObject> m_magicTargets = new List<GameObject>(); // 魔法攻撃対象のリスト

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //Debug.Log($"魔法攻撃対象の数は{m_magicTargets.Count}です。");
    }

    // 魔法攻撃対象を追加するメソッド
    // target： 追加する魔法攻撃対象のObject
    public void AddMagicTargets(GameObject addObj)
    {
        m_magicTargets.Add(addObj);
    }

    // 魔法攻撃対象を削除するメソッド
    // target： 削除する魔法攻撃対象のObject
    public void RemoveMagicTargets(GameObject removeObj)
    {
        m_magicTargets.Remove(removeObj);
    }

    // 魔法攻撃対象のリストを取得するメソッド(コピーを渡すよ)
    public List<GameObject> GetMagicTargets()
    {
        return new List<GameObject>(m_magicTargets);
    }
}
