using Fusion;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 武器を識別するためのenum
public enum E_weapon
{
    None = 0,
    Katana,
    Dagger,
    Greatsword,
    MagicBullet,
    Handgun,
    AssaultRifle
}

// 入力取得の判定条件の違い
public enum E_inputType
{
    Button,
    Valve
}

// 入力についてのデータ構造
public class InputDeta
{
    public E_inputType inputType;
    public bool pressed;
    public bool released;

    public void Reset()
    {
        pressed = false;
        released = false;
    }
}

// 武器の所持クラスについて
public class Loadout
{
    // 現在装備している武器のリスト
    public List<E_weapon> m_gearWeaponList = new List<E_weapon>();

    // 現在選択している武器の番号
    public int m_currentWeaponNum;

    // 現在選択している武器のゲッタ
    public E_weapon GetCurrentWeapon()
    {
        return m_gearWeaponList[m_currentWeaponNum];
    }
}


public class PlayerAvatar : NetworkBehaviour
{
    // ステータス
    [Networked] public int m_hp { get; set; } = 3; // HP
    private int m_maxHp = 30; // 最大HP

    [SerializeField] float m_maxBarrierEnergy = 100.0f; // エネルギー
    private float m_currentBarrierEnergy = 100.0f; // 現在のエネルギー

    bool m_active = false;

    // プレイヤー名のネットワークプロパティを定義する
    [Networked] public NetworkString<_16> NickName { get; set; } // プレイヤー名のネットワークプロパティ

    [SerializeField] GameObject m_bullet; // テスト用の魔弾のプレハブを入れておく

    private NetworkMecanimAnimator m_animator; // アニメーター

    [Networked] private Vector3 m_startPos { get; set; } // 初期位置

    // 移動関係
    private float m_speed = 3.0f;
    private Vector3 m_moveVec = new Vector3(0.0f, 0.0f, 0.0f);
    private Vector3 m_velocity = new Vector3(0.0f, 0.0f, 0.0f);
    private Quaternion m_rotation = Quaternion.Euler(0.0f, 0.0f, 0.0f);

    // 前判定の接地判定
    bool m_beforGroundFlag = false;

    [Networked] private int m_id { get; set; } = 0;

    [Networked] private bool m_restartFlag { get; set; } = false;
    [Networked] private bool m_beforReStartFlag { get; set; } = false;
    [Networked] bool m_reStartChackFlag { get; set; } = false; // リスタート完了しているか確認するフラグ

    // 角度関係
    protected Vector3 m_directionVec;
    protected float m_totalAngle = 0.0f; // カメラの角度と移動方向の角度を足したもの
    protected Vector3 m_moveValue;
    protected float m_playerAngle; // 移動方向の角度


    // インプットアクション
    protected Dictionary<string, InputAction> m_inputActions = new Dictionary<string, InputAction>();
    protected Dictionary<string, InputDeta> m_inputDetas = new Dictionary<string, InputDeta>();
    private InputAction m_moveAction;
    private InputAction m_dodgeAction;
    private InputAction m_dashAction;
    private InputAction m_attackAction;
    private InputAction m_barrierAction;
    private InputAction m_weaponChangeAction;
    private InputAction m_moveTypeChangeAction;
    private InputAction m_adsChange;
    private InputAction m_shotAction;
    private InputAction m_adsChangeGamePadAction;

    // 入力処理
    private bool m_attackPressed = false;
    private bool m_attackReleased = false;
    public bool m_dodgePressed = false;
    public bool m_dodgeReleased = false;

    // 所持している魔法弾配列
    private List<NetworkObject> m_magics = new List<NetworkObject>();

    // カメラ追従フラグ
    private bool m_cameraFllow = false;

    // フラグ
    private bool m_canDodgeFlag = true; // 回避してよいかのフラグ

    // クールタイム
    [SerializeField] float m_maxDodgeCoolTime = 1.0f; // 回避のクールタイム
    private float m_countDodgeCoolTime = 0.0f; // 回避のクールタイムカウント

    // 子オブジェクト
    private GameObject m_barrier;

    GameObject m_camera;

    // 装備
    Loadout m_playerLoadout = new Loadout();
    // 前フレームに押していたボタンのベクトル
    Vector2 m_beforPlayerWeaponChangeVec = Vector2.zero;

    // バトルマネージャー
    [SerializeField] private GameBattleManager m_battleManager;

