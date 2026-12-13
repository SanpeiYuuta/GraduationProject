using TMPro;
using Unity.VisualScripting;
using UnityEngine;
/// <summary>
/// サンドバック
/// ダメージどれぐらい渡せたか、ノックバックどんな感じに動くか確認するためのオブジェクト
/// </summary>

public class PunchingBag : MonoBehaviour
{
    private float m_totalDamage; // トータルの攻撃量
    private float m_currentdamage; // 現在受けたダメージ

    private GameObject m_totalDamageText;
    private GameObject m_currentDamageText;

    // 移動ベクトル
    private Vector3 m_velocity;

    // ステートマシン
    PunchingBagStateMachineBase m_stateMachine;

    // 1f前の接地フラグ
    bool m_beforGroundFlag = true;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // ターゲットマネージャーに自分を登録する
        var targetManagerObj = GameObject.Find("TargetListManager");
        targetManagerObj.GetComponent<TargetListManager>().AddMagicTargets(gameObject);

        // 子オブジェクト取得
        m_totalDamageText = transform.Find("TotalDamageText").gameObject;
        m_currentDamageText = transform.Find("CurrentDamageText").gameObject;

        // ステートマシン作成
        m_stateMachine = new PunchingBagStateMachineBase(gameObject);
    }

    // Update is called once per frame
    void Update()
    {
        // ステートマシン更新
        m_stateMachine.OnUpdate();

        float delta = Time.deltaTime;

        // ダメージ量をテキストに表示する
        m_currentDamageText.GetComponent<TextMeshPro>().text = m_currentdamage.ToString();
        m_totalDamageText.GetComponent<TextMeshPro>().text = m_totalDamage.ToString();

        // 接地処理
        var groundFlag = GetComponent<GroundCheck>().GroundFlag;

        // 接地判定が変わった時処理
        if(groundFlag != m_beforGroundFlag)
        {
            if(groundFlag)
            {
                m_velocity.y = 0.0f;
            }

            m_beforGroundFlag = groundFlag;
        }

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
            //Debug.Log("地面に立っている");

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
            transform.position = pos;

            // 地面に立っているとき
            //m_velocity.y = 0.0f;
        }

        //Debug.Log("接地フラグ：" + groundFlag);
        //Debug.Log(m_velocity);

        // 移動
        transform.position += m_velocity * delta;
    }

    // ダメージ処理
    public void Damage(string attackName,Vector3 hitPos)
    {
        // 攻撃マネージャー取得 このエラー確認方法はよろしくないので修正する予定
        var attackManagerObj = GameObject.Find("AttackManager");
        if (!attackManagerObj) return;
        var attackManager = attackManagerObj.GetComponent<AttackManager>();

        // 攻撃データの取得
        var attackDeta = attackManager.GetAttackDeta(attackName);

        // ダメージ処理
        m_currentdamage = attackDeta.attackPower;
        m_totalDamage += m_currentdamage;

        var getState = m_stateMachine.GetState("Hit");
        PunchingBagHitState hitState = getState as PunchingBagHitState;
        
        // HitStateにキャストできなかったら無視
        if (hitState == null)
        {
            Debug.LogError("取得したステートがHitStateに変換できませんでした");
            return;
        }

        // ステートを変更する前に必要な情報だけ渡しておく
        hitState.AttackPos = hitPos;
        hitState.AttackName = attackName;

        // ステート変更
        m_stateMachine.ChangeState("Hit");
    }

    public Vector3 Velocity
    {
        get { return m_velocity; }
        set { m_velocity = value; }
    }

    // ステートマシンのゲッタ
    public PunchingBagStateMachineBase PunchingBagStateMachineBase => m_stateMachine;
}
