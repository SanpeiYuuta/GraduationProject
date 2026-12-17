using UnityEngine;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
/// <summary>
/// プレイヤーが所持する銃の情報
/// </summary>
/// 

// 銃の現在情報を保管するクラス
public class CurrentGunInfo
{
    public GunDeta gunDeta;

    private int m_currentReserveAmmo; // 現在の予備弾数
    private int m_currentMagazineAmmo; // 現在入っているマガジンの弾数

    // 現在の予備弾数について
    public int CurrentReserveAmmo
    {
        set { m_currentReserveAmmo = value; }
        get { return m_currentReserveAmmo; }
    }

    // 現在入っているマガジンの弾数について
    public int CurrentMagazineAmmo
    {
        set { m_currentMagazineAmmo = value; }
        get { return m_currentMagazineAmmo; }
    }

    // マガジンリロード
    public void MagazineReload()
    {
        int reloadNum = gunDeta.m_maxMagazineAmmo; // リロードする球数
        int afterReseverAmmo = m_currentReserveAmmo - reloadNum;

        // 弾数が足りない場合所持している弾だけ入れておく
        if (afterReseverAmmo < 0)
        {
            reloadNum -= afterReseverAmmo;
        }

        // リロードした
        m_currentMagazineAmmo = reloadNum;
        m_currentReserveAmmo -= reloadNum; // リロードした分予備弾はなくなる
    }

    // 射撃(これ呼ぶってことは撃った後マイナスにならない前提で組んでます)
    // consumptionAmmo：撃つことで消費する弾数
    public void Shot(int consumptionAmmoNum)
    {
        m_currentMagazineAmmo -= consumptionAmmoNum;
    }
}

// プレイヤーが所持する銃を管理するクラス
public class PlayerGunManager : MonoBehaviour
{
    [SerializeField] GunDeta m_assaultRifle;

    private Dictionary<string, CurrentGunInfo> m_gunCurrentInfoDetas = new Dictionary<string, CurrentGunInfo>();


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // 銃情報を保管する
        // アサルトライフルデータ作成
        CurrentGunInfo assaultRifleInfo = new CurrentGunInfo();
        assaultRifleInfo.gunDeta = m_assaultRifle;
        assaultRifleInfo.CurrentReserveAmmo = m_assaultRifle.m_maxReserveAmmo;
        assaultRifleInfo.CurrentMagazineAmmo = m_assaultRifle.m_maxMagazineAmmo;
        m_gunCurrentInfoDetas.Add("AssaultRifle", assaultRifleInfo); // 銃の現在情報を保存
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // 銃情報
    // gunName：取得したい銃情報
    public CurrentGunInfo GetCurrentGunInfo(string gunName)
    {
        var currentGunInfo = m_gunCurrentInfoDetas[gunName];

        // データがなかった時
        if (currentGunInfo == null)
        {
            Debug.LogError("指定している名前の銃情報は存在しません\n"+
            "CurrentGunInfo GetCurrentGunInfo(string gunName)");
            return null;
        }

        return m_gunCurrentInfoDetas[gunName];
    }

}
