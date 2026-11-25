using UnityEngine;

/// <summary>
/// Scene'e dizilmiş bir level'ın kökü. Altındaki Block nesneleri gerçek bloklardır:
/// istediğini silebilir, taşıyabilir ya da başka bloğa çevirebilirsin. Play'e basınca oyun sırası gelen
/// level'ın kökünü ızgaraya yerleştirir ve içindeki blokları oynar.
/// </summary>
public class LevelRoot : MonoBehaviour
{
    public int index;   // 0 tabanlı level sırası
    public int rows;
}