    // 行動用のステートマシン
    private StateMachinePlayer m_stateMachinePlayer;

    // これがフォトンのビヘイビアにとってのStart()
    public override void Spawned()
    {
        // 初期化
        m_hp = m_maxHp;
        m_currentBarrierEnergy = m_maxBarrierEnergy;

        m_startPos = transform.position; // 初期位置を保存

        m_id = Runner.SessionInfo.PlayerCount;

        m_animator = GetComponent<NetworkMecanimAnimator>();

        // アクションの取得
        m_moveAction = InputSystem.actions.FindAction("Move");
        m_inputActions.Add("Move", m_moveAction);
        m_dodgeAction = InputSystem.actions.FindAction("Dodge");
        m_inputActions.Add("Dodge", m_dodgeAction);
        m_inputDetas.Add("Dodge", new InputDeta { inputType = E_inputType.Button, pressed = false, released = false });
        m_dashAction = InputSystem.actions.FindAction("Dash");
        m_inputActions.Add("Dash", m_dashAction);
        m_attackAction = InputSystem.actions.FindAction("Attack");
        m_inputActions.Add("Attack", m_attackAction);
        m_inputDetas.Add("Attack", new InputDeta { inputType = E_inputType.Button, pressed = false, released = false });
        m_barrierAction = InputSystem.actions.FindAction("Barrier");
        m_inputActions.Add("Barrier", m_barrierAction);
        m_inputDetas.Add("Barrier", new InputDeta { inputType = E_inputType.Button, pressed = false, released = false });
        m_weaponChangeAction = InputSystem.actions.FindAction("WeaponChange");
        m_inputActions.Add("WeponChange", m_weaponChangeAction);
        m_moveTypeChangeAction = InputSystem.actions.FindAction("MoveTypeChange");
        m_inputActions.Add("MoveTypeChange", m_moveTypeChangeAction);
        m_adsChange = InputSystem.actions.FindAction("ADSChange");
        m_inputActions.Add("ADSChange", m_adsChange);
        m_shotAction = InputSystem.actions.FindAction("Shot");
        m_inputActions.Add("Shot", m_shotAction);
        m_inputDetas.Add("Shot", new InputDeta { inputType = E_inputType.Valve, pressed = false, released = false });
        m_adsChangeGamePadAction = InputSystem.actions.FindAction("ADSChange_GamePad");
        m_inputActions.Add("ADSChange_GamePad", m_adsChangeGamePadAction);
        m_inputDetas.Add("ADSChange_GamePad", new InputDeta { inputType = E_inputType.Valve, pressed = false, released = false });
        

        // ↓これはInputSystemのアクションマップを使用しない場合の例
        // 直接コードでアクションを書くときはこうなる
        //m_moveAction = new InputAction("Move", binding: "<Gamepad>/leftStick");
        //m_jumpAction = new InputAction("Jump", binding: "<Gamepad>/buttonSouth");

        // カメラを取得
        m_camera = GameObject.Find("Main Camera");
        // HPUIに対し自分を渡す
        var hpUI = GameObject.Find("PlayerHPUI");
        hpUI.GetComponent<UIPlayerHP>().SetPlayer(gameObject);

        // バトルマネージャーに自分を渡す
        var battleManagerObj = GameObject.Find("GameBattleManager(Clone)");
        GameBattleManager battleManager = new GameBattleManager();

        if (!battleManagerObj)
        {
            var test = Runner.Spawn(m_battleManager, new Vector3(0.0f, 0.0f, 0.0f), Quaternion.identity); // バトルマネージャーを生成
            battleManager = test.GetComponent<GameBattleManager>();
        }
        else if(battleManagerObj)
        {
            battleManager = battleManagerObj.GetComponent<GameBattleManager>();
        }

        battleManager.SetPlayer(Object);

        // プレイヤー名をテキストに反映させる
        var view = GetComponent<PlayerAvatarView>();
        view.SetNickName(NickName.Value);

        // 行動用のステートマシン作成
        m_stateMachinePlayer = new StateMachinePlayer(Object, m_camera);

        // 装備の初期化
        StartWeapon();

        // ボタンに対して自分を登録する
        var reStartButton = GameObject.Find("Canvas");
        reStartButton.GetComponent<ReStartButton>().SetParentObject(Object);

        // 攻撃マネージャーに対して自分を登録する
        var attackManagerObj = GameObject.Find("AttackManager");
        attackManagerObj.GetComponent<AttackManager>().SetPlayer(Object);
        // UIマネージャーにも自分を登録する
        var uiManagerObj = GameObject.Find("BattleUIManager");
        uiManagerObj.GetComponent<BattleUIManager>().SetPlayer(Object);

        // バリア取得
        m_barrier = transform.Find("Barrier").gameObject;

        // ターゲットマネージャーに自分を登録する
        var targetManagerObj = GameObject.Find("TargetListManager");
        targetManagerObj.GetComponent<TargetListManager>().AddMagicTargets(Object.gameObject);
    }

