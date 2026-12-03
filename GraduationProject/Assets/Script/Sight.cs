using Fusion;
using UnityEngine;
/// <summary>
/// è∆èÄäÌê^ÇÒíÜÇ…Ç»Ç¡ÇΩÇÁê‘Ç≠Ç»ÇÈ
/// </summary>

public class Sight : MonoBehaviour
{
    private BattleUIManager m_uiManager;
    private NetworkObject m_player;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        m_uiManager = GameObject.Find("BattleUIManager").GetComponent<BattleUIManager>();
        m_player = m_uiManager.PlayerObj;

        if (!m_player) return;

        var playerAvatar = m_player.GetComponent<PlayerAvatar>();

        int currentWeponNum = playerAvatar.GetPlayerLoadout().m_currentWeaponNum;
        var currentWepon = playerAvatar.GetPlayerLoadout().m_gearWeaponList[currentWeponNum];

        switch (currentWepon)
        {
            case E_weapon.MagicBullet:
            case E_weapon.Handgun:

                break;

        }

    }
}
