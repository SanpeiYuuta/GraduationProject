using Fusion;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Unity.Collections.Unicode;
/// <summary>
/// 攻撃ステートの中で、魔弾を発射するステート
/// </summary>
public class StateShot : PlayerStateAttackBase
{
    List<GameObject> m_magics = new List<GameObject>();

    // コンストラクタ
    public StateShot(NetworkObject parentObject, GameObject cameraObject) : base(parentObject,cameraObject)
    {
        m_attackTimeMax = 0.5f; // 全体の攻撃時間
        m_attackTimeMaxFirst = 0.2f; // 一撃目を放つ攻撃時間
        m_startAttackTime = 0.3f; // 攻撃発生時間
        //m_graceTimeNextAttack = 0.5f; // 次の攻撃ボタン受付時間 ※遠距離だからいらないかも
    }

    public override void OnEnter()
    {
        base.OnEnter();

        // 初期化
        m_countAttackTime = 0;
        m_attackCollisionFlag = false;
        m_isNextAttack = false;

        // ここでSEを鳴らす

        // アニメーションを再生する
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        m_countAttackTime += m_deltaTime;

        // 攻撃を出す
        AttackCollisionOccurs();
        // 次のステートに移行する
        NextState();

        // 移動反映
        m_playerAvatar.MoveVec = default;
        // 入力初期化
        m_playerAvatar.ResetInputDetas();

    }

    public override void OnExit()
    {
        base.OnExit();
    }

    // 攻撃コリジョン発生
    protected override void AttackCollisionOccurs()
    {
        // 攻撃を出す
        if (m_countAttackTime >= m_attackTimeMaxFirst && !m_attackCollisionFlag)
        {
            // プレイヤーの前方に攻撃オブジェクトを生成
            var attackManager = GameObject.Find("AttackManager").GetComponent<AttackManager>();
            Vector3 spawnPos = m_parentObject.transform.position + m_parentObject.transform.forward * 1.0f + new Vector3(0.0f, 1.0f, 0.0f);
            attackManager.CreateBulletObjectNetwork("MagicBullet", m_parentObject, spawnPos);

            m_attackCollisionFlag = true;
        }
    }

    // 魔法弾発射
    protected void MagicShot()
    {
        // 発射されるのを待つ魔法弾を全て放つ
        foreach(var magic in m_magics)
        {
            var magicBullet = magic.GetComponent<MagicBullet>();
            magicBullet.LaunchFlag = MagicBulletPhase.Launch;
        }
    }

    // ステート移行処理
    protected override void NextState()
    {
        // 攻撃が一定時間過ぎたら元のステートに戻る
        if (m_countAttackTime >= m_attackTimeMax)
        {
            m_playerAvatar.GetStateMachinePlayer().ChangeState("Walk");
        }
    }

    // 魔法弾の情報を受け取る
    public List<GameObject> Magics
    {
        get { return m_magics; }
        set { m_magics = value; }
    }
}