    // これがフォトンのビヘイビアにとってのUpdate()
    public override void FixedUpdateNetwork()
    {
        // バトルマネージャーがいない限り動けない
        // ゲームのフェーズを取得する
        var gameManager = GameObject.Find("GameBattleManager(Clone)").GetComponent<GameBattleManager>();
        var gamePhase = gameManager.GetGamePhase();

        //if (gamePhase <= E_GamePhase.Preparation)   return;
        if (!m_active) return;

        // デバック(この形で本実装するかも)
        if (gamePhase == E_GamePhase.Battle)
        {
            // リスタートフラグを初期化
            m_restartFlag = false;
        }

        float delta = Runner.DeltaTime; // ネットワークのデルタタイムを使用する

        // 回避クールタイム計測
        if(!m_canDodgeFlag)
        {
            m_countDodgeCoolTime += delta;

            // クールタイムが経過したら回避可能にする
            if (m_countDodgeCoolTime >= m_maxDodgeCoolTime)
            {
                Debug.Log("回避可能");
                m_canDodgeFlag = true;
                m_countDodgeCoolTime = 0.0f;
            }
        }

        // バリアが有効化されている限りエネルギーは消費される
        if (m_barrier.activeSelf)
        {
            m_currentBarrierEnergy -= 10.0f * delta; // エネルギーを消費する

            // エネルギーを使い切った時
            if (m_currentBarrierEnergy <= 0.0f)
            {
                m_currentBarrierEnergy = 0.0f;
                m_barrier.SetActive(false); // バリアを無効化する
            }
        }
        else if(!m_barrier.activeSelf)
        {
            m_currentBarrierEnergy += 8.0f * delta; // エネルギーを回復する

            if(m_currentBarrierEnergy > m_maxBarrierEnergy)
            {
                m_currentBarrierEnergy = m_maxBarrierEnergy; // エネルギーを最大値に制限する
            }
        }

        // 接地処理
        var groundFlag = GetComponent<GroundCheck>().GroundFlag;

        // 接地判定が変わった時処理
        if (groundFlag != m_beforGroundFlag)
        {
            if (groundFlag)
            {
                m_velocity.y = 0.0f;
            }

            m_beforGroundFlag = groundFlag;
        }

        // 減速処理
        if (!groundFlag)
        {
            // 空中にいるとき
            float gravity = -28.0f;
            m_velocity.y += gravity * delta;

            // 空気抵抗
            float airResistance = -3.0f;
            m_velocity.x += m_velocity.x * airResistance * delta;
            m_velocity.z += m_velocity.z * airResistance * delta;

            // ずっと移動しないように
            if (Mathf.Abs(m_velocity.x) < 0) m_velocity.x = 0;
            if (Mathf.Abs(m_velocity.z) < 0) m_velocity.z = 0;

            //Debug.Log("Y移動：" + m_velocity.y);
        }
        else if (groundFlag) 
        {
            // 接地しているとき
            // 摩擦でスピードが減っていく
            float friction = -3.0f;
            m_velocity.x += m_velocity.x * friction * delta;
            m_velocity.z += m_velocity.z * friction * delta;

            // ずっと移動しないように
            if (Mathf.Abs(m_velocity.x) < 0.01f) m_velocity.x = 0;
            if (Mathf.Abs(m_velocity.z) < 0.01f) m_velocity.z = 0;

            // 地面に立っているのでY座標は踏んでいる所の高さに合わせる(ここは先に更新しておく)
            var groundCheck = GetComponent<GroundCheck>();
            float elevation = groundCheck.Elevation; // 地面の高さ
            var pos = transform.position;
            pos.y = elevation + 1.0f;

            float deadZone = 0.05f; // 誤差の範囲
            if (Mathf.Abs(transform.position.y - pos.y) > deadZone)
            {
                transform.position = pos;
            }
        }

        // 移動反映
        UpdatePosition();
        //transform.position += (m_moveVec + m_velocity) * delta;
        transform.rotation = m_rotation;

        // アニメーション
        var animator = m_animator.Animator;
        Vector2 animationMove = new Vector2(m_moveVec.x, m_moveVec.z);
        animator.SetFloat("Speed", animationMove.magnitude * 50.0f);

        // ステートマシンの更新
        m_stateMachinePlayer.OnUpdate();
    }

