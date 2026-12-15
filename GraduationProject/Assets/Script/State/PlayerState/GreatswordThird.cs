using Fusion;
using UnityEngine;

public class GreatswordThird : PlayerStateAttackBase
{
    GameObject m_shield; // 大盾のデータ

    public GreatswordThird(NetworkObject parentObject, GameObject cameraObject) : base(parentObject, cameraObject)
    {
        m_attackTimeMax = 1.0f; // 全体の攻撃時間
        m_attackTimeMaxFirst = 0.4f; // 一撃目を放つ攻撃時間
        m_startAttackTime = 0.4f; // 攻撃発生時間
        //m_graceTimeNextAttack = 0.6f; // 次の攻撃ボタン受付時間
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
        m_playerAvatar.Animator.Animator.SetBool("AttackThirdFlag", true);
        // 大盾を出現させる
        m_shield = m_parentObject.transform.Find("Shield").gameObject;
        m_shield.GetComponent<Shield>().GetAnimator().Animator.SetBool("AttackThirdFlag", true);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        m_countAttackTime += m_deltaTime;
        // 攻撃を出す
        AttackCollisionOccurs();
        // 次の攻撃に移行してよいか確認をする
        NextAttackFlag(true);
        NextState();
        // 移動反映(移動させない)
        m_playerAvatar.MoveVec = default;
        // 入力初期化
        m_playerAvatar.ResetInputDetas();
    }

    public override void OnExit()
    {
        base.OnExit();

        // リセット
        m_playerAvatar.Animator.Animator.SetBool("AttackThirdFlag", false);
    }

    // 攻撃コリジョン発生
    protected override void AttackCollisionOccurs()
    {
        // 攻撃を出す
        if (m_countAttackTime >= m_attackTimeMaxFirst && !m_attackCollisionFlag)
        {
            // プレイヤーの前方に攻撃オブジェクトを生成
            Vector3 createPos = m_parentObject.transform.position + m_parentObject.transform.forward * 1.0f;
            var damegeObj = m_attackManager.CreateAttackObjectNetwork("GreatswordAttackThird", m_parentObject, createPos);

            m_attackCollisionFlag = true;
        }
    }

    // ステート移行処理
    protected override void NextState()
    {
        // 攻撃が一定時間過ぎたら元のステートに戻る
        if (m_countAttackTime >= m_attackTimeMax)
        {
            m_playerAvatar.GetStateMachinePlayer().ChangeState("Walk");

            // 攻撃が終わったことによるフラグを立てる
            m_playerAvatar.Animator.Animator.SetBool("AttackEndFlag", true);
            m_playerAvatar.Animator.Animator.SetBool("GreateswordFlag", false);
            // 武器も攻撃終了フラグを立てる
            m_shield.GetComponent<Shield>().Animator.Animator.SetBool("AttackEndFlag", true);
            m_shield.SetActive(false);
        }
    }
}
