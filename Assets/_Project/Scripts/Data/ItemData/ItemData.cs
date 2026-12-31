using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Journal/Item Data Complete")]
public class ItemData : ScriptableObject
{
    [Header("Informations de Base")]
    public string itemName;           
    [TextArea(3, 5)]
    public string description;         

    [Header("Visuel")]
    [Tooltip("The real prefab of the ball or of the machine. The journal shows its look.")]
    public GameObject previewPrefab;
    public bool isUnlocked;            

    public enum ItemType { Ball, Machine }
    [Header("Catégorie")]
    public ItemType type;

    [Header("Documentation")]
    [Tooltip("How it works, one thing at a time. The player scrolls through them.")]
    public List<DocPage> pages = new List<DocPage>();
}