    // フォトンのビヘイビアを使用する場合従来のStartやUpdateなどが使用できないので上の
    // Spawned()やFixedUpdateNetwork()などを使用する必要がある
    //void Start()
    //{

    //}

    // Update is called once per frame
    void Update()
    {
        // 瞬間の入力を保管する
        foreach (var inputDeta in m_inputDetas)
        {
            var inputName = inputDeta.Key;
            var inputStruct = inputDeta.Value;
            var inputType = inputStruct.inputType;
            var inputAction = m_inputActions[inputName];

            if (inputType == E_inputType.Button)
            {
                if (inputAction.WasPressedThisFrame())
                {
                    inputStruct.pressed = true;
                }
                else if (inputAction.WasReleasedThisFrame())
                {
                    inputStruct.released = true;
                }
            }
            else if(inputType == E_inputType.Valve) // 処理がvalveの時の入力判定
            {
                float pressedValue = 0.7f;
                float releasedValue = 0.0f;
                
                if(inputAction.ReadValue<float>() >= pressedValue)
                {
                    inputStruct.pressed = true;
                }
                else if(inputAction.ReadValue<float>() <= releasedValue)
                {
                    inputStruct.released = true;
                }
            }


        }

        //// トリガーの入力を確認する
        //Debug.Log("RTトリガー入力：" + m_shotAction.ReadValue<float>());

        // 持っている武器を変更する
        var weponChangeValue = m_weaponChangeAction.ReadValue<Vector2>();
        if (weponChangeValue != m_beforPlayerWeaponChangeVec)
        {
            m_beforPlayerWeaponChangeVec = weponChangeValue;

            int maxNum = m_playerLoadout.m_gearWeaponList.Count - 1;
            int minNum = 0;
            int currentNum = m_playerLoadout.m_currentWeaponNum;
            int changeNum = currentNum + (int)weponChangeValue.x;
            
            if (changeNum < minNum)
            {
                // 選択している装備が最小より小さいと
                m_playerLoadout.m_currentWeaponNum = maxNum;
            }
            else if(changeNum > maxNum)
            {
                // 選択している装備が最大より大きいと
                m_playerLoadout.m_currentWeaponNum = minNum;
            }
            else
            {
                // 問題ないとき
                m_playerLoadout.m_currentWeaponNum = changeNum;
            }
        }

        if(0.5f < m_adsChange.ReadValue<float>())
        {
            //Debug.Log("トリガーが押された");
        }

        // カメラ追従処理の更新(キーボード版)
        if (m_inputActions["MoveTypeChange"].WasPressedThisFrame())
        {
            m_cameraFllow = !m_cameraFllow;
        }

        // カメラ追従処理の更新(ゲームパット版)
        if (m_inputActions["ADSChange_GamePad"].ReadValue<float>() >= 0.7f)
        {
            m_cameraFllow = true;
        }
        else if(m_inputActions["ADSChange_GamePad"].ReadValue<float>() <= 0.0f)
        {
            m_cameraFllow = false;
        }
    }

    public int HP
    {
        get { return m_hp; }
        set { m_hp = Mathf.Clamp(value, 0, m_maxHp); } // HPを0から最大HPの範囲に制限
    }

    public int Id 
    { 
        get { return m_id; } 
    }

    public Vector3 StartPos
    {
        get { return m_startPos; }
    }

    public bool RestartFlag
    {
        get { return m_restartFlag; }
        set { m_restartFlag = value; }
    }

    public bool beforReStartFlag
    {
        get { return m_beforReStartFlag; }
    }

    public bool RestartChackFlag
    {
        get { return m_reStartChackFlag; }
        set { m_reStartChackFlag = value; }
    }

    public bool Active 
    { 
        get { return m_active; }
        set { m_active = value; }
    }

