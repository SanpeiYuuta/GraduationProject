using Fusion;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerStateWalk : PlayerStateBase
{
    float m_speed = 3.0f;

    // 1fでの移動ベクトル
    protected Vector3 m_move;

    // 魔法弾フラグ
    protected bool m_magicFlag = false;

    // 生成された魔法弾配列
    List<NetworkObject> m_magics = new List<NetworkObject>();

    public PlayerStateWalk(NetworkObject parentObject,GameObject cameraObject) : base(parentObject, cameraObject)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        var avater = m_parentObject.GetComponent<PlayerAvatar>();
        var inputDeta = avater.GetInputDetas();

        var dodgeInputDeta = inputDeta["Dodge"];
        var attackAction = inputDeta["Attack"];

        // 魔法弾を所持しているかどうかでステートの遷移を変える
        // 現在問題点：魔法弾を発射しないと近接攻撃が出来なくなっている
        bool magicFlag = m_magics.Count > 0;
        switch (magicFlag)
        {
            // 魔法弾未所持
            case false:
                if (dodgeInputDeta.pressed && avater.CanDodgeFlag) // 回避状態移行
                {
                    var myState = m_playerAvatar.GetStateMachinePlayer();
                    myState.ChangeState("Dodge");
                    m_playerAvatar.CanDodgeFlag = false;
                }
                else if (attackAction.pressed) // 攻撃状態移行
                {
                    AttackStateChange();
                }
                break;

            // 魔法弾所持
            case true:
                if (dodgeInputDeta.pressed && avater.CanDodgeFlag) // 回避状態移行
                {
                    // 魔法弾を回避ステートに渡したのち遷移
                    var stateMachine = m_playerAvatar.GetStateMachinePlayer();
                    var state = stateMachine.GetState("Dodge");
                    PlayerStateDodge dodgeState = state as PlayerStateDodge;
                    dodgeState.Magics = new List<NetworkObject>(m_magics); // コピーじゃないとExitで初期化すると次のステートの配列も消える

                    stateMachine.ChangeState("Dodge");
                    m_playerAvatar.CanDodgeFlag = false;
                }
                else if (attackAction.pressed) // 攻撃状態移行
                {
                    // 魔法弾を発射ステートに渡したのち遷移
                    var magicShotState = m_playerAvatar.GetStateMachinePlayer().GetState("MagicBulletShot");
                    MagicBulletShot magicBulletShot = magicShotState as MagicBulletShot;
                    magicBulletShot.Magics = new List<NetworkObject>(m_magics); // コピーじゃないとExitで初期化すると次のステートの配列も消える

                    // 魔法弾発射
                    m_playerAvatar.GetStateMachinePlayer().ChangeState("MagicBulletShot");
                }
                break;
        }

        //移動処理
        UpdetaPos();
        // 移動反映
        avater.MoveVec = m_move;
        // 入力初期化
        avater.ResetInputDetas();
    }

    public override void OnExit()
    {
        base.OnExit();

        // 使わなくなったのでクリアする
        m_magics.Clear();
    }

    // 移動更新
    protected virtual void UpdetaPos()
    {
        var dashAction = m_playerInputActions["Dash"];

        // 移動処理
        Quaternion direction = new Quaternion(1.0f, 1.0f, 1.0f, 1.0f);
        var controllerVec = m_playerInputActions["Move"].ReadValue<Vector2>();
        // カメラの向いている方向を取得
        var cameraRot = m_camera.transform.eulerAngles;
        // カメラ追従フラグ取得
        bool camerafllow = m_playerAvatar.CameraFllow;

        // 左スティックを動かしていなかったら移動処理をしない
        if (controllerVec == Vector2.zero)
        {
            m_move = Vector2.zero;
            return;
        }

        switch (camerafllow)
        {
            case false:
                if (dashAction.IsPressed() && controllerVec != new Vector2(0.0f, 0.0f))
                {
                    // ダッシュ用のスピードの調整したのち移動更新
                    m_move = m_directionVec * (m_speed * 3.0f);

                    direction = Quaternion.Euler(0.0f, (m_totalAngle * Mathf.Rad2Deg) + 90.0f, 0.0f);
                    m_playerAvatar.Rotation = direction;
                }
                else if (controllerVec != new Vector2(0.0f, 0.0f))
                {
                    // 徒歩用のスピードの調整したのち移動更新
                    m_move = m_directionVec * m_speed;

                    direction = Quaternion.Euler(0.0f, (m_totalAngle * Mathf.Rad2Deg) + 90.0f, 0.0f);
                    m_playerAvatar.Rotation = direction;
                }
                break;
            case true:
                if (controllerVec != new Vector2(0.0f, 0.0f))
                {
                    float totalSpeed = 0.0f;
                    // 反対方向に向く動きは遅くする
                    var dot = Vector3.Dot(m_directionVec, m_playerAvatar.transform.forward);
                    float DecelerationRatio = 0.65f;
                    totalSpeed = Mathf.Lerp(m_speed, m_speed * DecelerationRatio, -dot);

                    // 徒歩用のスピードの調整したのち移動更新
                    m_move = m_directionVec * totalSpeed;

                    direction = Quaternion.Euler(0.0f, cameraRot.y, 0.0f);
                    m_playerAvatar.Rotation = direction;
                }
                break;
        }
    }

    // 攻撃ステートに遷移する際の関数
    private void AttackStateChange()
    {
        var myState = m_playerAvatar.GetStateMachinePlayer();

        var loadout = m_playerAvatar.GetPlayerLoadout();
        var loadoutNum = loadout.m_currentWeaponNum;
        var currentWeapon = loadout.m_gearWeaponList[loadoutNum];

        switch (currentWeapon)
        {
            case E_weapon.Katana:
                myState.ChangeState("AttackFirst");
                break;
            case E_weapon.Dagger:
                myState.ChangeState("DaggerFirst");
                break;
            case E_weapon.Greatsword:
                myState.ChangeState("GreatswordFirst");
                break;
            case E_weapon.MagicBullet:
                myState.ChangeState("MagicBulletCreate");
                break;
            case E_weapon.Handgun:
                myState.ChangeState("HandgunHipShot");
                break;
            default:
                break;
        }
    }

    // 魔法を出現させながら歩くかのフラグのゲッタセッタ
    public bool MagicFlag
    {
        get { return m_magicFlag; }
        set { m_magicFlag = value; }
    }

    // 魔法弾のポインタのゲッタセッタ
    public List<NetworkObject> Magics
    {
        set { m_magics = value; }
        get { return m_magics; }
    }
}
