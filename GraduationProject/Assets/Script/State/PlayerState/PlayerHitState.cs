using Fusion;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// プレイヤーのヒットステート(喰らいステート)
/// </summary>

public class PlayerHitState : PlayerStateBase
{
    // 受けた攻撃の名前
    private string m_hitAttackName;

    // ヒットストップの時間
    private float m_maxHitShotTime;
    private float m_countHitShotTime;

    // ノックバック
    private Vector3 m_knockbackDirectionVec;
    private float m_knockbackForce;
    private Vector3 m_totalKnockbackDirectionVec;
    private bool m_isKnockback; // ノックバックしたかのフラグ

    // 親オブジェクト座標
    private Vector3 m_parentPos;
    // 攻撃オブジェクト座標
    private Vector3 m_attackPos;

    // 生成された魔法弾配列
    private List<NetworkObject> m_magics = new List<NetworkObject>();

    public PlayerHitState(NetworkObject parentObject, GameObject cameraObject) : base(parentObject, cameraObject)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();

        // 初期化
        m_countHitShotTime = 0.0f;
        m_isKnockback = false;
        m_magics = new List<NetworkObject>(m_playerAvatar.Magics);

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

        m_totalKnockbackDirectionVec = Quaternion.AngleAxis(Mathf.Atan2(m_knockbackDirectionVec.z, m_knockbackDirectionVec.x) * Mathf.Rad2Deg - 90.0f, Vector3.up) * attackDirectionVec;
        m_totalKnockbackDirectionVec.Normalize();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        // ヒットストップ時間計測
        m_countHitShotTime += m_deltaTime;

        // ヒットストップの時間が過ぎたのでノックバックする
        if (m_countHitShotTime < m_maxHitShotTime)
        {
            // まるで時間が止まったかのように攻撃を受けた側の動きを止める
            m_playerAvatar.Velocity = Vector3.zero;
            return;
        }
        else if (m_countHitShotTime >= m_maxHitShotTime && !m_isKnockback)
        {
            // ノックバック判定
            var playerVelocity = m_totalKnockbackDirectionVec * m_knockbackForce;
            playerVelocity.y = m_knockbackDirectionVec.y * m_knockbackForce;

            m_playerAvatar.Velocity = playerVelocity;

            m_isKnockback = true;

            bool magicFlag = m_magics.Count > 0;
            if(magicFlag)
            {
                // 全ての魔法弾に対して暴発させる
                foreach(var magic in m_magics)
                {
                    var magicBullet = magic.GetComponent<MagicBullet>();
                    magicBullet.LaunchFlag = MagicBulletPhase.AccidentalDischarge;
                }

                // やりたいことは終わったので魔法弾の配列をクリアする
                m_playerAvatar.Magics.Clear();
                m_magics.Clear();
            }
        }

        // ノックバック減少
        m_knockbackForce -= m_knockbackForce * 0.2f;
        // ノックバックが終わったら元のステートに戻る
        if (m_knockbackForce <= 0.1f)
        {
            // Defaultステートに戻る
            m_playerAvatar.GetStateMachinePlayer().ChangeState("Walk");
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
}
