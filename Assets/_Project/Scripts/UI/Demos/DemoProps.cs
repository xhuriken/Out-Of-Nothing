using System;
using UnityEngine;

/// <summary>
/// What the scenes need on top of the item and of the balls of its page.
/// </summary>
[Serializable]
internal class DemoProps
{
    [Header("Balls")]
    public BallDataSO red;
    public BallDataSO yellow;
    public BallDataSO green;

    [Header("Machines")]
    public GameObject generator;
    public GameObject redMaterialiser;
    public GameObject blackHole;
    public GameObject shop;
    public GameObject bumper;
    public GameObject sun;
    public GameObject laser;
    public GameObject beacon;
    public GameObject pinballCore;
    public GameObject pinballTarget;

    [Header("Effects")]
    public ElectricArcs arcs;
}
