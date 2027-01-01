using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A part of the page of an item: how one thing works, with a small scene that shows it.
/// </summary>
[Serializable]
public class DocPage
{
    public string title;
    [TextArea(2, 6)] public string text;
    public DemoKind demo;
    [Tooltip("The balls that come are cut.")]
    public bool isCut;
    [Tooltip("The balls that come in the scene, in their order.")]
    public List<BallDataSO> enter = new List<BallDataSO>();
    [Tooltip("The balls that leave, in their order.")]
    public List<BallDataSO> leave = new List<BallDataSO>();
}
