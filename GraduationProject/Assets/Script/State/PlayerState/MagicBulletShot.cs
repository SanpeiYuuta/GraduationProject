using Fusion;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 魔法弾を発射するステート
/// </summary>

public class MagicBulletShot : PlayerStateBase
{
    List<NetworkObject> m_magics = new List<NetworkObject>();

    // 魔法弾の対象(ターゲット)
    private GameObject m_targetObj = null;

    // 魔法弾を放つための情報
    float m_countTime = 0.0f;
    float m_shotTime = 0.5f;
    float m_endTime = 1.0f;

    bool m_attackFlag = false; // 攻撃をしたかのフラグ

    public MagicBulletShot(NetworkObject parentObj, GameObject cameraObj):base(parentObj,cameraObj)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();
        
        // 初期化
        m_countTime = 0.0f;
        m_attackFlag = false;
        m_magics = new List<NetworkObject>(m_playerAvatar.Magics);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        m_countTime += m_deltaTime;

        // 魔法弾を発射
        if(m_countTime >= m_shotTime && !m_attackFlag)
        {
            MagicShot();
            m_attackFlag = true;
        }

        // 発射ステートの終了
        if(m_countTime >= m_endTime)
        {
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

    // 魔法弾発射
    protected void MagicShot()
    {
        // ターゲットがいるかどうかで発射する魔法弾の挙動を変える
        if (m_targetObj)
        {
            // ターゲットがいる場合はターゲットに向かって魔法弾を発射する
            foreach (var magic in m_magics)
            {
                var magicBullet = magic.GetComponent<MagicBullet>();
                magicBullet.SetTargetObj(m_targetObj);
                magicBullet.LaunchFlag = MagicBulletPhase.TargetLaunch;
            }

            // ターゲットの情報をクリアする
            m_targetObj = null;
        }
        else if(!m_targetObj)
        {
            // ターゲットがいない場合はプレイヤーの前方に向かって魔法弾を発射する
            foreach (var magic in m_magics)
            {
                var magicBullet = magic.GetComponent<MagicBullet>();
                magicBullet.LaunchFlag = MagicBulletPhase.Launch;
            }
        }

        // 魔法弾の情報をクリアする
        m_playerAvatar.Magics.Clear();
    }

    // 魔法弾の対象(ターゲット)を設定する
    public GameObject TargetObj
    {
        set { m_targetObj = value; }
        get { return m_targetObj; }
    }

    // 魔法弾の情報を受け取る
    public List<NetworkObject> Magics
    {
        set { m_magics = value; }
        get { return m_magics; }
    }
}
