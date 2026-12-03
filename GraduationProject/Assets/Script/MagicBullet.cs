using Fusion;
using Unity.VisualScripting;
using UnityEngine;
/// <summary>
/// 魔弾の動きを制御するスクリプト
/// </summary>

// 魔法弾の発射フェーズ
public enum MagicBulletPhase
{
    BeforeLaunch, // 発射前
    Launch, // 発射中
    AfterLaunch, // 発射後
    AccidentalDischarge // 暴発
}

public class MagicBullet : NetworkBehaviour
{


    // 攻撃情報
    [SerializeField] AttackDeta m_hitInfo;

    private float m_speed = 12.0f; // 魔弾の速度

    private Vector3 m_startPos; // 生成されたときの位置
    private float m_moveDistance = 30.0f; // 魔弾の移動可能距離

    private Vector3 m_directionVec; // 魔弾の進行方向
    private Vector3 m_moveVec; // 魔弾の移動量

    private NetworkObject m_parentObj; // 魔弾を発射したオブジェクト

    MagicBulletPhase m_currentLaunchFlag = MagicBulletPhase.BeforeLaunch; // 発射フラグ
    MagicBulletPhase m_beforLaunchFlag = MagicBulletPhase.BeforeLaunch; // 前回の発射フラグ

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public override void Spawned()
    {
        m_startPos = transform.position;

        // 球を発射したオブジェクトを受け取る
        //var player = m_parentObj.GetComponent<PlayerAvatar>();

        // 球を発射する方向を決める（プレイヤーの向いている方向にする）
        //m_directionVec = player.transform.forward;
        m_directionVec = new Vector3(0,0,1);
    }

    // Update is called once per frame
    public override void FixedUpdateNetwork()
    {
        float delta = Runner.DeltaTime;

        // 親オブジェクトが設定されていない場合は処理を行わない
        if (!m_parentObj) return;

        // 発射フラグが変化した場合の処理
        if (m_currentLaunchFlag != m_beforLaunchFlag)
        {
            if (m_currentLaunchFlag == MagicBulletPhase.Launch)
            {
                // 球を発射したオブジェクトを受け取る
                var player = m_parentObj.GetComponent<PlayerAvatar>();
                // 球を発射する方向を決める（プレイヤーの向いている方向にする）
                m_directionVec = player.transform.forward;

                // 発射されたときの処理
                // ここでSEを鳴らす
            }
            else if(m_currentLaunchFlag == MagicBulletPhase.AccidentalDischarge)
            {
                // 暴発処理

                // ランダムな方向に発射される
                m_directionVec = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(-0.5f, 0.5f), Random.Range(0.5f, 1.0f)).normalized;
            }

                m_beforLaunchFlag = m_currentLaunchFlag;
        }


        switch(m_currentLaunchFlag)
        {
            case MagicBulletPhase.Launch:
                // 移動距離が0以下になったら消滅する
                if (m_moveDistance <= 0)
                {
                    Runner.Despawn(Object);
                    return;
                }

                // 移動
                m_moveVec = m_directionVec * m_speed * delta;
                // 移動反映
                transform.position += m_moveVec;
                m_moveDistance -= m_moveVec.magnitude;
                break;
            case MagicBulletPhase.AccidentalDischarge://(上と挙動一緒)
                // 移動距離が0以下になったら消滅する
                if (m_moveDistance <= 0)
                {
                    Runner.Despawn(Object);
                    return;
                }

                // 移動
                m_moveVec = m_directionVec * m_speed * delta;
                // 移動反映
                transform.position += m_moveVec;
                m_moveDistance -= m_moveVec.magnitude;
                break;
            case MagicBulletPhase.BeforeLaunch:
                // 発射前Playerに追従する
                var parentPos = m_parentObj.transform.position;
                var parentRot = m_parentObj.transform.rotation;
                var addPos = new Vector3(1.0f, 1.0f, 0.5f);

                var pos = transform.position;
                var goalPos = parentPos + parentRot * addPos;

                transform.position = goalPos;
                break;
            default:
                break;
        }


    }

    public void SetParentObj(NetworkObject obj)
    {
        m_parentObj = obj;
    }

    private void OnTriggerEnter(Collider other)
    {
        // 自分が発射したオブジェクトには当たらないようにする
        if (other.gameObject == m_parentObj.gameObject) return;

        // トリガーに入ったオブジェクトがプレイヤーかどうかを判定
        if (other.gameObject.tag == "Player")
        {
            // プレイヤーにダメージを与える処理をここに追加
            var player = other.gameObject.GetComponent<PlayerAvatar>();
            player.DamegeRpc(m_hitInfo.attackName, transform.position); // ダメージを与える
        }
        else if (other.gameObject.tag == "PunchingBag")
        {
            var punchingBag = other.gameObject.GetComponent<PunchingBag>();
            punchingBag.Damage(m_hitInfo.attackName,transform.position);
        }
    }

    public MagicBulletPhase LaunchFlag
    {
        get { return m_currentLaunchFlag; } 
        set { m_currentLaunchFlag = value; }
    }

    public AttackDeta HitInfo
    {
        get { return m_hitInfo; }
    }

}
