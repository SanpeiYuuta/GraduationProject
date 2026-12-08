using Fusion;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerStateWalk : PlayerStateBase
{
    private float m_speed = 3.0f;

    // 1fでの移動ベクトル
    protected Vector3 m_move;

    // 魔法弾フラグ
    protected bool m_magicFlag = false;

    // 生成された魔法弾配列
    private List<NetworkObject> m_magics = new List<NetworkObject>();
    // 魔法弾のターゲット対象
    private GameObject m_targetObj = null;

    public PlayerStateWalk(NetworkObject parentObject,GameObject cameraObject) : base(parentObject, cameraObject)
    {

    }

    public override void OnEnter()
    {
        base.OnEnter();

        // 初期化
        m_magics = new List<NetworkObject>(m_playerAvatar.Magics);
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

                // 魔法弾のターゲットになるオブジェクトが居るか確認(関数化必須)//

                // 魔法弾のターゲットになりえるオブジェクト達を取得
                var targetCandidates = GameObject.Find("TargetListManager").GetComponent<TargetListManager>().GetMagicTargets();
                var cameraPos = m_camera.GetComponent<Camera>().transform;
                // 実際に向いているカメラの方向ベクトル
                var cameraForward = cameraPos.forward;

                // 一番近いターゲットの方向ベクトル差
                Vector3 minDirectionVec = new Vector3(99999999, 99999999, 99999999);
                float maxDot = 0;
                GameObject targetObj = null;
                // ターゲット候補に出来る最大の内積の値
                float dotThreshold = 0.975f;

                // ターゲット候補の中から一番近いターゲットを探している
                foreach (var targetCandidate in targetCandidates)
                {
                    // 距離ベクトル計算
                    var distanceVec = targetCandidate.transform.position - cameraPos.position;
                    // 方向ベクトル計算
                    var directionVec = distanceVec.normalized;
                    // カメラの向きとターゲットの方向ベクトルの内積を計算
                    float dot = Vector3.Dot(cameraForward, directionVec);
                    dot = Mathf.Abs(dot) - dotThreshold;
                    //Debug.Log("dot: " + (Mathf.Abs(dot) - dotThreshold));

                    // 自分自身はターゲット候補にしない
                    if (targetCandidate == m_parentObject.gameObject) continue;
                    Debug.Log("dot: " + dot);
                    // 内積が最大値を超えていたらターゲット候補にはならない
                    if (dot <= 0) continue;


                    // 内積を比較し一番近いターゲットを探す
                    if (dot > maxDot)
                    {
                        Debug.Log("一番近いターゲット見つけたよ");
                        maxDot = dot;
                        targetObj = targetCandidate;
                    }
                }

                // ターゲット対象更新
                if (m_targetObj != targetObj)
                {
                    Debug.Log("対象更新");
                    // 以前のターゲットが存在する場合、選択ビルボードを非表示にする
                    if (m_targetObj)
                    {
                        m_targetObj.transform.Find("SelectBillboard").gameObject.SetActive(false);
                    }

                    // ターゲット更新
                    m_targetObj = targetObj;
                    // 新しいターゲットが存在する場合、選択ビルボードを表示する
                    if (targetObj)
                    {
                        m_targetObj.transform.Find("SelectBillboard").gameObject.SetActive(true);
                    }
                }
                //

                if (dodgeInputDeta.pressed && avater.CanDodgeFlag) // 回避状態移行
                {
                    var stateMachine = m_playerAvatar.GetStateMachinePlayer();
                    stateMachine.ChangeState("Dodge");
                    m_playerAvatar.CanDodgeFlag = false; // 回避のクールタイムを開始する
                }
                else if (attackAction.pressed) // 攻撃状態移行
                {
                    // ステートマシン取得
                    var stateMachine = m_playerAvatar.GetStateMachinePlayer();
                    var magicBulletShotState = stateMachine.GetState("MagicBulletShot");
                    MagicBulletShot magicBulletShot = magicBulletShotState as MagicBulletShot;

                    if (magicBulletShot == null)
                    {
                        Debug.LogError("MagicBulletShotステートにキャストできませんでした");
                        return;
                    }

                    magicBulletShot.TargetObj = m_targetObj;  // ターゲットオブジェクトを設定

                    // ステート移動する前にリセットする
                    if (m_targetObj)
                    {
                        m_targetObj.transform.Find("SelectBillboard").gameObject.SetActive(false);
                        m_targetObj = null;
                    }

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

        //// 左スティックを動かしていなかったら移動処理をしない
        //if (controllerVec == Vector2.zero)
        //{
        //    m_move = Vector2.zero;
        //    return;
        //}

        switch (camerafllow)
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
                else if(controllerVec == new Vector2(0.0f, 0.0f))
                {
                    m_move = Vector2.zero;
                }
                break;
            case true:
                Debug.Log("カメラの追従あり");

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
                //var parentPos = m_parentObject.transform.position;
                //parentPos.y += 0.6f;
                //var cameraAtPos = m_camera.GetComponent<CameraMoveVer2>().AtPos;
                //var rayDirection = (cameraAtPos - parentPos).normalized;
                //Debug.DrawRay(parentPos, rayDirection * 10.0f, new Color(1.0f, 1.0f, 0.0f), 0.1f);


                //// 今撃ったら当たるのが分かるようにUIを変える
                //var uiManager = GameObject.Find("BattleUIManager").GetComponent<BattleUIManager>();
                //Ray ray = new Ray(parentPos, rayDirection);

                //// これ毎フレーム読んでいるんであんまりかも
                //RaycastHit hit;
                //if (Physics.Raycast(ray, out hit))
                //{
                //    var hitObj = hit.collider.gameObject;
                //    if (hitObj.tag == "PunchingBag")
                //    {
                //        // レティクルの色を変える
                //        uiManager.SightColorChange(true);
                //    }
                //}
                //else
                //{
                //    // レティクルの色を元に戻す
                //    uiManager.SightColorChange(false);
                //}

                direction = Quaternion.Euler(0.0f, cameraRot.y, 0.0f);
                m_playerAvatar.Rotation = direction;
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
