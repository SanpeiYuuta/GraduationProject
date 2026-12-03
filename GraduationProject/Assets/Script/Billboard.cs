using UnityEngine;
/// <summary>
/// ビルボード処理
/// </summary>

public class Billboard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void LateUpdate()
    {
        // オブジェクトの回転をカメラの回転に合わせる
        transform.rotation = Camera.main.transform.rotation;
    }
}
