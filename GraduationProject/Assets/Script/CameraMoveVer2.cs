using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMoveVer2 : MonoBehaviour
{
    [SerializeField] float m_range;//追尾距離
    [SerializeField] float m_speed;//旋回スピード
    [SerializeField] float m_height;//カメラの高さ

    [SerializeField] GameObject m_originObject;//旋回する際の中心のオブジェクト
    [SerializeField] GameObject m_cameraObject;//カメラのオブジェクト

    // インプットアクション
    private InputAction m_resetAngle;
    private InputAction m_cameraMove;

    private Vector3 m_targetVec;//ターゲットとプレイヤーとの距離

    [SerializeField] float m_deg;//中心点から角度の方向にいるのかを管理する
    float m_rad;//ラジアン角
    float m_radX; //ラジアン角X回転
    float m_targetDeg;//自分から見てターゲットの角度

    bool m_lockOn;//ロックオンするかしないかの変数
    bool m_beforPlayerCamerafllow = false;

    Vector3 m_differenceVec; // 自機との距離差
    Vector3 m_cameraDefaultVec;
    Vector3 originPos;
    Vector3 m_pushAt; // 注視点の差

    Vector3 m_atPos; // 注視点座標
    Vector3 m_naturalAtPos; // 衝撃を受ける前の注視点座標
    Vector3 m_inpactAtPos; // 衝撃追加ベクトル(注視点座標に追加する)
    float m_addInpactPitch; // 衝撃によるピッチの加算値
    Vector3 m_eyePos; // 位置座標

    // 衝撃ベクトル(銃を撃った時に起きる)
    float m_inpact; // 実際の衝撃
    float m_lastInpact; // 前回の衝撃
    float m_addInpact; // 衝撃の加算値
    bool m_inpactFlag = false; // 衝撃を受けているかどうかのフラグ

    // ステートマシン
    CameraStateMachine m_cameraStateMachine;

    // Start is called before the first frame update
    void Start()
    {
        m_resetAngle = InputSystem.actions.FindAction("ResetAngle"); // リセットアクションを取得
        m_cameraMove = InputSystem.actions.FindAction("CameraMove"); // カメラ移動アクションを取得

        m_rad = m_deg * Mathf.Deg2Rad;

        // ステートマシン作成
        m_cameraStateMachine = new CameraStateMachine(gameObject);
    }

    private void Update()
    {

    }

    // Update is called once per frame
    void LateUpdate()
    {
        // 追跡対象がいなければ処理を行わない
        if (!m_originObject) return;
        float deltaTime = Time.deltaTime;

        // プレイヤーの移動方法からカメラの配置変更します(ここの処理は関数化します)
        bool playerMoveType = m_originObject.GetComponent<PlayerAvatar>().CameraFllow;
        if (playerMoveType != m_beforPlayerCamerafllow)
        {
            if (playerMoveType)
            {
                m_cameraStateMachine.ChangeState("Gun");
            }
            else
            {
                m_cameraStateMachine.ChangeState("Default");
            }
            m_beforPlayerCamerafllow = playerMoveType;
        }

        // ステートマシン更新
        m_cameraStateMachine.OnUpdate();

        //中心点の座標取得して自分もその座標にする
        originPos = m_originObject.transform.position;
        //originPos.y = m_height;

        // レイを出す
        Debug.DrawRay(originPos, m_differenceVec, new Color(1.0f, 0.0f, 0.0f, 1.0f));
        Ray ray = new Ray(originPos, m_differenceVec);

        // 移動する予定の場所が障害物に当たっていたらその手前の位置に移動する(ここも関数化予定)
        RaycastHit rayHit;
        if (Physics.Raycast(ray, out rayHit, m_differenceVec.magnitude))
        {
            Vector3 pushVec = m_differenceVec;

            var hitObj = rayHit.collider.gameObject;
            if (hitObj.tag == "Obstacle")
            {
                pushVec = rayHit.point;
                m_cameraObject.GetComponent<Transform>().position = pushVec;
            }
            else
            {
                // 中心点からrangeの数値分距離を離す
                m_cameraObject.GetComponent<Transform>().position = originPos + pushVec;
            }

            m_atPos = m_originObject.transform.position + m_pushAt;
            m_naturalAtPos = m_originObject.transform.position + m_pushAt;
            //m_cameraObject.transform.LookAt(m_atPos);
        }
        else
        {
            //m_eyePos = cameraPos;

            // 中心点からrangeの数値分距離を離す
            m_cameraObject.GetComponent<Transform>().position = originPos + m_differenceVec;

            m_atPos = m_originObject.transform.position + m_pushAt;
            m_naturalAtPos = m_originObject.transform.position + m_pushAt;
            //m_cameraObject.transform.LookAt(m_atPos);
        }

        if(m_inpactFlag)
        {
            //Debug.Log("衝撃きてるよ："+m_inpact);
            // 衝撃ベクトルの加算値を計算
            float deceleration = 8.0f; // 減速度
            //float inpactSpeed = 3.0f;
            m_addInpact = m_inpact * deltaTime;
            m_inpact = 0.0f; // 衝撃は一度だけ
            //m_inpact -= deceleration * deltaTime; // 加速度を減速させる
            m_addInpactPitch += m_addInpact;

            // ピッチ移動の上限を決める
            if (m_addInpactPitch > 0.5f)
            {
                m_addInpactPitch = 0.5f;
            }
            //m_inpactAtPos.y += m_addInpact;


            //Debug.Log("追加される衝撃：" + m_addInpact);
            //Debug.Log("移動するピッチ:" + m_addInpactPitch);
            //Debug.Log("現在の衝撃による差：" + m_inpactAtPos);
            //// 反動上限
            //if(m_inpactAtPos.y > 1)
            //{
            //    m_inpactAtPos.y = 1;
            //}

            //var test = m_atPos - m_naturalAtPos;
            // 銃を撃ったことによる衝撃がなくなったら元の注視点に戻す
            if (m_addInpactPitch <= -0.0f)
            {
                //Debug.Log("衝撃終了");
                //m_cameraObject.transform.LookAt(m_atPos);
                //m_inpactAtPos = default;
                m_addInpactPitch = 0.0f;
                m_inpactFlag = false;
            }
            else if (m_addInpactPitch > -0.0f)
            {
                //m_atPos = m_naturalAtPos + m_inpactAtPos;
                m_radX += m_addInpactPitch * Mathf.Deg2Rad;
                m_cameraObject.transform.LookAt(m_atPos);

                // 視点移動減速
                m_addInpactPitch -= deceleration * deltaTime;
            }

            //Debug.Log("m_radX：" + m_radX);
        }
        else if(!m_inpactFlag)
        {
            //Debug.Log("衝撃無し");
            m_cameraObject.transform.LookAt(m_atPos);
        }

        //// 衝撃ベクトルの加算値を計算
        //float deceleration = 1.0f; // 減速率
        //m_addInpact = m_inpact * deltaTime;
        //m_inpact -= deceleration * deltaTime; // 加速度を減速させる
        //m_atPos.y += m_addInpact;
        //var test = m_naturalAtPos - m_atPos;
        //if(test.y <= 0)
        //{
        //    m_cameraObject.transform.LookAt(m_naturalAtPos);
        //}
        //else if(test.y > 0)
        //{
        //    m_cameraObject.transform.LookAt(m_atPos);
        //}
        //m_cameraObject.transform.LookAt(m_atPos);

        


        //スティックの押し込みでPlayerの向いている方向に回り込む
        // MovePlayerAngle(); ←実装してないよ
    }

    //回り込んでいる角度を渡す
    public float GetAngle()
    {
        Vector3 Vector = m_originObject.transform.position - (transform.position);//方向ベクトルを取得する
        float rotAngle = Mathf.Atan2(Vector.z, Vector.x);//角度に変換
        return rotAngle;
    }

    //Playerの向いている方向に回り込む
    private void MovePlayerAngle()
    {
        // プレイヤーの向いている方向を角度として取得する//
        Vector3 playerforward = m_originObject.transform.forward;
        //スティックの押し込みでPlayerの向いている方向に旋回する
        //Playerの回転を受け取る
        float playerRad = Mathf.Atan2(playerforward.z, playerforward.x);

        //RBを押し込んだらプレイヤーの向いている方向にカメラが向くようにする
        //if (Input.GetKeyDown("joystick button 5"))
        //{
        //    float resetRad = (playerRad);
        //    float resetDeg = (playerRad * 180 / Mathf.PI);//ラジアンから度数法へ
        //    //回転更新
        //    transform.eulerAngles = new Vector3(0.0f, -(resetDeg));
        //}
    }

    //スティックのデットゾーンを決める
    float DeadZone(float addAngle)
    {
        //スティックのデットゾーンを決める
        if (Mathf.Abs(addAngle) <= 0.3f)
        {
            addAngle = 0;
        }

        return addAngle;
    }

    //現在ロックオンしているか確認するゲッター
    public bool GetLockOn()
    {
        return m_lockOn;
    }

    //ターゲットとプレイヤーとの距離のゲッター
    public Vector3 GetTargetVec()
    {
        return m_targetVec;
    }

    ////自分から見てターゲットの角度のゲッター
    public float GetTargetDeg()
    {
        return m_targetDeg;
    }

    // 追跡対象を設定するセッター
    public void SetOriginObject(GameObject originObject)
    {
        // すでに追跡対象が設定されている場合は、再設定しない
        if (m_originObject) return;

        m_originObject = originObject;
    }

    // 中心のオブジェクトのゲッタ
    public GameObject GetOriginObject()
    {
        if(!m_originObject) return null;

        return m_originObject;
    }

    // Y軸回転
    public float rad
    {
        get { return m_rad; }
        set { m_rad = value; }
    }

    // radXのゲッタセッタ
    public float RadX
    {
        get { return m_radX; }
        set { m_radX = value; }
    }

    // 注視点座標
    public Vector3 AtPos
    {
        get { return m_atPos; }
        set { m_atPos = value; }
    }

    // 位置座標
    public Vector3 EyePos
    {
        get { return m_eyePos; }
        set { m_eyePos = value; }
    }

    // 自機との位置差
    public Vector3 DifferenceVec
    {
        get { return m_differenceVec; }
        set { m_differenceVec = value; }
    }

    // 注視点の差
    public Vector3 PushAt
    {
        get { return m_pushAt; }
        set { m_pushAt = value; }
    }

    // カメラの移動スピード
    public float Speed
    {
        get { return m_speed; }
        set { m_speed = value; }
    }

    // カメラの衝撃ベクトルのゲッタセッタ
    public float Inpact
    {
        get { return m_inpact; }
        set { m_inpact = value; m_inpactFlag = true; m_lastInpact = value; }
    }

    //// 射撃時処理
    //public void GunShot(float inpact)
    //{
    //    m_inpact = inpact;
    //}

}
