using System;
using UnityEngine;

/// <summary>
/// One machine in a save file.
/// </summary>
[Serializable]
public class MachineSaveData
{
    /// <summary>
    /// The name of its prefab.
    /// </summary>
    public string prefabName;

    /// <summary>
    /// The world position.
    /// </summary>
    public Vector2 position;

    /// <summary>
    /// The rotation in degrees.
    /// </summary>
    public float rotationZ;

    /// <summary>
    /// The energy in its internal storage.
    /// </summary>
    public float currentEnergy;
}
