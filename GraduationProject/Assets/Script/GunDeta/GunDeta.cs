using UnityEngine;
// e‚Ì«”\‚ğ“ü‚ê‚Ä‚¨‚­‚½‚ß‚ÌƒNƒ‰ƒX

[CreateAssetMenu(fileName = "GunDeta", menuName = "Scriptable Objects/GunDeta")]
public class GunDeta : ScriptableObject
{
    public string GunName; // e‚Ì–¼‘O

    // c’eŠÖŒW
    public int m_maxReserveAmmo; // —\”õ’e”
    public int m_maxMagazineAmmo; // ƒ}ƒKƒWƒ“‚ÌÅ‘å‘•’e”

    // ”½“®
    public float m_recoil;

    // SE—Ş‚ÍŒãX’Ç‰Á
    // ƒŠƒ[ƒh‚ÌSE
    // ‹ó–C‚ÌSE
}
