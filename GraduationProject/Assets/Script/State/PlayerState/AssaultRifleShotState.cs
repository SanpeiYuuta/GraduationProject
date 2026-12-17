using Fusion;
using Unity.VisualScripting;
using UnityEngine;
/// <summary>
/// アサルトライフルを持っている際の全体のステートにする
/// </summary>

public class AssaultRifleShotState : PlayerStateAttackBase
{
    private float m_speed = 3.0f;

    // 1fでの移動ベクトル
    protected Vector3 m_move;

    protected Vector2 m_recoilTotal; // 銃の合計反動
    protected Vector2 m_recoilAdd = new Vector2(0.0f,0.1f); // 銃の反動の加算値

    bool m_isHipShot = true; // 腰打ち状態か
    bool m_isShot = false; // 撃ったかどうかのフラグ

    int m_maxReserveAmmo = 120; // 予備弾数
    int m_currentReserveAmmo = 120; // 現在の予備弾数
    int m_maxMagazineAmmo = 30; // マガジンの最大装弾数
    int m_currentMagazineAmmo = 30; // 現在入っているマガジンの弾数

    // リロード関係
    bool m_isReload = false; // リロードしているか
    bool m_reloadFlag = false; // リロードするのか
    float m_maxReloadTime = 1.0f; // リロード時間
    float m_currentReloadTime = 0.0f; // リロード時間計測

    public AssaultRifleShotState(NetworkObject parentObject,GameObject cameraObject):base(parentObject,cameraObject)
    {
        m_attackTimeMax = 0.5f; // 全体の攻撃時間
        m_attackTimeMaxFirst = 0.1f; // 一撃目を放つ攻撃時間
        m_startAttackTime = 0.1f; // 攻撃発生時間
        m_graceTimeNextAttack = 0.11f; // 次の攻撃ボタン受付する時間(フルオート)それまではクリック離しても問題ない
    }