    public Vector3 MoveVec
    {
        get { return m_moveVec; }
        set { m_moveVec = value; }
    }

    public Quaternion Rotation
    {
        get { return m_rotation; }
        set { m_rotation = value; }
    }

    // 方向ベクトル
    public Vector3 directionVec
    {
        get { return m_directionVec; }
        set { m_directionVec = value; }
    }

    // カメラの角度と移動方向の角度を足したもの
    public float totalAngle
    {
        get { return m_totalAngle; }
        set { m_totalAngle = value; }
    }

    // 移動ベクトル
    public Vector3 moveValue
    {
        get { return m_moveValue; }
        set { m_moveValue = value; }
    }

    // 衝撃ベクトル
    public Vector3 Velocity
    {
        get { return m_velocity; }
        set { m_velocity = value; }
    }

    // 移動方向の角度
    public float playerAngle
    {
        get { return m_playerAngle; }
        set { m_playerAngle = value; }
    }

    // 回避してよいかのフラグ
    public bool CanDodgeFlag
    {
        get { return m_canDodgeFlag; }
        set { m_canDodgeFlag = value; }
    }

    // 魔法弾のリスト
    public List<NetworkObject> Magics
    {
        get { return m_magics; }
        set { m_magics = value; }
    }

    // バリアの表示状態のゲッタ
    public bool GetBarrierActive
    {
        get { return m_barrier.activeSelf; }
    }

    // 現在のバリアエネルギー
    public float CurrentBarrierEnergy
    {
        get { return m_currentBarrierEnergy; }
        set { m_currentBarrierEnergy = Mathf.Clamp(value, 0.0f, m_maxBarrierEnergy); } // エネルギーを0から最大値の範囲に制限
    }

    // 最大のバリアエネルギー(読み取り専用)
    public float MaxBarrierEnergy
    {
        get { return m_maxBarrierEnergy; }
    }

    // バリアの有効、無効化
    public void SetBarrierActive(bool active)
    {
        // エネルギーが20以上ないとバリアを有効化できない
        if (m_currentBarrierEnergy < 20 && active) return;

        m_barrier.SetActive(active);
    }

    // カメラ追従のフラグ(読み取り専用)
    public bool CameraFllow
    {
        get { return m_cameraFllow; }
    }

    // アニメーター
    public NetworkMecanimAnimator Animator
    {
        get { return m_animator; }
    }

    // 装備の初期化
    private void StartWeapon()
    {
        m_playerLoadout.m_currentWeaponNum = 0;

        // 一旦近接全部装備させて切り替えがうまくいっているか確認する
        m_playerLoadout.m_gearWeaponList.Add(E_weapon.Katana);
        m_playerLoadout.m_gearWeaponList.Add(E_weapon.Dagger);
        m_playerLoadout.m_gearWeaponList.Add(E_weapon.Greatsword);
        m_playerLoadout.m_gearWeaponList.Add(E_weapon.MagicBullet);
        m_playerLoadout.m_gearWeaponList.Add(E_weapon.Handgun);
        m_playerLoadout.m_gearWeaponList.Add(E_weapon.AssaultRifle);
    }

    // 攻撃を受けるときの関数
    [Rpc(RpcSources.All,RpcTargets.StateAuthority)]
    public void DamegeRpc(string attackName,Vector3 hitPos)
    {
        // 攻撃マネージャー取得 このエラー確認方法はよろしくないので修正する予定
        var attackManagerObj = GameObject.Find("AttackManager");
        if (!attackManagerObj) return;
        var attackManager = attackManagerObj.GetComponent<AttackManager>();

        // 攻撃データの取得
        var attackDeta = attackManager.GetAttackDeta(attackName);

        // バリアを貼っているとダメージは受けない
        if(m_barrier.activeSelf)
        {
            var attackType = attackDeta.attackType;
            if(attackType == AttackType.Melee)
            {
                // 近接ならバリアダメージ2倍
                m_currentBarrierEnergy -= attackDeta.attackPower * 2; // バリアエネルギーを減らす
                return;
            }
            else if(attackType == AttackType.Ranged)
            {
                // 遠隔ならバリアダメージ半分
                m_currentBarrierEnergy -= attackDeta.attackPower / 2; // バリアエネルギーを減らす
                return;
            }
        }

        // ダメージ反映
        m_hp -= attackDeta.attackPower;

        // PlayerHitStateにキャストできなかったら無視
        var state = m_stateMachinePlayer.GetState("Hit");
        PlayerHitState playerHitState = state as PlayerHitState;
        if (playerHitState == null)
        {
            Debug.LogError("取得したステートがPlayerHitStateに変換できませんでした");
            return;
        }

        // ステートを変更する前に必要な情報だけ渡しておく
        playerHitState.AttackPos = hitPos;
        playerHitState.AttackName = attackName;

        // ヒット時のステートに遷移(魔法弾所持時に魔法弾の行方が分からず困ったことになる)
        m_stateMachinePlayer.ChangeState("Hit");
    }

