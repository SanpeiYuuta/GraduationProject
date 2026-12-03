using Fusion;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
/// <summary>
/// サンドバックのヒットステート(喰らいステート)
/// </summary>

public class PunchingBagHitState : PunchingBagBaseState
{
    // 受けた攻撃の名前
    private string m_hitAttackName;

    // ヒットストップの時間
    private float m_maxHitShotTime;
    private float m_countHitShotTime;

    // ノックバック
    private Vector3 m_knockbackDirectionVec;
    private float m_knockbackForce;
    //private Vector3 m_moveKnockbackMoveVec;
    private Vector3 m_totalKnockbackDirectionVec;
    private bool m_isKnockback; // ノックバックしたかのフラグ

    // 親オブジェクト座標
    private Vector3 m_parentPos;
    // 攻撃オブジェクト座標
    private Vector3 m_attackPos;

    // 魔法弾
    private List<NetworkObject> m_magics = new List<NetworkObject>();

    public PunchingBagHitState(GameObject parentObject):base(parentObject)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();

        // 初期化
        m_countHitShotTime = 0.0f;
        m_isKnockback = false;

        AttackManager manager = GameObject.Find("AttackManager").GetComponent<AttackManager>();
        AttackDeta hitAttack = manager.GetAttackDeta(m_hitAttackName);

        // ヒットストップの時間を決める
        m_maxHitShotTime = hitAttack.hitStopTime;
        // ノックバックの大きさを受け取る
        m_knockbackDirectionVec = hitAttack.knockbackDirection.normalized;
        m_knockbackForce = hitAttack.knockbackForce;

        m_parentPos = m_parentObject.transform.position;

        
        // 攻撃を受けた方向
        var attackDirectionVec = m_parentPos - m_attackPos;
        attackDirectionVec.Normalize();
        //m_attackAngle = Mathf.Atan2(directionVec.z, directionVec.x);


        m_totalKnockbackDirectionVec = Quaternion.AngleAxis(Mathf.Atan2(m_knockbackDirectionVec.z, m_knockbackDirectionVec.x) * Mathf.Rad2Deg - 90.0f, Vector3.up) * attackDirectionVec;
        m_totalKnockbackDirectionVec.Normalize();
        //Debug.Log("ノックバックの方向：" + m_totalKnockbackDirectionVec);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        // ヒットストップ時間計測
        m_countHitShotTime += m_deltaTime;
        var punchingBag = m_parentObject.GetComponent<PunchingBag>();

        // ヒットストップの時間が過ぎたのでノックバックする
        if (m_countHitShotTime < m_maxHitShotTime)
        {
            // まるで時間が止まったかのように攻撃を受けた側の動きを止める
            punchingBag.Velocity = Vector3.zero;
            return;
        }
        else if(m_countHitShotTime >= m_maxHitShotTime && !m_isKnockback)
        {
            // ノックバック判定
            var punchigBagVelocity = m_totalKnockbackDirectionVec * m_knockbackForce;
            punchigBagVelocity.y = m_knockbackDirectionVec.y * m_knockbackForce;

            punchingBag.Velocity = punchigBagVelocity;

            m_isKnockback = true;
        }

        //// ノックバック判定
        //var punchigBagVelocity = m_totalKnockbackDirectionVec * m_knockbackForce;
        //punchigBagVelocity.y = m_knockbackDirectionVec.y * m_knockbackForce;

        ////Debug.Log(punchigBagVelocity);

        //punchingBag.Velocity = punchigBagVelocity;
        //Debug.Log("ノックバックの大きさ：" + m_knockbackForce);
        // ノックバック減少
        m_knockbackForce -= m_knockbackForce * 0.2f;

        // ノックバックが終わったら元のステートに戻る
        if(m_knockbackForce <= 0.1f)
        {
            // Defaultステートに戻る
            punchingBag.PunchingBagStateMachineBase.ChangeState("Default");
        }
    }

    public override void OnExit()
    {
        base.OnExit();
    }

    public string AttackName
    {
        set { m_hitAttackName = value; }
        get { return m_hitAttackName; }
    }

    public Vector3 AttackPos
    {
        set { m_attackPos = value; }
        get { return m_attackPos; }
    }

    public List<NetworkObject> Magics
    {
        set { m_magics = value; }
        get { return m_magics; }
    }
}