    public override void OnEnter()
    {
        base.OnEnter();
        // 初期化
        m_countAttackTime = 0;
        m_attackCollisionFlag = false;
        m_isNextAttack = false; // この変数は使ってないので削除してもいいかも
        m_isShot = false;
        // ここでSEを鳴らす
        // アニメーションを再生する
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        if(m_isShot)
        {
            m_countAttackTime += m_deltaTime;
            // 攻撃を出す
            AttackCollisionOccurs();
            // 次の攻撃に移行してよいか確認をする
            NextAttackFlag(true);
        }
        else if(m_reloadFlag)
        {
            Debug.Log("リロードしている");
            // リロードしている
            Reload();
        }

        NextState();

        // 腰打ちかどうか受け取る
        var avater = m_parentObject.GetComponent<PlayerAvatar>();
        m_isHipShot = avater.CameraFllow;


        // 入力
        var inputDeta = avater.GetInputDetas();
        var dodgeInputDeta = inputDeta["Dodge"];
        var attackAction = inputDeta["Attack"];
        var inputActions = avater.GetInputActions();

        float pressdValue = inputActions["Shot"].ReadValue<float>();
        float pressdValueMax = 0.7f; // 押し込みの閾値

        if (dodgeInputDeta.pressed && avater.CanDodgeFlag) // 回避状態移行
        {
            var myState = m_playerAvatar.GetStateMachinePlayer();
            myState.ChangeState("Dodge");
            m_playerAvatar.CanDodgeFlag = false;
        }
        else if (pressdValue >= pressdValueMax && !m_isShot) // 攻撃状態移行
        {
            m_isShot = true; // 撃ったフラグを立てる
            //AttackStateChange();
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
        Debug.Log("アサルトライフルの射撃ステート終了"); // デバック用
        base.OnExit();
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

    // 次の攻撃発生フラグ処理
    protected override void NextAttackFlag(bool onOff)
    {
        // フラグがオフだと通らない
        if (!onOff) return;
        var attackAction = m_playerInputActions["Attack"];

        // 攻撃ボタンが押され続けている場合フルオートによる攻撃を行う
        if (m_countAttackTime >= m_graceTimeNextAttack && attackAction.IsPressed())
        {
            m_countAttackTime = 0.0f; // 攻撃時間をリセットする
            m_attackCollisionFlag = false; // 攻撃判定出現フラグをリセットする
        }
        else if(m_countAttackTime >= m_graceTimeNextAttack)
        {
            // 押され続けてない時
            m_countAttackTime = 0.0f; // 攻撃時間をリセットする
            m_attackCollisionFlag = false; // 攻撃判定出現フラグをリセットする
            m_isShot = false; // 撃ったフラグをリセットする
        }
    }

    // 攻撃コリジョン発生
    protected override void AttackCollisionOccurs()
    {
        // マガジンに弾が入っているか確認
        if (m_currentMagazineAmmo <= 0)
        {
            // 入っていなかった時リロードする
            m_reloadFlag = true;

            // リセット
            m_countAttackTime = 0.0f; // 攻撃時間をリセットする
            m_attackCollisionFlag = false; // 攻撃判定出現フラグをリセットする
            m_isShot = false; // 撃ったフラグをリセットする

            return;
        }

        var playerPos = m_playerAvatar.transform.position;
        playerPos.y += 0.6f;
        var playerForward = m_playerAvatar.transform.forward;

        // カメラの向いている方向を取得する
        var cameraAtPos = m_camera.GetComponent<CameraMoveVer2>().AtPos;
        var rayDirection = (cameraAtPos - playerPos).normalized;

        // 攻撃(攻撃用レイ)を出す
        if (m_countAttackTime >= m_attackTimeMaxFirst && !m_attackCollisionFlag)
        {
            // プレイヤーの前方に攻撃用レイを出す
            Debug.DrawRay(playerPos, rayDirection * 10.0f, new Color(1.0f, 0.0f, 0.0f), 3.0f);
            Ray attackRay = new Ray(playerPos, rayDirection);
            float lenght = 10.0f;

            RaycastHit hit;
            if (Physics.Raycast(attackRay, out hit, lenght))
            {
                var hitObj = hit.collider.gameObject;
                if (hitObj.tag == "PunchingBag")
                {
                    var punchingBag = hitObj.GetComponent<PunchingBag>();
                    punchingBag.Damage("HandgunBullet", hit.point);
                }
                if (hitObj.tag == "Player")
                {
                    var player = hitObj.GetComponent<PlayerAvatar>();
                    player.DamegeRpc("AssaultRifleBullet", hit.point);
                }
            }

            // カメラの衝撃を渡す
            float inpact = 80.0f;
            var cameraMove = m_camera.GetComponent<CameraMoveVer2>();
            cameraMove.Inpact = inpact;

            // 弾を消費する
            m_currentMagazineAmmo--;

            // リセット
            //m_countAttackTime = 0.0f;
            m_attackCollisionFlag = true;
        }
    }

    // ステート移行処理
    protected override void NextState()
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

    // リロード処理
    protected void Reload()
    {
        m_currentReloadTime += m_deltaTime;
        GameObject.Find("Canvas").transform.Find("ReloadText").gameObject.SetActive(true);// デバック用に

        // リロード完了
        if(m_currentReloadTime >= m_maxReloadTime)
        {
            int reloadNum = m_maxMagazineAmmo; // リロードする球数
            int afterReseverAmmo = m_currentReserveAmmo - reloadNum;

            // 弾数が足りない場合所持している弾だけ入れておく
            if (afterReseverAmmo < 0)
            {
                reloadNum -= afterReseverAmmo;
            }

            GameObject.Find("Canvas").transform.Find("ReloadText").gameObject.SetActive(true);// デバック用に

            // リロードした
            m_currentMagazineAmmo = reloadNum;
            m_isReload = false;
        }
    }
}
