using Fusion;
using UnityEngine;
// 銃のリロードステート
public class GunReloadState : PlayerStateBase
{
    // 1fでの移動ベクトル
    protected Vector3 m_move;

    // リロード関係
    float m_maxReloadTime = 1.0f; // リロード時間
    float m_currentReloadTime = 0.0f; // リロード時間計測

    private CurrentGunInfo m_currentGunInfo; // 現在の銃情報

    public GunReloadState(NetworkObject parentObject,GameObject cameraObject):base(parentObject,cameraObject)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();

        // 初期化
        m_currentReloadTime = 0.0f;

        // 銃情報取得
        var currentLoadout = m_playerAvatar.GetPlayerLoadout().GetCurrentWeapon();
        var currentGunName = currentLoadout.ToString();
        m_currentGunInfo = m_parentObject.GetComponent<PlayerGunManager>().GetCurrentGunInfo(currentGunName);
       
        // ここでSEを鳴らす
        // アニメーションを再生する
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        m_currentReloadTime += m_deltaTime;

        // リロード完了
        if(m_currentReloadTime >= m_maxReloadTime)
        {
            m_currentGunInfo.MagazineReload();
            m_playerAvatar.GetStateMachinePlayer().ChangeState("GunMove");
        }

        // 移動反映
        m_playerAvatar.MoveVec = m_move;
        // 入力初期化
        m_playerAvatar.ResetInputDetas();
    }

    public override void OnExit()
    {
        base.OnExit();
    }
}
