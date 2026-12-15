using Fusion;
using UnityEngine;
/// <summary>
/// 盾に必要なデータを管理するクラス
/// </summary>
public class Shield : MonoBehaviour
{
    private NetworkMecanimAnimator m_animator; // アニメーター


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_animator = GetComponent<NetworkMecanimAnimator>();
    }

    // Update is called once per frame
    void Update()
    {
        //Debug.Log(m_animator);
    }

    // アニメーターを取得する関数
    public NetworkMecanimAnimator Animator
    {
        get { return m_animator; }
    }

    // アニメーターを取得する関数
    public NetworkMecanimAnimator GetAnimator()
    {
        m_animator = GetComponent<NetworkMecanimAnimator>();
        return m_animator;
    }
}
