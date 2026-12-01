using Fusion;
using System.Collections.Generic;
using UnityEngine;

public class MagicBulletCreate : PlayerStateBase
{
    private float m_createTime = 0.5f;
    private float m_countTime = 0.0f;
    private float m_endTime = 1.0f;

    private bool m_createAttackFlag = false;

    // 生成した魔法弾配列
    List<NetworkObject> m_magics = new List<NetworkObject>();

    public MagicBulletCreate(NetworkObject parentObj, GameObject cameraObj) : base(parentObj, cameraObj)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();

        // 初期化
        m_createAttackFlag = false;
        m_countTime = 0.0f;
        m_magics.Clear();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        m_countTime += m_deltaTime;

        // 攻撃を出す
        if (m_countTime >= m_createTime && !m_createAttackFlag)
        {
            // プレイヤーの前方に攻撃オブジェクトを生成
            var attackManager = GameObject.Find("AttackManager").GetComponent<AttackManager>();
            Vector3 spawnPos = m_parentObject.transform.position + m_parentObject.transform.forward * 1.0f + new Vector3(0.0f, 1.0f, 0.0f);
            var bullet = attackManager.CreateBulletObjectNetwork("MagicBullet", m_parentObject, spawnPos);
            m_magics.Add(bullet);
            m_createAttackFlag = true;
        }

        // 球を出し終わったので球を発射する待機状態に移行
        if (m_countTime >= m_endTime)
        {
            // 移行後ステートに対して魔法弾の情報を渡しておく
            var walkState = m_playerAvatar.GetStateMachinePlayer().GetState("Walk");
            PlayerStateWalk playerStateWalk = walkState as PlayerStateWalk;
            playerStateWalk.Magics = m_magics;
            // ステート変更
            m_playerAvatar.GetStateMachinePlayer().ChangeState("Walk");
        }

        // 移動反映(移動させない)
        m_playerAvatar.MoveVec = default;
        // 入力初期化
        m_playerAvatar.ResetInputDetas();
    }

    public override void OnExit()
    {
        base.OnExit();
    }
}
