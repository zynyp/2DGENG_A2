using UnityEngine;

[CreateAssetMenu(fileName = "Item", menuName = "Data/Item")]
public class DataItem : ScriptableObject
{
    public Item.TYPE type;
    public Sprite sprite;
}