    // 位置更新
    private void UpdatePosition()
    {
        float delta = Runner.DeltaTime; // ネットワークのデルタタイムを使用する

        var addMoveVec = ((m_moveVec + m_velocity) * delta); // 今フレームの移動ベクトル
        var addMoveDirection = addMoveVec.normalized; // 今フレームの方向ベクトル
        float moveLenght = addMoveVec.magnitude; // 移動ベクトルの長さ

        var playerPos = transform.position;
        playerPos.y -= 0.5f; // プレイヤーの中心を下げる(そうしないと小さいオブジェクトにぶつかるってのができないので)

        Debug.DrawRay(playerPos, addMoveVec, new Color(0.0f,0.0f,1.0f), 0.1f);
        Ray moveRay = new Ray(transform.position, addMoveVec.normalized);

        // 移動先に障害物があるか確認
        RaycastHit rayHit;
        if (Physics.Raycast(moveRay,out rayHit,moveLenght))
        {
            // 障害物があった場合,XZ平面の位置を障害物の位置に合わせる
            var hitPos = rayHit.point;
            var pos = transform.position;
            var afterPos = pos + addMoveVec;

            float modelRadius = 0.5f; // モデルの半径(正直みなし)
            float moveDistance = Mathf.Max(0f,rayHit.distance - modelRadius); // 移動距離
            transform.position += addMoveDirection * moveDistance; // 移動反映
            float moveRemainder = moveLenght - moveDistance; // 移動残り距離

            // ぶつかった障害物の面に沿って移動
            var hitNormal = rayHit.normal;
            var moveVecOnPlane = Vector3.ProjectOnPlane(addMoveDirection * moveRemainder, hitNormal); // 障害物の面に沿った移動ベクトル

            transform.position += moveVecOnPlane; // 障害物の面に沿った移動を反映
            return;
        }
        else
        {
            // 障害物がなかった場合
            transform.position += addMoveVec;
        }
    }

    // プレイヤーの装備ゲッタ
    public Loadout GetPlayerLoadout()
    {
        return m_playerLoadout;
    }

    public StateMachinePlayer GetStateMachinePlayer()
    {
        return m_stateMachinePlayer;
    }

    // ゲームリスタートの関数 RPCの呼び出しうまくいかない...
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void PlayerResetRpc()
    {
        m_hp = 3;
        transform.position = m_startPos;
        m_restartFlag = false;
        m_battleManager.GetComponent<GameBattleManager>().SetPlayer(Object);
        //m_battleManager.SetGamePhase(E_GamePhase.Start);
    }

    // コントローラー、キーマウの入力を取得する関数
    public Dictionary<string, InputAction> GetInputActions()
    {
        return m_inputActions;
    }

    // コントローラー、キーマウの入力を取得する関数(瞬間の処理用)
    public Dictionary<string, InputDeta> GetInputDetas()
    {
        return m_inputDetas;
    }

    // 入力の瞬間の処理を初期化する関数
    public void ResetInputDetas()
    {
        Dictionary<string, InputDeta> copyInputDetas = new Dictionary<string, InputDeta>(m_inputDetas); // コピーを作る   
        foreach (var inputDeta in copyInputDetas)
        {
            var inputName = inputDeta.Key;
            var inputStruct = inputDeta.Value;
            inputStruct.Reset();
            //m_inputDetas[inputName] = inputStruct; // 更新された構造体を戻す(更新させる)
        }
    }

    // 攻撃用オブジェクトを生成する関数
    //public void CreateAttackObject(HitInfo hitInfo,float activeTime)
    //{
    //    //Instantiate()

    //    //Runner.Spawn(attackObj, transform.position + transform.forward * 1.0f, transform.rotation, Object);
    //}

    //private void Active()
}
