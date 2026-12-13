using UnityEngine;
/// <summary>
/// 接地判定、地面についているか確認する
/// </summary>

public class GroundCheck : MonoBehaviour
{
    // 親オブジェクト
    [SerializeField] GameObject m_parentObj;

    // 接地判定の長さ
    [SerializeField] float m_lenght;

    // 接地判定の方向ベクトル
    private Vector3 m_directionVec = new Vector3(0.0f, -1.0f, 0.0f);

    // 地面の高さ
    private float m_elevation;

    // 接地判定
    bool m_groundFlag = true;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        var parentPos = m_parentObj.transform.position;
        // 接地判定用の計測範囲ベクトル
        var groundCheckVec = m_directionVec * m_lenght;

        // デバック用のレイ(描画)
        Debug.DrawRay(parentPos, groundCheckVec, new Color(0.0f, 1.0f, 0.0f));
        // レイ生成
        Ray ray = new Ray(parentPos, groundCheckVec);

        // レイのヒット処理
        RaycastHit rayHit;
        if(Physics.Raycast(ray,out rayHit, groundCheckVec.magnitude))
        {
            // レイヒット時(地面に接地している)
            m_groundFlag = true;

            //// 設置している間は、Y座標を地面の高さに合わせる
            //var pos = transform.position;
            //pos.y = rayHit.point.y;
            //transform.position = pos;
            //Debug.Log("地面のY座標：" + rayHit.point.y);
            m_elevation = rayHit.point.y;
        }
        else
        {
            // 地面に接地していない時
            m_groundFlag = false;
        }
    }

    // 地面の高さのゲッタ
    public float Elevation
    {
        get { return m_elevation; }
    }

    // 接地判定のゲッタ
    public bool GroundFlag
    {
        get { return m_groundFlag; }
    }
}
