using UnityEngine;

[CreateAssetMenu(fileName = "DataCollectable", menuName = "Data/Collectable")]
public class DataCollectable : ScriptableObject
{
    public enum TYPE
    {
        KEY,

        GEM,

        POTION_HEAL,
        POTION_LEAP,
        POTION_RUSH,

        END_EYE
    }

    public TYPE type;

    public Sprite sprite;

    [Tooltip
    (
        "Gem: The number of gems the player should receive after collecting."                 + "\n" +
        "PotionHeal: The number of health points the player should receive after collecting."
    )]
    public uint  dataUint;

    [Tooltip
    (
        "PotionLeap: The jump intensity the player receives after collecting."  + "\n" +
        "PotionRush: The speed intensity the player receives after collecting."
    )]
    public float dataFlt1;

    [Tooltip
    (
        "PotionLeap: The duration the jump intensity lasts after collecting."  + "\n" +
        "PotionRush: The duration the speed intensity lasts after collecting."
    )]
    public float dataFlt2;
}
