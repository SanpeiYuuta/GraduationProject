using Fusion;
using UnityEngine;
/// <summary>
/// 銃を所持したまま移動するステート
/// </summary>

public class HoldingGunMoveState : PlayerStateBase
{
    private float m_speed = 3.0f;
    // 1fでの移動ベクトル
    protected Vector3 m_move;

    bool m_isHipShot = true;

    public HoldingGunMoveState(NetworkObject parentObject,GameObject cameraObject):base(parentObject,cameraObject)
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
        var inputActions = avater.GetInputActions();

        // 腰打ちかどうか受け取る
        m_isHipShot = avater.CameraFllow;

        float pressdValue = inputActions["Shot"].ReadValue<float>();
        float pressdValueMax = 0.7f; // 押し込みの閾値

        if (dodgeInputDeta.pressed && avater.CanDodgeFlag) // 回避状態移行
        {
            var myState = m_playerAvatar.GetStateMachinePlayer();
            myState.ChangeState("Dodge");
            m_playerAvatar.CanDodgeFlag = false;
        }
        else if (pressdValue >= pressdValueMax) // 攻撃状態移行
        {
            Debug.Log("射撃ステートへ移行");
            // 射撃ステートに移行する
            m_playerAvatar.GetStateMachinePlayer().ChangeState("GunShot");
        }

        // 別の歩きステートに移行か確認
        ChangeWalkState();

        //移動処理
        UpdetaPos();
        // 移動反映
        avater.MoveVec = m_move;
        // 入力初期化
        avater.ResetInputDetas();
    }

    // ステート移行処理
    protected void ChangeWalkState()
    {
        var loadout = m_playerAvatar.GetPlayerLoadout();
        var loadoutNum = loadout.m_currentWeaponNum;
        var currentWeapon = loadout.m_gearWeaponList[loadoutNum];

        //別の武器にきりかえた場合はステートを変更する
        if (currentWeapon != E_weapon.AssaultRifle)
        {
            m_playerAvatar.GetStateMachinePlayer().ChangeState("Walk");
        }
    }

    // 移動更新
    protected void UpdetaPos()
    {
        var dashAction = m_playerInputActions["Dash"];

        // 移動処理
        Quaternion direction = new Quaternion(1.0f, 1.0f, 1.0f, 1.0f);
        var controllerVec = m_playerInputActions["Move"].ReadValue<Vector2>();
        // カメラの向いている方向を取得
        var cameraRot = m_camera.transform.eulerAngles;

        switch (m_isHipShot)
        {
            case false:
                //Debug.Log("カメラの追従無し");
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
                else if (controllerVec == new Vector2(0.0f, 0.0f))
                {
                    m_move = Vector2.zero;
                }
                break;
            case true:
                //Debug.Log("カメラの追従あり");

                if (controllerVec != new Vector2(0.0f, 0.0f))
                {
                    float totalSpeed = 0.0f;
                    // 反対方向に向く動きは遅くする
                    var dot = Vector3.Dot(m_directionVec, m_playerAvatar.transform.forward);
                    float DecelerationRatio = 0.65f;
                    totalSpeed = Mathf.Lerp(m_speed, m_speed * DecelerationRatio, -dot);

                    // 徒歩用のスピードの調整したのち移動更新
                    m_move = m_directionVec * totalSpeed;


                }
                else if (controllerVec == new Vector2(0.0f, 0.0f))
                {
                    m_move = Vector2.zero;
                }


                // デバック用に向いている方向をレイで表示する
                GunnerRay();
                direction = Quaternion.Euler(0.0f, cameraRot.y, 0.0f);
                m_playerAvatar.Rotation = direction;
                break;
        }
    }

    // ガンナー用のレイ処理
    protected void GunnerRay()
    {
        // デバック用に向いている方向をレイで表示する
        var parentPos = m_parentObject.transform.position;
        parentPos.y += 0.6f;
        var cameraAtPos = m_camera.GetComponent<CameraMoveVer2>().AtPos;
        var rayDirection = (cameraAtPos - parentPos).normalized;
        Debug.DrawRay(parentPos, rayDirection * 10.0f, new Color(1.0f, 1.0f, 0.0f), 0.1f);


        // 今撃ったら当たるのが分かるようにUIを変える
        var uiManager = GameObject.Find("BattleUIManager").GetComponent<BattleUIManager>();
        Ray ray = new Ray(parentPos, rayDirection);

        // これ毎フレーム読んでいるんであんまりかも
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            var hitObj = hit.collider.gameObject;
            if (hitObj.tag == "PunchingBag")
            {
                // レティクルの色を変える
                uiManager.SightColorChange(true);
            }
            else if (hitObj == m_parentObject)
            {
                // レティクルの色を元に戻す
                uiManager.SightColorChange(false);
            }
            else if (hitObj.tag == "Player")
            {
                // レティクルの色を変える
                uiManager.SightColorChange(true);
            }
            else
            {
                // レティクルの色を元に戻す
                uiManager.SightColorChange(false);
            }
        }
        else
        {
            // レティクルの色を元に戻す
            uiManager.SightColorChange(false);
        }
    }

}
